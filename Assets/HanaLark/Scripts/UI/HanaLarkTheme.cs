using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.UI
{
    public static class HanaLarkTheme
    {
        public static readonly Color Background = Hex("0B1018");
        public static readonly Color Surface = Hex("141C27");
        public static readonly Color SurfaceRaised = Hex("1C2735");
        public static readonly Color Accent = Hex("A8E063");
        public static readonly Color AccentDark = Hex("263A22");
        public static readonly Color PrimaryText = Hex("F4F7F2");
        public static readonly Color SecondaryText = Hex("AAB5C0");
        public static readonly Color MutedText = Hex("71808E");
        public static readonly Color Danger = Hex("FF6B6B");
        public static readonly Color Warning = Hex("FFBF69");
        public static readonly Color Divider = Hex("2A3645");

        public static void StyleButton(
            Button button,
            Color background,
            Color foreground,
            float fontSize = 24f)
        {
            if (button == null) return;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = background;
                image.raycastTarget = true;
            }

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.94f, .96f, .94f, 1f);
            colors.pressedColor = new Color(.78f, .84f, .76f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(.45f, .48f, .5f, .5f);
            colors.colorMultiplier = 1f;
            button.colors = colors;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null) return;
            label.color = foreground;
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Bold;
        }

        public static void StyleInput(TMP_InputField input)
        {
            if (input == null) return;
            Image image = input.GetComponent<Image>();
            if (image != null) image.color = SurfaceRaised;
            if (input.textComponent != null)
            {
                input.textComponent.color = PrimaryText;
                input.textComponent.fontSize = 25f;
            }
            if (input.placeholder is TMP_Text placeholder)
            {
                placeholder.color = MutedText;
                placeholder.fontSize = 23f;
            }
            input.selectionColor = new Color(Accent.r, Accent.g, Accent.b, .35f);
        }

        public static void StyleDropdown(TMP_Dropdown dropdown)
        {
            if (dropdown == null) return;
            Image image = dropdown.GetComponent<Image>();
            if (image != null) image.color = SurfaceRaised;
            if (dropdown.captionText != null)
            {
                dropdown.captionText.color = PrimaryText;
                dropdown.captionText.fontSize = 24f;
            }
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString($"#{hex}", out Color color)
                ? color
                : Color.white;
        }
    }
}
