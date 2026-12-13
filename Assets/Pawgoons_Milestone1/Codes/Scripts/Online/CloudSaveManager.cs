using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;
using Pawgoons.Core;

namespace Pawgoons.Online
{
    /// <summary>
    /// Game scene: loads the pet from Firebase when the game opens, saves it whenever
    /// a stat changes, records each finished bonding session,
    /// receives gifts and announcements from the web dashboard.
    ///
    /// Fallback: every save is ALSO written to the phone (PlayerPrefs). If the player is
    /// offline, a guest, or Firebase fails, the game keeps working from the phone copy,
    /// and Firebase syncs queued writes when the connection comes back.
    /// </summary>
    public class CloudSaveManager : MonoBehaviour
    {
        public static CloudSaveManager Instance { get; private set; }

        [Tooltip("Wait this long after the last change before saving (avoids saving on every frame).")]
        [SerializeField] float saveDelaySeconds = 1.5f;

        /// <summary>Short message for the player (gift received, saved offline, etc.).</summary>
        public event Action<string> Notice;
        /// <summary>Dashboard announcement text ("" when none).</summary>
        public event Action<string> AnnouncementChanged;
        /// <summary>Save status for the HUD, e.g. "Saved to cloud".</summary>
        public event Action<string> SaveStatusChanged;

        public string Announcement { get; private set; } = "";
        public string SaveStatus { get; private set; } = "";
        public bool IsLoaded { get; private set; }

        [Serializable]
        class PetSave
        {
            public float fullness, happiness, energy, cleanliness;
            public int friendshipXp;
            public long lastSaved;
        }

        bool Online => !AuthSession.IsGuest && AuthSession.HasUser && FirebaseService.Instance.IsReady;
        string LocalKey => "pawgoons_pet_" + (AuthSession.HasUser ? AuthSession.UserId : "guest-local");
        DatabaseReference UserRef => FirebaseService.Instance.UserRef(AuthSession.UserId);

        bool _suppressSave;
        bool _dirty;
        float _saveAt;
        long _sessionStartMs;
        int _sessionStartXp;
        DatabaseReference _giftsRef, _announcementRef;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        IEnumerator Start()
        {
            var gm = GameManager.Instance;
            var session = SessionManager.Instance;
            if (gm == null || session == null)
            {
                Debug.LogError("CloudSaveManager: needs GameManager and SessionManager in the scene.");
                enabled = false;
                yield break;
            }

            // Opened the Game scene directly (e.g. pressing Play in the Editor on this scene)?
            // Try to reuse the last Firebase login, otherwise play as a guest.
            if (!AuthSession.HasUser)
            {
                var init = FirebaseService.Instance.InitializeAsync();
                yield return new WaitUntil(() => init.IsCompleted);
                var user = init.Result ? FirebaseService.Instance.Auth.CurrentUser : null;
                if (user != null) AuthSession.SetOnline(user.UserId, user.Email, user.DisplayName);
                else AuthSession.SetGuest();
            }
            else if (!AuthSession.IsGuest)
            {
                var init = FirebaseService.Instance.InitializeAsync();
                yield return new WaitUntil(() => init.IsCompleted);
            }

            // 1) Phone copy first, so the pet appears instantly even with no internet.
            var local = LoadLocal();
            if (local != null) Apply(local);

            // 2) Then the cloud copy, if it is newer.
            if (Online)
            {
                var load = LoadFromCloud(local);
                yield return new WaitUntil(() => load.IsCompleted);
                ListenForDashboard();
            }
            else
            {
                SetStatus(AuthSession.IsGuest ? "Offline mode - saved on this phone" : "Offline - saved on this phone");
            }

            IsLoaded = true;
            gm.Stats.Changed += OnStatsChanged;
            session.StateChanged += OnSessionStateChanged;
            session.SessionCompleted += OnSessionCompleted;
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.Stats.Changed -= OnStatsChanged;
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.StateChanged -= OnSessionStateChanged;
                SessionManager.Instance.SessionCompleted -= OnSessionCompleted;
            }
            if (_giftsRef != null) _giftsRef.ChildAdded -= OnGiftAdded;
            if (_announcementRef != null) _announcementRef.ValueChanged -= OnAnnouncementChanged;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (_dirty && Time.unscaledTime >= _saveAt)
            {
                _dirty = false;
                SaveNow();
            }
        }

        void OnApplicationPause(bool paused) { if (paused && IsLoaded) SaveNow(); }
        void OnApplicationQuit() { if (IsLoaded) SaveNow(); }

        // ---------------- Loading ----------------

        async Task LoadFromCloud(PetSave local)
        {
            SetStatus("Loading from cloud...");
            try
            {
                var task = UserRef.Child("pet").GetValueAsync();
                if (!await FirebaseService.Instance.FinishedInTime(task))
                {
                    SetStatus("Cloud is slow - using this phone's save");
                    RaiseNotice("Couldn't reach the cloud. Playing with the save on this phone.");
                    return;
                }
                var snap = task.Result;
                if (snap == null || !snap.Exists)
                {
                    // Brand new player: put the starting pet into the database right away.
                    SaveNow();
                    RaiseNotice($"Say hi to {GameManager.Instance.PetName}! Your pet is saved to the cloud.");
                    return;
                }

                var cloud = new PetSave
                {
                    fullness = ReadFloat(snap, "fullness", PetBalance.StartFullness),
                    happiness = ReadFloat(snap, "happiness", PetBalance.StartHappiness),
                    energy = ReadFloat(snap, "energy", PetBalance.StartEnergy),
                    cleanliness = ReadFloat(snap, "cleanliness", PetBalance.StartCleanliness),
                    friendshipXp = (int)ReadFloat(snap, "friendshipXp", 0),
                    lastSaved = (long)ReadFloat(snap, "lastSaved", 0),
                };

                if (local == null || cloud.lastSaved >= local.lastSaved)
                {
                    Apply(cloud);
                    SaveLocal(cloud);
                    SetStatus("Loaded from cloud");
                }
                else
                {
                    // Phone has newer progress (played offline). Push it up.
                    SaveNow();
                    RaiseNotice("Synced your offline progress to the cloud.");
                }
            }
            catch (Exception e)
            {
                SetStatus("Offline - saved on this phone");
                RaiseNotice(FriendlyErrors.From(e));
            }
        }

        static float ReadFloat(DataSnapshot snap, string key, float fallback)
        {
            var v = snap.Child(key).Value;
            if (v == null) return fallback;
            try { return Convert.ToSingle(v); } catch { return fallback; }
        }

        void Apply(PetSave s)
        {
            _suppressSave = true;
            GameManager.Instance.Stats.Load(s.fullness, s.happiness, s.energy, s.cleanliness, s.friendshipXp);
            _suppressSave = false;
        }

        // ---------------- Saving ----------------

        void OnStatsChanged()
        {
            if (_suppressSave) return;
            _dirty = true;
            _saveAt = Time.unscaledTime + saveDelaySeconds;
        }

        PetSave Capture()
        {
            var s = GameManager.Instance.Stats;
            return new PetSave
            {
                fullness = s.fullness,
                happiness = s.happiness,
                energy = s.energy,
                cleanliness = s.cleanliness,
                friendshipXp = s.friendshipXp,
                lastSaved = NowMs(),
            };
        }

        /// <summary>Saves to the phone, and to Firebase when signed in.</summary>
        public async void SaveNow()
        {
            if (GameManager.Instance == null) return;
            var save = Capture();
            SaveLocal(save);

            if (!Online)
            {
                SetStatus("Saved on this phone");
                return;
            }

            var updates = new Dictionary<string, object>
            {
                [$"{OnlineData.Users}/{AuthSession.UserId}/pet/name"] = GameManager.Instance.PetName,
                [$"{OnlineData.Users}/{AuthSession.UserId}/pet/fullness"] = Round(save.fullness),
                [$"{OnlineData.Users}/{AuthSession.UserId}/pet/happiness"] = Round(save.happiness),
                [$"{OnlineData.Users}/{AuthSession.UserId}/pet/energy"] = Round(save.energy),
                [$"{OnlineData.Users}/{AuthSession.UserId}/pet/cleanliness"] = Round(save.cleanliness),
                [$"{OnlineData.Users}/{AuthSession.UserId}/pet/friendshipXp"] = save.friendshipXp,
                [$"{OnlineData.Users}/{AuthSession.UserId}/pet/lastSaved"] = save.lastSaved,
            };

            try
            {
                var task = FirebaseService.Instance.Root.UpdateChildrenAsync(updates);
                // Offline: Firebase keeps the write queued and sends it later. We don't wait forever.
                SetStatus(FirebaseService.Instance.IsConnected ? "Saving..." : "Offline - will sync when back online");
                if (await FirebaseService.Instance.FinishedInTime(task))
                {
                    if (task.IsFaulted) throw task.Exception;
                    SetStatus("Saved to cloud");
                }
            }
            catch (Exception e)
            {
                SetStatus("Saved on this phone");
                RaiseNotice(FriendlyErrors.From(e));
            }
        }

        static double Round(float v) => Math.Round(v, 1);
        static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        void SaveLocal(PetSave s)
        {
            PlayerPrefs.SetString(LocalKey, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }

        PetSave LoadLocal()
        {
            string json = PlayerPrefs.GetString(LocalKey, "");
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<PetSave>(json); }
            catch { return null; }
        }

        // ---------------- Sessions ----------------

        void OnSessionStateChanged()
        {
            if (SessionManager.Instance.State != SessionState.Playing) return;
            _sessionStartMs = NowMs();
            _sessionStartXp = GameManager.Instance.Stats.friendshipXp;
        }

        void OnSessionCompleted()
        {
            var s = GameManager.Instance.Stats;
            long now = NowMs();
            int earned = s.friendshipXp - _sessionStartXp;
            SaveNow();
            if (!Online) return;

            var record = new Dictionary<string, object>
            {
                ["startedAt"] = _sessionStartMs,
                ["completedAt"] = now,
                ["durationSec"] = Mathf.Max(0, (int)((now - _sessionStartMs) / 1000)),
                ["tasksCompleted"] = SessionManager.Instance.TotalTasks,
                ["xpEarned"] = earned,
                ["xpTotal"] = s.friendshipXp,
                ["fullness"] = Round(s.fullness),
                ["happiness"] = Round(s.happiness),
                ["energy"] = Round(s.energy),
            };

            try
            {
                _ = UserRef.Child("sessions").Push().SetValueAsync(record);
                OnlineData.LogActivity("session", $"finished a bonding session (+{earned} XP)");
                RaiseNotice($"Session saved! +{earned} XP");
            }
            catch (Exception e)
            {
                RaiseNotice(FriendlyErrors.From(e));
            }
        }

        // ---------------- From the web dashboard ----------------

        void ListenForDashboard()
        {
            _giftsRef = UserRef.Child("gifts");
            _giftsRef.ChildAdded += OnGiftAdded;

            _announcementRef = FirebaseService.Instance.Root.Child(OnlineData.Config).Child("announcement");
            _announcementRef.ValueChanged += OnAnnouncementChanged;
        }

        void OnGiftAdded(object sender, ChildChangedEventArgs args)
        {
            if (args.DatabaseError != null || args.Snapshot == null || !args.Snapshot.Exists) return;
            var snap = args.Snapshot;
            string type = snap.Child("type").Value as string ?? "treat";
            float amount = ReadFloat(snap, "amount", 10);
            string from = snap.Child("from").Value as string ?? "Pawgoons team";

            var st = GameManager.Instance.Stats;
            string petName = GameManager.Instance.PetName;
            switch (type)
            {
                case "toy":
                    st.Load(st.fullness, st.happiness + amount, st.energy, st.cleanliness, st.friendshipXp);
                    RaiseNotice($"{from} sent {petName} a toy! +{amount:0} Happiness");
                    break;
                case "xp":
                    st.AddXp((int)amount);
                    RaiseNotice($"{from} sent a gift! +{amount:0} XP");
                    break;
                default:
                    st.Load(st.fullness + amount, st.happiness, st.energy, st.cleanliness, st.friendshipXp);
                    RaiseNotice($"{from} sent {petName} a treat! +{amount:0} Fullness");
                    break;
            }

            OnStatsChanged(); // make sure the gift gets saved

            // Gift used up: remove it so it isn't applied twice.
            _ = snap.Reference.RemoveValueAsync();
        }

        void OnAnnouncementChanged(object sender, ValueChangedEventArgs args)
        {
            if (args.DatabaseError != null) return;
            Announcement = args.Snapshot?.Value as string ?? "";
            AnnouncementChanged?.Invoke(Announcement);
        }

        // ---------------- Misc ----------------

        void SetStatus(string s)
        {
            SaveStatus = s;
            SaveStatusChanged?.Invoke(s);
        }

        void RaiseNotice(string message)
        {
            Debug.Log("[Pawgoons] " + message);
            Notice?.Invoke(message);
        }

        /// <summary>Saves, signs out of Firebase and returns to the Login scene.</summary>
        public void SignOut(string loginSceneName)
        {
            SaveNow();
            OnlineData.LogActivity("logout", "");
            if (!AuthSession.IsGuest && FirebaseService.Instance.IsReady)
                FirebaseService.Instance.Auth.SignOut();
            AuthSession.Clear();
            UnityEngine.SceneManagement.SceneManager.LoadScene(loginSceneName);
        }
    }
}
