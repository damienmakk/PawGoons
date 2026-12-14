using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Pawgoons.AR;
using Pawgoons.Pet;

namespace Pawgoons.Core
{
    public enum Sfx { Click, Feed, Pet, Play, TaskDone, SessionComplete, CardFound, CardLost }

    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Range(0f, 1f)] [SerializeField] float volume = 0.8f;

        const string MuteKey = "pawgoons_muted";

        AudioSource _source;
        readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        bool _muted;
        int _lastTaskCount;
        ARImageTracker _tracker;
        TMP_Text _toggleLabel;

       [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
static void Hook()
{
    SceneManager.sceneLoaded += (scene, mode) => Bootstrap();
}

static void Bootstrap()
{
    if (Instance == null && FindFirstObjectByType<AudioManager>() == null)
        new GameObject("AudioManager").AddComponent<AudioManager>();
}

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            Load(Sfx.Click, "click");
            Load(Sfx.Feed, "feed");
            Load(Sfx.Pet, "pet");
            Load(Sfx.Play, "play");
            Load(Sfx.TaskDone, "task_done");
            Load(Sfx.SessionComplete, "session_complete");
            Load(Sfx.CardFound, "card_found");
            Load(Sfx.CardLost, "card_lost");

            _muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            AudioListener.volume = _muted ? 0f : 1f;
        }

        void Start()
        {
            PetController.CareSucceeded += OnCareSucceeded;

            var session = SessionManager.Instance;
            if (session != null)
            {
                session.ProgressChanged += OnProgressChanged;
                session.SessionCompleted += OnSessionCompleted;
            }

            _tracker = FindFirstObjectByType<ARImageTracker>();
            if (_tracker != null) _tracker.CardTrackingChanged += OnCardTrackingChanged;

            foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (b.name == "SoundToggle")
                {
                    _toggleLabel = b.GetComponentInChildren<TMP_Text>(true);
                    b.onClick.AddListener(ToggleMute);
                }
                b.onClick.AddListener(() => Play(Sfx.Click));
            }
            RefreshToggleLabel();
        }

        void OnDestroy()
        {
            PetController.CareSucceeded -= OnCareSucceeded;
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.ProgressChanged -= OnProgressChanged;
                SessionManager.Instance.SessionCompleted -= OnSessionCompleted;
            }
            if (_tracker != null) _tracker.CardTrackingChanged -= OnCardTrackingChanged;
            if (Instance == this) Instance = null;
        }

        public void Play(Sfx id)
        {
            if (_muted || _source == null) return;
            if (_clips.TryGetValue(id, out var clip) && clip != null)
                _source.PlayOneShot(clip, volume);
        }

        public void ToggleMute()
        {
            _muted = !_muted;
            PlayerPrefs.SetInt(MuteKey, _muted ? 1 : 0);
            AudioListener.volume = _muted ? 0f : 1f;
            RefreshToggleLabel();
        }

        void OnCareSucceeded(CareTask task)
        {
            switch (task)
            {
                case CareTask.Feed: Play(Sfx.Feed); break;
                case CareTask.Pet: Play(Sfx.Pet); break;
                case CareTask.Play: Play(Sfx.Play); break;
            }
        }

        void OnProgressChanged()
        {
            int count = SessionManager.Instance.CompletedCount;
            if (count > _lastTaskCount) StartCoroutine(PlayAfter(Sfx.TaskDone, 0.35f));
            _lastTaskCount = count;
        }

        void OnSessionCompleted()
        {
            Play(Sfx.SessionComplete);
        }

        void OnCardTrackingChanged(string cardName, GameObject instance, bool tracked)
        {
            var session = SessionManager.Instance;
            if (session == null || session.State != SessionState.Playing) return;
            Play(tracked ? Sfx.CardFound : Sfx.CardLost);
        }


        IEnumerator PlayAfter(Sfx id, float delay)
        {
            yield return new WaitForSeconds(delay);
            Play(id);
        }

        void Load(Sfx id, string resourceName)
        {
            var clip = Resources.Load<AudioClip>("Sfx/" + resourceName);
            if (clip == null) Debug.LogWarning($"AudioManager: missing clip Resources/Sfx/{resourceName}");
            _clips[id] = clip;
        }

        void RefreshToggleLabel()
        {
            if (_toggleLabel != null) _toggleLabel.text = _muted ? "Sound: Off" : "Sound: On";
        }
    }
}
