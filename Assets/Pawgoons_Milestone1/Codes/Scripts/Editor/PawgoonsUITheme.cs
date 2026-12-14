using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Pawgoons.EditorTools
{
    public static class PawgoonsUITheme
    {
        const string PanelPath = "Assets/UI/Sprites/pixel_panel.png";
        const string LogoPath = "Assets/UI/Sprites/pawgoons_logo.png";
        const string FontTtf = "Assets/UI/Fonts/Silkscreen-Bold.ttf";
        const string FontAssetPath = "Assets/UI/Fonts/Silkscreen-Bold SDF.asset";

        static readonly Color Cream = Hex("#FFF6E8");
        static readonly Color Cocoa = Hex("#795B43");
        static readonly Color DarkCocoa = Hex("#3F2E20");
        static readonly Color Sage = Hex("#A8BE9D");
        static readonly Color DeepSage = Hex("#6E8F63");
        static readonly Color Blush = Hex("#E6B1B6");
        static readonly Color Rose = Hex("#C9747E");
        static readonly Color Beige = Hex("#E8D4BA");

        [MenuItem("Pawgoons/Apply UI Theme")]
        public static void Apply()
        {
            var panel = LoadPixelSprite(PanelPath, 20f);
            var logo = LoadLogoSprite();
            var font = GetOrCreateFont();
            if (panel == null || font == null)
            {
                EditorUtility.DisplayDialog("Pawgoons UI Theme",
                    "Missing files. Copy the zip's UI folder into Assets so these exist:\n" +
                    PanelPath + "\n" + FontTtf, "OK");
                return;
            }

            var canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            if (canvas == null)
            {
                EditorUtility.DisplayDialog("Pawgoons UI Theme", "No Canvas found in the open scene.", "OK");
                return;
            }
            var root = canvas.transform;
            int missing = 0;
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                Undo.RecordObject(t, "Pawgoons theme");
                t.font = font;
            }
            Tint(Find(root, "MenuPanel"), null, new Color(Cream.r, Cream.g, Cream.b, 0.97f), ref missing);
            Tint(Find(root, "CompletePanel"), null, new Color(Cream.r, Cream.g, Cream.b, 0.97f), ref missing);

            var menu = Find(root, "MenuPanel");
            if (menu != null && logo != null) PlaceLogo(menu, logo);
            Label(Find(root, "Subtitle", "MenuPanel"), DarkCocoa, 30, false,
                  "Scan your pet's adoption card to begin.\nSound on - headphones recommended!", ref missing, true);
            Label(Find(root, "Title", "CompletePanel"), Cocoa, 64, true, "Session complete!", ref missing);
            Label(Find(root, "SummaryText"), DarkCocoa, 40, false, null, ref missing);
            Button(Find(root, "StartButton"), panel, Sage, DarkCocoa, 52, ref missing);
            Button(Find(root, "BackButton"), panel, Sage, DarkCocoa, 44, ref missing);
            Button(Find(root, "SoundToggle"), panel, Beige, DarkCocoa, 34, ref missing, true);
            Button(Find(root, "FeedButton"), panel, Rose, Cream, 48, ref missing);
            Button(Find(root, "PlayButton"), panel, Sage, DarkCocoa, 48, ref missing);

            var petBtn = Find(root, "PetButton");
            if (petBtn != null && petBtn.gameObject.activeSelf)
            {
                Undo.RecordObject(petBtn.gameObject, "Pawgoons theme");
                petBtn.gameObject.SetActive(false);
            }
            SetButtonLayout(Find(root, "FeedButton"), -200f);
            SetButtonLayout(Find(root, "PlayButton"), 200f);

            Label(Find(root, "StatusText"), DarkCocoa, 26, true, null, ref missing);
            Label(Find(root, "FullnessLabel"), DarkCocoa, 30, false, null, ref missing);
            Label(Find(root, "XPLabel"), DarkCocoa, 30, false, null, ref missing);
            Label(Find(root, "NeedsLabel"), DarkCocoa, 28, false, null, ref missing, true);
            Label(Find(root, "ProgressLabel"), Cocoa, 36, true, null, ref missing);
            Label(Find(root, "TaskListLabel"), DarkCocoa, 28, false, null, ref missing, true);

            var bar = Find(root, "FullnessBar");
            if (bar != null)
            {
                StyleImage(bar.Find("Background"), panel, Beige);
                StyleImage(bar.Find("Fill Area/Fill"), panel, DeepSage);
            }
            else missing++;
            Place(Find(root, "StatusText"), new Vector2(0f, -70f), new Vector2(900f, 100f));
            Place(bar, new Vector2(0f, -165f), new Vector2(780f, 36f));
            Place(Find(root, "FullnessLabel"), new Vector2(0f, -210f), new Vector2(860f, 40f));
            Place(Find(root, "XPLabel"), new Vector2(0f, -248f), new Vector2(860f, 40f));
            Place(Find(root, "NeedsLabel"), new Vector2(0f, -286f), new Vector2(860f, 40f));
            Place(Find(root, "ProgressLabel"), new Vector2(0f, -335f), new Vector2(860f, 50f));
            var taskList = Find(root, "TaskListLabel");
            if (taskList != null && taskList.gameObject.activeSelf)
            {
                Undo.RecordObject(taskList.gameObject, "Pawgoons theme");
                taskList.gameObject.SetActive(false);
            }

            var safeArea = Find(root, "SafeArea");
            if (safeArea != null)
            {
                Card(safeArea, "StatsCard", new Vector2(0f, -135f), new Vector2(900f, 240f), panel,
                     new Color(Cream.r, Cream.g, Cream.b, 0.92f));
                Card(safeArea, "StatusPill", new Vector2(0f, -15f), new Vector2(960f, 110f), panel,
                     new Color(Cream.r, Cream.g, Cream.b, 0.92f));
            }
            else missing++;

            var toast = Find(root, "Toast");
            if (toast != null)
            {
                var img = toast.GetComponent<Image>();
                if (img == null) img = Undo.AddComponent<Image>(toast.gameObject);
                Undo.RecordObject(img, "Pawgoons theme");
                SetPixelImage(img, panel, Blush);
                img.raycastTarget = false;
                var rt = toast as RectTransform;
                if (rt != null)
                {
                    Undo.RecordObject(rt, "Pawgoons theme");
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(0f, 400f);
                    rt.sizeDelta = new Vector2(860f, 160f);
                }
                var txt = toast.GetComponentInChildren<TMP_Text>(true);
                if (txt != null)
                {
                    Undo.RecordObject(txt, "Pawgoons theme");
                    var trt = txt.rectTransform;
                    Undo.RecordObject(trt, "Pawgoons theme");
                    trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
                    trt.offsetMin = new Vector2(24f, 12f); trt.offsetMax = new Vector2(-24f, -12f);
                    txt.alignment = TextAlignmentOptions.Center;
                    txt.textWrappingMode = TextWrappingModes.Normal;
                    txt.color = DarkCocoa; txt.fontSize = 30; txt.fontStyle = FontStyles.Normal;
                    txt.raycastTarget = false;
                }
            }
            else missing++;

            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            Debug.Log("Pawgoons UI theme applied" +
                      (missing > 0 ? $" ({missing} named objects were not found - check spelling)." : "."));
        }

        static void PlaceLogo(Transform menu, Sprite logo)
        {
            var oldTitle = Find(menu, "Title", "MenuPanel");
            if (oldTitle != null && oldTitle.gameObject.activeSelf)
            {
                Undo.RecordObject(oldTitle.gameObject, "Pawgoons theme");
                oldTitle.gameObject.SetActive(false);
            }

            var existing = menu.Find("LogoImage");
            GameObject go;
            if (existing != null) go = existing.gameObject;
            else
            {
                go = new GameObject("LogoImage", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(go, "Create LogoImage");
                go.transform.SetParent(menu, false);
            }

            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float aspect = logo.rect.height / logo.rect.width;
            rt.sizeDelta = new Vector2(960f, 960f * aspect);
            rt.anchoredPosition = new Vector2(0f, 330f);

            var img = go.GetComponent<Image>();
            img.sprite = logo;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        static Sprite LoadPixelSprite(string path, float border)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            var b = new Vector4(border, border, border, border);
            if (imp.textureType != TextureImporterType.Sprite || imp.spriteBorder != b || imp.filterMode != FilterMode.Point)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = b;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Sprite LoadLogoSprite()
        {
            var imp = AssetImporter.GetAtPath(LogoPath) as TextureImporter;
            if (imp == null) return null;
            if (imp.textureType != TextureImporterType.Sprite)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        }

        static TMP_FontAsset GetOrCreateFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null) return existing;

            var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
            if (ttf == null) return null;

            var fa = TMP_FontAsset.CreateFontAsset(ttf, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                                                   AtlasPopulationMode.Dynamic, true);
            if (fa == null) return null;
            fa.name = "Silkscreen-Bold SDF";

            string chars = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";
            fa.TryAddCharacters(chars, out _);

            AssetDatabase.CreateAsset(fa, FontAssetPath);
            if (fa.atlasTextures != null)
                foreach (var tex in fa.atlasTextures)
                    if (tex != null) AssetDatabase.AddObjectToAsset(tex, fa);
            if (fa.material != null) AssetDatabase.AddObjectToAsset(fa.material, fa);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        static Transform Find(Transform root, string name, string parentName = null)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != name) continue;
                if (parentName == null || (t.parent != null && t.parent.name == parentName)) return t;
            }
            return null;
        }

        static void SetPixelImage(Image img, Sprite sprite, Color color)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.6f;
            img.color = color;
        }

        static void Tint(Transform t, Sprite sprite, Color color, ref int missing)
        {
            if (t == null) { missing++; return; }
            var img = t.GetComponent<Image>();
            if (img == null) return;
            Undo.RecordObject(img, "Pawgoons theme");
            if (sprite != null) SetPixelImage(img, sprite, color); else img.color = color;
        }

        static void StyleImage(Transform t, Sprite sprite, Color color)
        {
            if (t == null) return;
            var img = t.GetComponent<Image>();
            if (img == null) return;
            Undo.RecordObject(img, "Pawgoons theme");
            SetPixelImage(img, sprite, color);
        }

        static void Label(Transform t, Color color, float size, bool bold, string textIfPlaceholder,
                          ref int missing, bool optional = false)
        {
            if (t == null) { if (!optional) missing++; return; }
            var txt = t.GetComponent<TMP_Text>();
            if (txt == null) return;
            Undo.RecordObject(txt, "Pawgoons theme");
            txt.color = color;
            txt.fontSize = size;
            txt.fontStyle = FontStyles.Normal;
            txt.alignment = TextAlignmentOptions.Center;
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.raycastTarget = false;
            if (textIfPlaceholder != null &&
                (txt.text == "New Text" || string.IsNullOrEmpty(txt.text) || t.name == "Subtitle" || t.name == "Title"))
                txt.text = textIfPlaceholder;
        }

        static void Button(Transform t, Sprite sprite, Color fill, Color textColor, float fontSize,
                           ref int missing, bool optional = false)
        {
            if (t == null) { if (!optional) missing++; return; }

            var img = t.GetComponent<Image>();
            if (img != null)
            {
                Undo.RecordObject(img, "Pawgoons theme");
                SetPixelImage(img, sprite, fill);
            }

            var btn = t.GetComponent<UnityEngine.UI.Button>();
            if (btn != null)
            {
                Undo.RecordObject(btn, "Pawgoons theme");
                var c = btn.colors;
                c.normalColor = Color.white;
                c.highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f);
                c.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
                c.selectedColor = Color.white;
                c.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.8f);
                c.fadeDuration = 0.05f;
                btn.colors = c;
            }

            var txt = t.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                Undo.RecordObject(txt, "Pawgoons theme");
                txt.color = textColor;
                txt.fontSize = fontSize;
                txt.fontStyle = FontStyles.Normal;
                txt.alignment = TextAlignmentOptions.Center;
                txt.raycastTarget = false;
            }
        }

        static void Place(Transform t, Vector2 pos, Vector2 size)
        {
            var rt = t as RectTransform;
            if (rt == null) return;
            Undo.RecordObject(rt, "Pawgoons theme");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void SetButtonLayout(Transform t, float x)
        {
            var rt = t as RectTransform;
            if (rt == null) return;
            Undo.RecordObject(rt, "Pawgoons theme");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 160f);
            rt.sizeDelta = new Vector2(380f, 160f);
        }

        static void Card(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Sprite sprite, Color color)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null) go = existing.gameObject;
            else
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(go, "Create " + name);
                go.transform.SetParent(parent, false);
            }

            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            SetPixelImage(img, sprite, color);
            img.raycastTarget = false;
            go.transform.SetAsFirstSibling();
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
