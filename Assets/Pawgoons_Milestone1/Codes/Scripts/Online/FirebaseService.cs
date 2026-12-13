using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using UnityEngine;

namespace Pawgoons.Online
{
    /// <summary>
    /// One place that starts Firebase and hands out Auth and Database.
    /// Lives across scenes (DontDestroyOnLoad). If no object has it, the first
    /// call to FirebaseService.Instance creates one automatically.
    /// </summary>
    public class FirebaseService : MonoBehaviour
    {
        [Tooltip("Optional. Paste your Realtime Database URL here if the game says it cannot find the database. " +
                 "Looks like https://YOUR-PROJECT-default-rtdb.asia-southeast1.firebasedatabase.app")]
        [SerializeField] string databaseUrl = "";

        [Tooltip("Seconds to wait for Firebase before giving up and offering offline play.")]
        [SerializeField] float timeoutSeconds = 10f;

        static FirebaseService _instance;

        public static FirebaseService Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<FirebaseService>();
                    if (_instance == null)
                        _instance = new GameObject("FirebaseService").AddComponent<FirebaseService>();
                }
                return _instance;
            }
        }

        public bool IsReady { get; private set; }
        public bool InitFailed { get; private set; }
        public string InitError { get; private set; }

        /// <summary>True while the phone has a live connection to the Realtime Database.</summary>
        public bool IsConnected { get; private set; }

        public FirebaseAuth Auth { get; private set; }
        public FirebaseDatabase Database { get; private set; }
        public DatabaseReference Root { get; private set; }

        public event Action<bool> ConnectionChanged;

        public float Timeout => timeoutSeconds;

        Task<bool> _initTask;
        DatabaseReference _connectedRef;

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (_connectedRef != null) _connectedRef.ValueChanged -= OnConnectedChanged;
            if (_instance == this) _instance = null;
        }

        /// <summary>Starts Firebase once. Safe to call many times. Returns true when ready.</summary>
        public Task<bool> InitializeAsync()
        {
            // Start once; if the last attempt failed (e.g. no internet), allow a retry.
            if (_initTask == null || (_initTask.IsCompleted && !_initTask.Result))
            {
                InitFailed = false;
                _initTask = InitRoutine();
            }
            return _initTask;
        }

        async Task<bool> InitRoutine()
        {
            try
            {
                var depTask = FirebaseApp.CheckAndFixDependenciesAsync();
                if (!await FinishedInTime(depTask))
                    return Fail("Firebase took too long to start.");

                if (depTask.Result != DependencyStatus.Available)
                    return Fail("Firebase is not available on this device (" + depTask.Result + ").");

                Auth = FirebaseAuth.DefaultInstance;
                Database = string.IsNullOrWhiteSpace(databaseUrl)
                    ? FirebaseDatabase.DefaultInstance
                    : FirebaseDatabase.GetInstance(databaseUrl.Trim());

                // Keeps a copy of data on the phone and queues writes while offline,
                // then syncs them when the connection returns. Must be set before any reference is used.
                try { Database.SetPersistenceEnabled(true); }
                catch (Exception e) { Debug.LogWarning("FirebaseService: persistence not enabled: " + e.Message); }

                Root = Database.RootReference;

                _connectedRef = Database.GetReference(".info/connected");
                _connectedRef.ValueChanged += OnConnectedChanged;

                IsReady = true;
                Debug.Log("FirebaseService: ready. Database = " + Database.App.Options.DatabaseUrl);
                return true;
            }
            catch (Exception e)
            {
                return Fail(FriendlyErrors.From(e));
            }
        }

        bool Fail(string reason)
        {
            InitFailed = true;
            InitError = reason;
            Debug.LogWarning("FirebaseService: " + reason);
            return false;
        }

        void OnConnectedChanged(object sender, ValueChangedEventArgs args)
        {
            if (args.DatabaseError != null) return;
            bool now = args.Snapshot != null && args.Snapshot.Value is bool b && b;
            if (now == IsConnected) return;
            IsConnected = now;
            ConnectionChanged?.Invoke(now);
        }

        /// <summary>Waits for a task, but gives up after the timeout. True if it finished in time.</summary>
        public async Task<bool> FinishedInTime(Task task)
        {
            var winner = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(timeoutSeconds)));
            return winner == task;
        }

        /// <summary>users/{uid}</summary>
        public DatabaseReference UserRef(string uid) => Root.Child("users").Child(uid);
    }
}
