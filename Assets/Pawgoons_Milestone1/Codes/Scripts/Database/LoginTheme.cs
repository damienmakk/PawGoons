using TMPro;
using UnityEngine;

namespace Pawgoons.Online
{
    [CreateAssetMenu(fileName = "PawgoonsLoginTheme", menuName = "Pawgoons/Login Theme")]
    public class LoginTheme : ScriptableObject
    {
        public bool autoFillFromStartScreen = true;

        [Header("Logo (the dog and cat Pawgoons image)")]
        public Sprite logo;

        [Header("Font (your pixel TMP font asset)")]
        public TMP_FontAsset font;
        public bool uppercaseLabels = true;
        public float characterSpacing = 2f;

        [Header("Background")]
        public Sprite backgroundSprite;
        public Color backgroundColor = new Color32(0xD3, 0xCB, 0xBF, 0xFF);

        [Header("Text")]
        public Color textColor = new Color32(0x3A, 0x31, 0x29, 0xFF);
        public Color mutedTextColor = new Color32(0x6E, 0x62, 0x55, 0xFF);

        [Header("Green buttons (Log in / Create account)")]
        public Sprite primaryButtonSprite;
        public Color primarySpriteTint = Color.white;
        public Color primaryButtonColor = new Color32(0x9C, 0xAF, 0x8F, 0xFF);
        public Color primaryTextColor = new Color32(0x38, 0x41, 0x31, 0xFF);

        [Header("Tan buttons (Play offline / switch mode)")]        [Tooltip("Optional. Your SOUND button sprite. Empty = drawn pixel-style button in the colour below.")]
        public Sprite secondaryButtonSprite;
        public Color secondarySpriteTint = Color.white;
        public Color secondaryButtonColor = new Color32(0xDA, 0xC3, 0xAA, 0xFF);
        public Color secondaryTextColor = new Color32(0x4A, 0x3B, 0x2E, 0xFF);

        [Header("Drawn buttons and input boxes (used when there is no sprite)")]
        public Color borderColor = new Color32(0x3B, 0x34, 0x2C, 0xFF);
        public Color shadowColor = new Color(0f, 0f, 0f, 0.28f);

        [Header("Input boxes")]
        public Sprite inputSprite;
        public Color inputColor = new Color32(0xEE, 0xE8, 0xDE, 0xFF);
        public Color inputTextColor = new Color32(0x3A, 0x31, 0x29, 0xFF);
    }
}
