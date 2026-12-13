using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Pawgoons.AR;
using Pawgoons.Core;
using Pawgoons.Pet;

namespace Pawgoons.UI
{
    public class UIManager : MonoBehaviour
    {
        [Header("Sources")]
        [SerializeField] ARImageTracker tracker;

        [Header("HUD text")]
        [SerializeField] TMP_Text statusText;
        [SerializeField] Slider fullnessBar;
        [SerializeField] TMP_Text fullnessLabel;
        [SerializeField] TMP_Text xpLabel;
        [SerializeField] TMP_Text needsLabel;
        [SerializeField] TMP_Text progressLabel;
        [SerializeField] TMP_Text taskListLabel;

        [Header("Action buttons")]
        [SerializeField] Button feedButton;
        [Tooltip("Optional now: petting is done by tapping the pet. Leave empty or hide the button.")]
        [SerializeField] Button petButton;
        [SerializeField] Button playButton;

        [Header("Toast")]
        [SerializeField] CanvasGroup toastGroup;
        [SerializeField] TMP_Text toastText;

        PetController _pet;
        GameObject _petObject;
        bool _petTracked;
        float _barTarget;
        Coroutine _toastRoutine;

        void Start()
        {
            var gm = GameManager.Instance;
            var session = SessionManager.Instance;
            if (gm == null || session == null)
            {
                Debug.LogError("UIManager: needs a GameManager and a SessionManager in the scene.");
                enabled = false;
                return;
            }

            gm.Stats.Changed += RefreshStats;
            session.StateChanged += RefreshState;
            session.ProgressChanged += RefreshProgress;
            tracker.CardSpawned += OnCardSpawned;
            tracker.CardTrackingChanged += OnCardTrackingChanged;
            PetTouchInteraction.Tapped += OnPetTapped;

            feedButton.onClick.AddListener(OnFeedPressed);
            if (petButton != null) petButton.onClick.AddListener(OnPetPressed);
            playButton.onClick.AddListener(OnPlayPressed);

            RefreshStats();
            fullnessBar.value = _barTarget;
            RefreshProgress();
            RefreshState();
            if (toastGroup != null) toastGroup.alpha = 0f;
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.Stats.Changed -= RefreshStats;
            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.StateChanged -= RefreshState;
                SessionManager.Instance.ProgressChanged -= RefreshProgress;
            }
            if (tracker != null)
            {
                tracker.CardSpawned -= OnCardSpawned;
                tracker.CardTrackingChanged -= OnCardTrackingChanged;
            }
            PetTouchInteraction.Tapped -= OnPetTapped;
        }

        void Update()
        {
            if (fullnessBar != null && !Mathf.Approximately(fullnessBar.value, _barTarget))
                fullnessBar.value = Mathf.MoveTowards(fullnessBar.value, _barTarget, Time.deltaTime * 0.6f);
        }

        void OnCardSpawned(string cardName, GameObject instance)
        {
            var pet = instance.GetComponent<PetController>();
            if (pet == null) return;
            _pet = pet;
            _petObject = instance;
            ShowToast($"Meet {GameManager.Instance.PetName}!");
            RefreshState();
        }

        void OnCardTrackingChanged(string cardName, GameObject instance, bool tracked)
        {
            if (instance != _petObject) return;
            _petTracked = tracked;
            RefreshState();
        }

        bool CanAct()
        {
            return _pet != null && _petTracked &&
                   SessionManager.Instance.State == SessionState.Playing;
        }

        void OnFeedPressed()
        {
            if (!CanAct()) return;
            Handle(_pet.Feed(), CareTask.Feed,
                $"Yum! +{PetBalance.FeedFullness:0} Fullness  +{PetBalance.FeedXp} XP");
        }

        void OnPetPressed()
        {
            if (!CanAct()) return;
            Handle(_pet.Pet(), CareTask.Pet,
                $"Aww! +{PetBalance.PetHappiness:0} Happiness  +{PetBalance.PetXp} XP");
        }

        void OnPetTapped(PetTouchInteraction tapped)
        {
            if (_petObject == null || tapped.gameObject != _petObject) return;
            OnPetPressed();
        }

        void OnPlayPressed()
        {
            if (!CanAct()) return;
            Handle(_pet.Play(), CareTask.Play,
                $"Fetch! +{PetBalance.PlayHappiness:0} Happiness  +{PetBalance.PlayXp} XP");
        }

        void Handle(CareResult result, CareTask task, string successMessage)
        {
            string petName = GameManager.Instance.PetName;
            var session = SessionManager.Instance;

            switch (result)
            {
                case CareResult.Success:
                    bool firstTime = session.CompleteTask(task);
                    ShowToast(firstTime
                        ? $"{successMessage}\nTask {session.CompletedCount}/{session.TotalTasks} done!"
                        : successMessage);
                    break;
                case CareResult.TooFull:
                    ShowToast($"{petName} is too full right now!");
                    break;
                case CareResult.TooTired:
                    ShowToast($"{petName} is too tired to play.");
                    break;
                case CareResult.AlreadyHappy:
                    ShowToast($"{petName} is already super happy!");
                    break;
                case CareResult.OnCooldown:
                    ShowToast("One thing at a time...");
                    break;
            }
        }

        void RefreshStats()
        {
            var s = GameManager.Instance.Stats;
            _barTarget = s.fullness / PetBalance.MaxNeed;
            if (fullnessLabel != null) fullnessLabel.text = $"Fullness {Mathf.RoundToInt(s.fullness)}/100";
            if (xpLabel != null) xpLabel.text = $"Friendship XP: {s.friendshipXp}";
            if (needsLabel != null)
                needsLabel.text = $"Happiness {Mathf.RoundToInt(s.happiness)}   Energy {Mathf.RoundToInt(s.energy)}";
        }

        void RefreshProgress()
        {
            var session = SessionManager.Instance;
            if (progressLabel != null)
                progressLabel.text = $"Bonding session {session.CompletedCount}/{session.TotalTasks}";
            if (taskListLabel != null)
                taskListLabel.text =
                    $"Feed - {(session.IsDone(CareTask.Feed) ? "done" : "to do")}\n" +
                    $"Tap pet - {(session.IsDone(CareTask.Pet) ? "done" : "to do")}\n" +
                    $"Play - {(session.IsDone(CareTask.Play) ? "done" : "to do")}";
        }

        void RefreshState()
        {
            string petName = GameManager.Instance.PetName;

            if (_pet == null)
                statusText.text = "Point your camera at the Pawgoons adoption card";
            else if (!_petTracked)
                statusText.text = $"Lost the card - point back at it to find {petName}";
            else
                statusText.text = $"Tap {petName} to pet! Then Feed and Play";

            bool canAct = CanAct();
            feedButton.interactable = canAct;
            if (petButton != null) petButton.interactable = canAct;
            playButton.interactable = canAct;
        }

        void ShowToast(string message)
        {
            if (toastGroup == null || toastText == null || !isActiveAndEnabled) return;
            toastText.text = message;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            toastGroup.alpha = 1f;
            yield return new WaitForSeconds(1.4f);
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                toastGroup.alpha = 1f - Mathf.Clamp01(t / 0.4f);
                yield return null;
            }
            toastGroup.alpha = 0f;
            _toastRoutine = null;
        }
    }
}
