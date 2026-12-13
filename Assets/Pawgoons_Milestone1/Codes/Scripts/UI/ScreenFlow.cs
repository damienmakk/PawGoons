using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Pawgoons.Core;

namespace Pawgoons.UI
{
    public class ScreenFlow : MonoBehaviour
    {
        [SerializeField] GameObject menuPanel;
        [SerializeField] GameObject hudPanel;
        [SerializeField] GameObject completePanel;
        [SerializeField] Button startButton;
        [SerializeField] Button backButton;
        [SerializeField] TMP_Text summaryText;

        SessionManager _session;

        void Start()
        {
            _session = SessionManager.Instance;
            if (_session == null)
            {
                Debug.LogError("ScreenFlow: no SessionManager in the scene.");
                enabled = false;
                return;
            }

            _session.StateChanged += Refresh;
            startButton.onClick.AddListener(_session.StartSession);
            backButton.onClick.AddListener(_session.ReturnToMenu);
            Refresh();
        }

        void OnDestroy()
        {
            if (_session != null) _session.StateChanged -= Refresh;
        }

        void Refresh()
        {
            var state = _session.State;
            menuPanel.SetActive(state == SessionState.Menu);
            hudPanel.SetActive(state == SessionState.Playing);
            completePanel.SetActive(state == SessionState.Complete);

            if (state == SessionState.Complete && summaryText != null && GameManager.Instance != null)
            {
                summaryText.text =
                    $"{GameManager.Instance.PetName} had a great time!\n" +
                    $"Friendship XP: {GameManager.Instance.Stats.friendshipXp}\n" +
                    $"Session bonus: +{PetBalance.SessionBonusXp} XP";
            }
        }
    }
}
