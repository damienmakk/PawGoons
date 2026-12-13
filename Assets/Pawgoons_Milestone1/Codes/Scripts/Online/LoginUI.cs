using System;
using System.Collections;
using System.Threading.Tasks;
using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pawgoons.Online
{
    /// <summary>
    /// Login scene: log in, create an account, reset a password, or play offline.
    /// All messages to the player go through messageText.
    /// </summary>
    public class LoginUI : MonoBehaviour
    {
        [Header("Scene to open after login (must be in Build Profiles > Scene List)")]
        [SerializeField] string gameSceneName = "Game";

        [Header("Inputs")]
        [SerializeField] TMP_InputField emailInput;
        [SerializeField] TMP_InputField passwordInput;
        [Tooltip("Only shown when creating an account.")]
        [SerializeField] TMP_InputField displayNameInput;

        [Header("Buttons")]
        [SerializeField] Button primaryButton;
        [SerializeField] TMP_Text primaryButtonLabel;
        [SerializeField] Button switchModeButton;
        [SerializeField] TMP_Text switchModeLabel;
        [SerializeField] Button forgotPasswordButton;
        [SerializeField] Button offlineButton;

        [Header("Feedback")]
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text messageText;
        [Tooltip("Optional spinner or 'Please wait' object shown while busy.")]
        [SerializeField] GameObject busyIndicator;

        [Header("Default pet name for new accounts")]
        [SerializeField] string defaultPetName = "Buddy";

        static readonly Color ErrorColor = new Color(0.86f, 0.24f, 0.24f);
        static readonly Color InfoColor = new Color(0.25f, 0.25f, 0.3f);
        static readonly Color SuccessColor = new Color(0.16f, 0.6f, 0.33f);

        bool _registerMode;
        bool _busy;

        void Start()
        {
            primaryButton.onClick.AddListener(OnPrimary);
            switchModeButton.onClick.AddListener(() => SetMode(!_registerMode));
            forgotPasswordButton.onClick.AddListener(OnForgotPassword);
            offlineButton.onClick.AddListener(OnPlayOffline);
            if (passwordInput != null) passwordInput.contentType = TMP_InputField.ContentType.Password;

            SetMode(false);
            StartCoroutine(Boot());
        }

        IEnumerator Boot()
        {
            SetBusy(true);
            Show("Connecting...", InfoColor);
            var init = FirebaseService.Instance.InitializeAsync();
            yield return new WaitUntil(() => init.IsCompleted);
            SetBusy(false);

            if (!init.Result)
            {
                Show("Can't reach the server right now. You can still tap Play offline - " +
                     "your pet is saved on this phone.", ErrorColor);
                yield break;
            }

            // Already signed in from last time? Skip straight to the game.
            var user = FirebaseService.Instance.Auth.CurrentUser;
            if (user != null)
            {
                AuthSession.SetOnline(user.UserId, user.Email, user.DisplayName);
                Show($"Welcome back, {AuthSession.DisplayName}!", SuccessColor);
                _ = OnlineData.TouchLastLogin(user.UserId);
                OnlineData.LogActivity("login", "auto sign-in");
                yield return new WaitForSeconds(0.8f);
                LoadGame();
                yield break;
            }

            Show("Log in to visit your pet.", InfoColor);
        }

        void SetMode(bool register)
        {
            _registerMode = register;
            if (displayNameInput != null) displayNameInput.gameObject.SetActive(register);
            if (forgotPasswordButton != null) forgotPasswordButton.gameObject.SetActive(!register);
            if (titleText != null) titleText.text = register ? "Create your account" : "Welcome to Pawgoons";
            if (primaryButtonLabel != null) primaryButtonLabel.text = register ? "Create account" : "Log in";
            if (switchModeLabel != null)
                switchModeLabel.text = register ? "Have an account? Log in" : "New here? Create an account";
            Show(register ? "Pick a name other players will see." : "Log in to visit your pet.", InfoColor);
        }

        // ---------------- Buttons ----------------

        async void OnPrimary()
        {
            if (_busy) return;

            string email = emailInput.text.Trim();
            string password = passwordInput.text;
            string displayName = displayNameInput != null ? displayNameInput.text.Trim() : "";

            string problem = Validate(email, password, displayName);
            if (problem != null) { Show(problem, ErrorColor); return; }

            if (!FirebaseService.Instance.IsReady)
            {
                Show("Still can't reach the server. Check your internet, or tap Play offline.", ErrorColor);
                StartCoroutine(Boot());
                return;
            }

            SetBusy(true);
            Show(_registerMode ? "Creating your account..." : "Logging in...", InfoColor);
            try
            {
                if (_registerMode) await Register(email, password, displayName);
                else await Login(email, password);
            }
            catch (Exception e)
            {
                Show(FriendlyErrors.ForAuth(e), ErrorColor);
                SetBusy(false);
                return;
            }
            SetBusy(false);
            LoadGame();
        }

        async Task Login(string email, string password)
        {
            var auth = FirebaseService.Instance.Auth;
            var task = auth.SignInWithEmailAndPasswordAsync(email, password);
            if (!await FirebaseService.Instance.FinishedInTime(task))
                throw new TimeoutException("Login timed out");
            var user = task.Result.User;

            AuthSession.SetOnline(user.UserId, user.Email, user.DisplayName);
            Show($"Welcome back, {AuthSession.DisplayName}!", SuccessColor);
            _ = OnlineData.TouchLastLogin(user.UserId);
            OnlineData.LogActivity("login", "email");
            await Task.Delay(600);
        }

        async Task Register(string email, string password, string displayName)
        {
            var auth = FirebaseService.Instance.Auth;
            var task = auth.CreateUserWithEmailAndPasswordAsync(email, password);
            if (!await FirebaseService.Instance.FinishedInTime(task))
                throw new TimeoutException("Sign up timed out");
            var user = task.Result.User;

            try { await user.UpdateUserProfileAsync(new UserProfile { DisplayName = displayName }); }
            catch (Exception e) { Debug.LogWarning("LoginUI: display name not saved on account: " + e.Message); }

            AuthSession.SetOnline(user.UserId, user.Email, displayName);

            // Write the profile and starting pet name. Don't block forever if the database is slow:
            // with persistence on, the write is queued and syncs later anyway.
            var write = OnlineData.CreateProfile(user.UserId, email, displayName, defaultPetName);
            await FirebaseService.Instance.FinishedInTime(write);
            OnlineData.LogActivity("register", "new player joined");

            Show($"Account created! Welcome, {displayName}!", SuccessColor);
            await Task.Delay(800);
        }

        async void OnForgotPassword()
        {
            if (_busy) return;
            string email = emailInput.text.Trim();
            if (string.IsNullOrEmpty(email)) { Show("Type your email above first, then tap Forgot password.", ErrorColor); return; }
            if (!LooksLikeEmail(email)) { Show("That email doesn't look right. Check for typos.", ErrorColor); return; }
            if (!FirebaseService.Instance.IsReady) { Show("Can't reach the server right now. Try again later.", ErrorColor); return; }

            SetBusy(true);
            try
            {
                var task = FirebaseService.Instance.Auth.SendPasswordResetEmailAsync(email);
                if (!await FirebaseService.Instance.FinishedInTime(task))
                    throw new TimeoutException("Reset timed out");
                if (task.IsFaulted) throw task.Exception;
                Show("If that email has an account, a reset link is on its way. Check your inbox (and spam).", SuccessColor);
            }
            catch (Exception e)
            {
                Show(FriendlyErrors.ForAuth(e), ErrorColor);
            }
            SetBusy(false);
        }

        void OnPlayOffline()
        {
            if (_busy) return;
            AuthSession.SetGuest();
            Show("Playing offline. Your pet is saved on this phone only.", InfoColor);
            LoadGame();
        }

        // ---------------- Helpers ----------------

        string Validate(string email, string password, string displayName)
        {
            if (string.IsNullOrEmpty(email)) return "Please enter your email.";
            if (!LooksLikeEmail(email)) return "That email doesn't look right. Example: name@example.com";
            if (string.IsNullOrEmpty(password)) return "Please enter your password.";
            if (_registerMode)
            {
                if (password.Length < 6) return "Password needs at least 6 characters.";
                if (displayName.Length < 2) return "Pick a display name (at least 2 characters).";
                if (displayName.Length > 16) return "Display name can be at most 16 characters.";
            }
            return null;
        }

        static bool LooksLikeEmail(string s)
        {
            int at = s.IndexOf('@');
            return at > 0 && s.LastIndexOf('.') > at + 1 && !s.EndsWith(".") && !s.Contains(" ");
        }

        void Show(string message, Color color)
        {
            if (messageText == null) return;
            messageText.text = message;
            messageText.color = color;
        }

        void SetBusy(bool busy)
        {
            _busy = busy;
            if (busyIndicator != null) busyIndicator.SetActive(busy);
            primaryButton.interactable = !busy;
            switchModeButton.interactable = !busy;
            forgotPasswordButton.interactable = !busy;
            offlineButton.interactable = !busy;
        }

        void LoadGame()
        {
            SceneManager.LoadScene(gameSceneName);
        }
    }
}
