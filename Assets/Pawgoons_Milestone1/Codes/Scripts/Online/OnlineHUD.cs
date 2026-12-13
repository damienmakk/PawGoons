using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pawgoons.Online
{
    /// <summary>
    /// Game scene top bar: who is signed in, online/offline, save status,
    /// the dashboard announcement, pop-up notices, and a Log out button.
    /// Every field is optional except where noted.
    /// </summary>
    public class OnlineHUD : MonoBehaviour
    {
        [SerializeField] string loginSceneName = "Login";

        [Header("Account bar")]
        [SerializeField] TMP_Text accountText;
        [SerializeField] TMP_Text connectionText;
        [SerializeField] TMP_Text saveStatusText;
        [SerializeField] Button signOutButton;
        [SerializeField] TMP_Text signOutLabel;

        [Header("Announcement from the web dashboard")]
        [SerializeField] GameObject announcementPanel;
        [SerializeField] TMP_Text announcementText;

        [Header("Pop-up notice (gifts, sync messages)")]
        [SerializeField] CanvasGroup noticeGroup;
        [SerializeField] TMP_Text noticeText;
        [SerializeField] float noticeSeconds = 2.5f;

        static readonly Color OnlineColor = new Color(0.2f, 0.65f, 0.35f);
        static readonly Color OfflineColor = new Color(0.85f, 0.45f, 0.15f);

        Coroutine _notice;

        IEnumerator Start()
        {
            if (noticeGroup != null) noticeGroup.alpha = 0f;
            if (announcementPanel != null) announcementPanel.SetActive(false);
            if (signOutButton != null) signOutButton.onClick.AddListener(OnSignOut);

            // CloudSaveManager.Instance is set in its Awake, so it exists by now.
            var save = CloudSaveManager.Instance;
            if (save == null)
            {
                Debug.LogError("OnlineHUD: no CloudSaveManager in the scene.");
                yield break;
            }
            save.Notice += ShowNotice;
            save.SaveStatusChanged += OnSaveStatus;
            save.AnnouncementChanged += OnAnnouncement;
            FirebaseService.Instance.ConnectionChanged += OnConnection;

            // Wait until the player is known (CloudSaveManager decides guest vs online).
            yield return new WaitUntil(() => save.IsLoaded);
            RefreshAccount();
            OnSaveStatus(save.SaveStatus);
            OnAnnouncement(save.Announcement);
        }

        void OnDestroy()
        {
            var save = CloudSaveManager.Instance;
            if (save != null)
            {
                save.Notice -= ShowNotice;
                save.SaveStatusChanged -= OnSaveStatus;
                save.AnnouncementChanged -= OnAnnouncement;
            }
            var fb = FindAnyObjectByType<FirebaseService>();
            if (fb != null) fb.ConnectionChanged -= OnConnection;
        }

        void RefreshAccount()
        {
            if (accountText != null)
                accountText.text = AuthSession.IsGuest ? "Guest (offline mode)" : $"Hi, {AuthSession.DisplayName}";
            if (signOutLabel != null)
                signOutLabel.text = AuthSession.IsGuest ? "Log in" : "Log out";
            OnConnection(FirebaseService.Instance.IsConnected);
        }

        void OnConnection(bool connected)
        {
            if (connectionText == null) return;
            bool online = connected && !AuthSession.IsGuest;
            connectionText.text = online ? "Online" : "Offline";
            connectionText.color = online ? OnlineColor : OfflineColor;
        }

        void OnSaveStatus(string status)
        {
            if (saveStatusText != null) saveStatusText.text = status;
        }

        void OnAnnouncement(string text)
        {
            bool has = !string.IsNullOrWhiteSpace(text);
            if (announcementPanel != null) announcementPanel.SetActive(has);
            if (announcementText != null) announcementText.text = has ? text : "";
            if (has && Time.timeSinceLevelLoad > 1f) ShowNotice("New announcement!");
        }

        void OnSignOut()
        {
            var save = CloudSaveManager.Instance;
            if (save != null) save.SignOut(loginSceneName);
        }

        public void ShowNotice(string message)
        {
            if (noticeGroup == null || noticeText == null) return;
            noticeText.text = message;
            if (_notice != null) StopCoroutine(_notice);
            _notice = StartCoroutine(NoticeRoutine());
        }

        IEnumerator NoticeRoutine()
        {
            noticeGroup.alpha = 1f;
            yield return new WaitForSeconds(noticeSeconds);
            for (float t = 0; t < 0.4f; t += Time.deltaTime)
            {
                noticeGroup.alpha = 1f - t / 0.4f;
                yield return null;
            }
            noticeGroup.alpha = 0f;
            _notice = null;
        }
    }
}
