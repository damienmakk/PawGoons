#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Pawgoons.Core;
using Pawgoons.Online;
using Pawgoons.UI;

namespace Pawgoons.EditorTools
{
    /// <summary>
    /// Menu: Pawgoons > Firebase > Set Up Login + Online UI
    /// Run it with your GAME scene open. It:
    ///   1. adds the online objects (cloud save, top bar, notices) to the game scene and saves it,
    ///   2. creates Assets/Scenes/Login.unity with a full login / sign-up screen,
    ///   3. puts Login first and the game second in the build scene list.
    /// Safe to run again: it removes what it added last time before adding fresh copies.
    /// </summary>
    public static class PawgoonsFirebaseSetup
    {
        const string LoginScenePath = "Assets/Scenes/Login.unity";
        const string OnlineRootName = "Online (Firebase)";
        const string OnlineUiName = "OnlineUI (Firebase)";

        static readonly Color Orange = new Color32(0xF2, 0x8C, 0x28, 0xFF);
        static readonly Color Ink = new Color32(0x3A, 0x2E, 0x26, 0xFF);

        const string ThemeAssetPath = "Assets/Settings/PawgoonsLoginTheme.asset";

        static Sprite _uiSprite, _inputSprite;
        static LoginTheme _theme;

        [MenuItem("Pawgoons/Firebase/Set Up Login + Online UI")]
        public static void SetUpAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var game = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(game.path))
            {
                EditorUtility.DisplayDialog("Pawgoons", "Open your saved GAME scene first, then run this again.", "OK");
                return;
            }
            if (UnityEngine.Object.FindAnyObjectByType<GameManager>() == null ||
                UnityEngine.Object.FindAnyObjectByType<SessionManager>() == null)
            {
                if (!EditorUtility.DisplayDialog("Pawgoons",
                        $"The open scene '{game.name}' has no GameManager or SessionManager.\n" +
                        "Is this really your game scene?", "Continue anyway", "Cancel"))
                    return;
            }

            LoadSprites();
            _theme = LoadOrCreateTheme();
            string themeReport = AutoFillTheme(_theme);
            BuildGameSceneObjects();
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            string gamePath = game.path;
            string gameName = game.name;

            BuildLoginScene(gameName);
            SetBuildScenes(gamePath);

            EditorUtility.DisplayDialog("Pawgoons",
                "Done!\n\n" +
                $"- Added the online UI to '{gameName}'.\n" +
                "- Created Assets/Scenes/Login.unity (now open).\n" +
                "- Build scene list: Login first, then your game.\n" +
                $"- Login look: {AssetDatabase.GetAssetPath(_theme)}\n  {themeReport}\n\n" +
                "Press Play to try logging in.", "Great");
            Selection.activeObject = _theme;
        }

        // ------------------------------------------------------------------ Game scene

        static void BuildGameSceneObjects()
        {
            foreach (var old in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                         .Where(t => t != null && (t.name == OnlineRootName || t.name == OnlineUiName))
                         .Select(t => t.gameObject).ToList())
                UnityEngine.Object.DestroyImmediate(old);

            var canvas = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .FirstOrDefault(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                ?? UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).FirstOrDefault(c => c.isRootCanvas);
            if (canvas == null) canvas = CreateCanvas("Canvas");
            EnsureEventSystem();

            // Root object with the logic scripts.
            var root = new GameObject(OnlineRootName);
            Undo.RegisterCreatedObjectUndo(root, "Pawgoons Firebase");
            var cloud = root.AddComponent<CloudSaveManager>();
            var hud = root.AddComponent<OnlineHUD>();

            // UI container, inside the safe area, drawn on top of existing UI.
            var ui = NewUI(OnlineUiName, canvas.transform);
            Stretch(ui);
            ui.gameObject.AddComponent<SafeAreaFitter>();
            ui.SetAsLastSibling();

            // Top bar
            var bar = NewUI("TopBar", ui);
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1);
            bar.pivot = new Vector2(0.5f, 1); bar.sizeDelta = new Vector2(0, 96); bar.anchoredPosition = Vector2.zero;
            AddImage(bar.gameObject, new Color(1, 1, 1, 0.88f), _uiSprite).raycastTarget = false;
            var h = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(24, 16, 10, 10); h.spacing = 14;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;

            var account = Text(bar, "AccountText", "Hi, Player", 32, Ink, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Flex(account.gameObject, 1);
            var connection = Text(bar, "ConnectionText", "Offline", 28, Ink, TextAlignmentOptions.Midline, FontStyles.Bold);
            Fixed(connection.gameObject, 130);
            var saveStatus = Text(bar, "SaveStatusText", "", 22, new Color(0.4f, 0.36f, 0.32f), TextAlignmentOptions.MidlineLeft);
            Fixed(saveStatus.gameObject, 250);
            var signOut = MakeButton(bar, "SignOutButton", "Log out", Orange, Color.white, 28, out var signOutLabel);
            Fixed(signOut.gameObject, 160);

            // Announcement banner (under the top bar)
            var ann = NewUI("AnnouncementBanner", ui);
            ann.anchorMin = new Vector2(0, 1); ann.anchorMax = new Vector2(1, 1);
            ann.pivot = new Vector2(0.5f, 1); ann.sizeDelta = new Vector2(-40, 80); ann.anchoredPosition = new Vector2(0, -104);
            AddImage(ann.gameObject, new Color32(0xFF, 0xE0, 0x8A, 0xF2), _uiSprite).raycastTarget = false;
            var annText = Text(ann, "AnnouncementText", "Announcement", 28, Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch((RectTransform)annText.transform, 16);

            // Notice pop-up (gifts, sync messages)
            var notice = NewUI("Notice", ui);
            notice.anchorMin = notice.anchorMax = new Vector2(0.5f, 0.5f);
            notice.sizeDelta = new Vector2(900, 130); notice.anchoredPosition = new Vector2(0, 320);
            AddImage(notice.gameObject, new Color(0.15f, 0.12f, 0.1f, 0.88f), _uiSprite).raycastTarget = false;
            var noticeGroup = notice.gameObject.AddComponent<CanvasGroup>();
            noticeGroup.alpha = 0; noticeGroup.interactable = false; noticeGroup.blocksRaycasts = false;
            var noticeText = Text(notice, "NoticeText", "Notice", 32, Color.white, TextAlignmentOptions.Center);
            Stretch((RectTransform)noticeText.transform, 20);

            // Wire the scripts.
            Wire(hud, ("loginSceneName", "Login"),
                ("accountText", account), ("connectionText", connection), ("saveStatusText", saveStatus),
                ("signOutButton", signOut), ("signOutLabel", signOutLabel),
                ("announcementPanel", ann.gameObject), ("announcementText", annText),
                ("noticeGroup", noticeGroup), ("noticeText", noticeText));
            EditorUtility.SetDirty(cloud);
        }

        // ------------------------------------------------------------------ Login scene

        static void BuildLoginScene(string gameSceneName)
        {
            var t = _theme;
            // Keep the database URL pasted into the old Login scene, so a rebuild doesn't lose it.
            string oldDatabaseUrl = ReadOldDatabaseUrl();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = t.backgroundColor;
            camGo.tag = "MainCamera";

            var firebase = new GameObject("FirebaseService").AddComponent<FirebaseService>();
            if (!string.IsNullOrEmpty(oldDatabaseUrl)) Wire(firebase, ("databaseUrl", oldDatabaseUrl));

            var canvas = CreateCanvas("LoginCanvas");
            EnsureEventSystem();

            // Full-screen background (outside the safe area so it fills behind the notch too).
            var bg = NewUI("Background", canvas.transform);
            Stretch(bg);
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.raycastTarget = false;
            if (t.backgroundSprite != null) { bgImg.sprite = t.backgroundSprite; bgImg.color = Color.white; }
            else bgImg.color = t.backgroundColor;

            var safe = NewUI("SafeArea", canvas.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // One centred column. Every item has a preferred and a smaller minimum size, so on short
            // or narrow phones the column shrinks instead of spilling off screen.
            var column = NewUI("Column", safe);
            Stretch(column);
            var v = column.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(48, 48, 40, 40); v.spacing = 18;
            v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = false; v.childForceExpandHeight = false;

            // Logo
            if (t.logo != null)
            {
                var logoRt = NewUI("Logo", column);
                var logoImg = logoRt.gameObject.AddComponent<Image>();
                logoImg.sprite = t.logo; logoImg.preserveAspect = true; logoImg.raycastTarget = false;
                Size(logoRt.gameObject, 860, 460, 420, 240);
            }
            else
            {
                var logoText = ThemedText(column, "Logo", "Pawgoons", 130, new Color32(0x7A, 0x4E, 0x2D, 0xFF), TextAlignmentOptions.Center, false);
                logoText.fontStyle = t.font == null ? FontStyles.Bold : FontStyles.Normal;
                logoText.enableAutoSizing = true; logoText.fontSizeMin = 60; logoText.fontSizeMax = 130;
                Size(logoText.gameObject, 860, 220, 420, 130);
            }

            var title = ThemedText(column, "TitleText", "Welcome to Pawgoons", 34, t.textColor, TextAlignmentOptions.Center);
            title.enableAutoSizing = true; title.fontSizeMin = 20; title.fontSizeMax = 34;
            Size(title.gameObject, 900, 56, 400, 44);

            var message = ThemedText(column, "MessageText", "Log in to visit your pet.", 26, t.textColor, TextAlignmentOptions.Center);
            message.textWrappingMode = TextWrappingModes.Normal;
            message.enableAutoSizing = true; message.fontSizeMin = 18; message.fontSizeMax = 26;
            Size(message.gameObject, 900, 100, 400, 70);

            var displayName = ThemedInput(column, "DisplayNameInput", "Display name", TMP_InputField.ContentType.Standard);
            displayName.characterLimit = 16;
            var email = ThemedInput(column, "EmailInput", "Email", TMP_InputField.ContentType.EmailAddress);
            var password = ThemedInput(column, "PasswordInput", "Password (6+ characters)", TMP_InputField.ContentType.Password);

            Spacer(column, 10);
            var primary = ThemedButton(column, "PrimaryButton", "Log in", true, 40, 600, 128, 96, out var primaryLabel);

            // "Forgot password?" is a small text link: the label itself is the button's graphic.
            var forgotRt = NewUI("ForgotPasswordButton", column);
            var forgotLabel = ThemedText(forgotRt, "Label", "Forgot password?", 24, t.mutedTextColor, TextAlignmentOptions.Center);
            forgotLabel.fontStyle |= FontStyles.Underline;
            forgotLabel.raycastTarget = true;
            Stretch((RectTransform)forgotLabel.transform);
            var forgot = forgotRt.gameObject.AddComponent<Button>();
            forgot.targetGraphic = forgotLabel;
            forgot.colors = LinkColors();
            Size(forgotRt.gameObject, 600, 56, 300, 44);

            var switchMode = ThemedButton(column, "SwitchModeButton", "New here? Create an account", false, 28, 600, 100, 80, out var switchLabel);
            var orText = ThemedText(column, "OrText", "- or -", 22, t.mutedTextColor, TextAlignmentOptions.Center);
            Size(orText.gameObject, 300, 34, 100, 26);
            var offline = ThemedButton(column, "PlayOfflineButton", "Play offline", false, 28, 600, 100, 80, out _);

            var busy = ThemedText(safe, "BusyIndicator", "Please wait...", 28, t.textColor, TextAlignmentOptions.Center);
            var br = (RectTransform)busy.transform;
            br.anchorMin = new Vector2(0, 0); br.anchorMax = new Vector2(1, 0); br.pivot = new Vector2(0.5f, 0);
            br.sizeDelta = new Vector2(0, 70); br.anchoredPosition = new Vector2(0, 30);
            busy.gameObject.SetActive(false);

            var loginGo = new GameObject("LoginUI");
            var login = loginGo.AddComponent<LoginUI>();
            Wire(login, ("gameSceneName", gameSceneName),
                ("emailInput", email), ("passwordInput", password), ("displayNameInput", displayName),
                ("primaryButton", primary), ("primaryButtonLabel", primaryLabel),
                ("switchModeButton", switchMode), ("switchModeLabel", switchLabel),
                ("forgotPasswordButton", forgot), ("offlineButton", offline),
                ("titleText", title), ("messageText", message), ("busyIndicator", busy.gameObject));

            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, LoginScenePath);
        }

        static string ReadOldDatabaseUrl()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LoginScenePath) == null) return "";
            string url = "";
            try
            {
                var old = EditorSceneManager.OpenScene(LoginScenePath, OpenSceneMode.Additive);
                foreach (var root in old.GetRootGameObjects())
                {
                    var fs = root.GetComponentInChildren<FirebaseService>(true);
                    if (fs == null) continue;
                    url = new SerializedObject(fs).FindProperty("databaseUrl")?.stringValue ?? "";
                    break;
                }
                EditorSceneManager.CloseScene(old, true);
            }
            catch (Exception e) { Debug.LogWarning("Pawgoons setup: couldn't read the old database URL: " + e.Message); }
            return url;
        }

        // ------------------------------------------------------------------ Login theme

        static LoginTheme LoadOrCreateTheme()
        {
            var guid = AssetDatabase.FindAssets("t:" + nameof(LoginTheme)).FirstOrDefault();
            if (guid != null)
            {
                var found = AssetDatabase.LoadAssetAtPath<LoginTheme>(AssetDatabase.GUIDToAssetPath(guid));
                if (found != null) return found;
            }
            if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
            var theme = ScriptableObject.CreateInstance<LoginTheme>();
            AssetDatabase.CreateAsset(theme, ThemeAssetPath);
            AssetDatabase.SaveAssets();
            return theme;
        }

        /// <summary>
        /// Looks at the Start screen (ScreenFlow's menu panel) in the open game scene and copies its logo,
        /// font, button sprites and colours into empty theme slots. Returns a one-line report.
        /// </summary>
        static string AutoFillTheme(LoginTheme theme)
        {
            if (!theme.autoFillFromStartScreen) return "Auto fill is off: used the theme as it is.";

            var flow = UnityEngine.Object.FindAnyObjectByType<ScreenFlow>(FindObjectsInactive.Include);
            if (flow == null) return "No Start screen (ScreenFlow) found: used the theme colours.";
            var so = new SerializedObject(flow);
            var menu = so.FindProperty("menuPanel")?.objectReferenceValue as GameObject;
            var start = so.FindProperty("startButton")?.objectReferenceValue as Button;
            if (menu == null) return "ScreenFlow has no Menu Panel: used the theme colours.";

            var found = new List<string>();

            // Buttons: START = green, the next button on the menu (SOUND) = tan.
            if (start != null && CopyButton(start, ref theme.primaryButtonSprite, ref theme.primarySpriteTint,
                    ref theme.primaryButtonColor, ref theme.primaryTextColor, theme))
                found.Add("green button");
            var other = menu.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b != start);
            if (other != null && CopyButton(other, ref theme.secondaryButtonSprite, ref theme.secondarySpriteTint,
                    ref theme.secondaryButtonColor, ref theme.secondaryTextColor, theme))
                found.Add("tan button");

            // Logo: the biggest non-button image with a real sprite that isn't a full-screen background.
            var images = menu.GetComponentsInChildren<Image>(true)
                .Where(i => i.GetComponentInParent<Button>(true) == null).ToList();
            if (theme.logo == null)
            {
                var logo = images
                    .Where(i => i.gameObject != menu && IsProjectSprite(i.sprite) && !IsFullScreen(i.rectTransform))
                    .OrderByDescending(i => i.rectTransform.rect.width * i.rectTransform.rect.height)
                    .FirstOrDefault();
                if (logo != null) { theme.logo = logo.sprite; found.Add("logo"); }
            }

            // Background: the menu panel's own image, or a full-screen image inside it.
            var bg = images.FirstOrDefault(i => i.gameObject == menu) ??
                     images.FirstOrDefault(i => IsFullScreen(i.rectTransform));
            if (bg != null && bg.color.a > 0.5f)
            {
                if (IsProjectSprite(bg.sprite))
                {
                    if (theme.backgroundSprite == null) { theme.backgroundSprite = bg.sprite; found.Add("background image"); }
                }
                else { theme.backgroundColor = bg.color; found.Add("background colour"); }
            }

            // Text colour and font from the menu's own text (e.g. "Scan your pet's adoption card").
            var text = menu.GetComponentsInChildren<TMP_Text>(true)
                .FirstOrDefault(x => x.GetComponentInParent<Button>(true) == null);
            if (text != null)
            {
                theme.textColor = text.color;
                theme.inputTextColor = text.color;
                found.Add("text colour");
                if (theme.font == null && IsCustomFont(text.font)) { theme.font = text.font; found.Add("font"); }
            }

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            return found.Count == 0
                ? "Nothing new to copy from the Start screen."
                : "Copied from your Start screen: " + string.Join(", ", found) + ".";
        }

        static bool CopyButton(Button button, ref Sprite sprite, ref Color tint, ref Color fill, ref Color textColor,
            LoginTheme theme)
        {
            bool any = false;
            var img = button.targetGraphic as Image ?? button.GetComponent<Image>();
            if (img != null && IsProjectSprite(img.sprite))
            {
                if (sprite == null) { sprite = img.sprite; tint = img.color; any = true; }
            }
            else if (img != null && img.color.a > 0.5f)
            {
                fill = img.color; any = true; // plain coloured button: copy its colour
            }
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                textColor = label.color; any = true;
                if (theme.font == null && IsCustomFont(label.font)) theme.font = label.font;
            }
            return any;
        }

        static bool IsProjectSprite(Sprite s)
        {
            if (s == null) return false;
            string path = AssetDatabase.GetAssetPath(s);
            return !string.IsNullOrEmpty(path) && path.StartsWith("Assets/");
        }

        static bool IsCustomFont(TMP_FontAsset f)
        {
            if (f == null) return false;
            return TMP_Settings.defaultFontAsset == null || f != TMP_Settings.defaultFontAsset;
        }

        static bool IsFullScreen(RectTransform rt)
        {
            return rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one;
        }

        // ------------------------------------------------------------------ Themed widgets

        static TextMeshProUGUI ThemedText(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align, bool uppercase = true)
        {
            var t = Text(parent, name, text, size, color, align);
            if (_theme.font != null) t.font = _theme.font;
            t.characterSpacing = _theme.characterSpacing;
            if (uppercase && _theme.uppercaseLabels) t.fontStyle |= FontStyles.UpperCase;
            return t;
        }

        static Button ThemedButton(Transform parent, string name, string label, bool primary, float fontSize,
            float width, float height, float minHeight, out TMP_Text labelText)
        {
            var t = _theme;
            var rt = NewUI(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            var sprite = primary ? t.primaryButtonSprite : t.secondaryButtonSprite;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.color = primary ? t.primarySpriteTint : t.secondarySpriteTint;
                img.type = sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            }
            else
            {
                var fill = primary ? t.primaryButtonColor : t.secondaryButtonColor;
                img.color = fill;
                PixelFrame(rt.gameObject, true);
                // Light strip along the top edge, like the bevel on the Start screen buttons.
                var hi = NewUI("Highlight", rt);
                hi.anchorMin = new Vector2(0, 1); hi.anchorMax = new Vector2(1, 1); hi.pivot = new Vector2(0.5f, 1);
                hi.sizeDelta = new Vector2(0, 8); hi.anchoredPosition = Vector2.zero;
                var hiImg = hi.gameObject.AddComponent<Image>();
                hiImg.color = Color.Lerp(fill, Color.white, 0.3f); hiImg.raycastTarget = false;
            }

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = new Color(0.96f, 0.96f, 0.96f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.6f);
            btn.colors = colors;

            var txt = ThemedText(rt, "Label", label, fontSize, primary ? t.primaryTextColor : t.secondaryTextColor,
                TextAlignmentOptions.Center);
            if (t.font == null) txt.fontStyle |= FontStyles.Bold;
            txt.enableAutoSizing = true; txt.fontSizeMin = 16; txt.fontSizeMax = fontSize;
            Stretch((RectTransform)txt.transform, 14);
            labelText = txt;

            Size(rt.gameObject, width, height, 320, minHeight);
            return btn;
        }

        static TMP_InputField ThemedInput(Transform parent, string name, string placeholder, TMP_InputField.ContentType type)
        {
            var t = _theme;
            var input = MakeInput(parent, name, placeholder, type);
            var go = input.gameObject;

            var img = go.GetComponent<Image>();
            if (img != null)
            {
                if (t.inputSprite != null)
                {
                    img.sprite = t.inputSprite; img.color = Color.white;
                    img.type = t.inputSprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
                }
                else
                {
                    img.sprite = null; img.color = t.inputColor;
                    PixelFrame(go, false);
                }
            }

            if (t.font != null) input.fontAsset = t.font;
            input.pointSize = 30;
            if (input.textComponent != null)
            {
                input.textComponent.color = t.inputTextColor;
                input.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
                input.textComponent.characterSpacing = t.characterSpacing;
            }
            if (input.placeholder is TMP_Text ph)
            {
                ph.fontSize = 26;
                ph.color = new Color(t.mutedTextColor.r, t.mutedTextColor.g, t.mutedTextColor.b, 0.8f);
                ph.alignment = TextAlignmentOptions.MidlineLeft;
                ph.fontStyle = t.uppercaseLabels ? FontStyles.UpperCase : FontStyles.Normal;
                ph.characterSpacing = t.characterSpacing;
            }
            input.customCaretColor = true;
            input.caretColor = t.inputTextColor;
            input.caretWidth = 3;
            input.selectionColor = new Color(t.primaryButtonColor.r, t.primaryButtonColor.g, t.primaryButtonColor.b, 0.6f);
            if (input.textViewport != null)
            {
                input.textViewport.offsetMin = new Vector2(26, 6);
                input.textViewport.offsetMax = new Vector2(-26, -6);
            }

            Size(go, 720, 96, 320, 78);
            return input;
        }

        /// <summary>Dark pixel border, plus a drop shadow for buttons.</summary>
        static void PixelFrame(GameObject go, bool shadow)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = _theme.borderColor;
            outline.effectDistance = new Vector2(4, -4);
            outline.useGraphicAlpha = true;
            if (!shadow) return;
            var s = go.AddComponent<Shadow>();
            s.effectColor = _theme.shadowColor;
            s.effectDistance = new Vector2(0, -9);
        }

        static ColorBlock LinkColors()
        {
            var c = ColorBlock.defaultColorBlock;
            c.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
            c.pressedColor = new Color(0.6f, 0.6f, 0.6f);
            c.disabledColor = new Color(1f, 1f, 1f, 0.4f);
            return c;
        }

        static void Size(GameObject go, float width, float height, float minWidth, float minHeight)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredWidth = width; le.minWidth = minWidth;
            le.preferredHeight = height; le.minHeight = minHeight;
            le.flexibleWidth = 0; le.flexibleHeight = 0;
        }

        static void Spacer(Transform parent, float height)
        {
            var rt = NewUI("Spacer", parent);
            Size(rt.gameObject, 10, height, 0, 0);
        }

        static void SetBuildScenes(string gamePath)
        {
            var list = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(LoginScenePath, true),
                new EditorBuildSettingsScene(gamePath, true),
            };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != LoginScenePath && s.path != gamePath) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ------------------------------------------------------------------ UI helpers

        static void LoadSprites()
        {
            try { _uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"); } catch { _uiSprite = null; }
            try { _inputSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"); } catch { _inputSprite = null; }
        }

        static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            // Use the new Input System module if that package is installed.
            var inputSystemModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModule != null) go.AddComponent(inputSystemModule);
            else go.AddComponent<StandaloneInputModule>();
        }

        static RectTransform NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }

        static Image AddImage(GameObject go, Color color, Sprite sprite)
        {
            var img = go.AddComponent<Image>();
            img.color = color;
            if (sprite != null) { img.sprite = sprite; img.type = Image.Type.Sliced; }
            return img;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
        {
            var rt = NewUI(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.fontStyle = style;
            t.raycastTarget = false;
            return t;
        }

        static Button MakeButton(Transform parent, string name, string label, Color bg, Color fg, float size, out TMP_Text labelText)
        {
            var rt = NewUI(name, parent);
            var img = AddImage(rt.gameObject, bg, _uiSprite);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var t = Text(rt, "Label", label, size, fg, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch((RectTransform)t.transform, 8);
            labelText = t;
            return btn;
        }

        static TMP_InputField MakeInput(Transform parent, string name, string placeholder, TMP_InputField.ContentType type)
        {
            var go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources { inputField = _inputSprite });
            go.name = name;
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            Tall(go, 110);

            var input = go.GetComponent<TMP_InputField>();
            input.contentType = type;
            if (input.textComponent != null) { input.textComponent.fontSize = 40; input.textComponent.color = Ink; }
            if (input.placeholder is TMP_Text ph) { ph.text = placeholder; ph.fontSize = 36; }
            input.pointSize = 40;
            return input;
        }

        static void Tall(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredHeight = height; le.minHeight = height;
        }

        static void Fixed(GameObject go, float width)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredWidth = width; le.minWidth = width;
        }

        static void Flex(GameObject go, float weight)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.flexibleWidth = weight; le.minWidth = 200;
        }

        /// <summary>Fills private [SerializeField] fields, like dragging things into the Inspector.</summary>
        static void Wire(UnityEngine.Object target, params (string field, object value)[] pairs)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in pairs)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogWarning($"Pawgoons setup: field '{field}' not found on {target.GetType().Name}"); continue; }
                if (value is string s) p.stringValue = s;
                else p.objectReferenceValue = value as UnityEngine.Object;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
#endif
