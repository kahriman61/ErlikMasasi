using System;
using UnityEngine;

namespace ErlikMasasi.Game.Pixel
{
    /// <summary>480x270 sahnede sol-üst köşeye göre piksel koordinatlarıyla uGUI kurma yardımcıları.</summary>
    public static class PixelUi
    {
        /// <summary>Gövde yazısının hedef ölçeği (iPhone 15'te 5 ekran pikseli harf pikseli); sığmazsa küçülür.</summary>
        public const float Body = 1.25f;

        /// <summary>Pencerelerde ve geniş alanlarda okunaklı büyük gövde yazısı.</summary>
        public const float Large = 1.5f;

        public static RectTransform Node(Transform parent, string name, int x, int y, int w, int h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Place(rt, x, y, w, h);
            return rt;
        }

        /// <summary>Ebeveynin sol üst köşesine göre konum (y aşağı doğru artar).</summary>
        public static void Place(RectTransform rt, int x, int y, int w, int h)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        public static UnityEngine.UI.Image Image(Transform parent, string name, Sprite sprite, int x, int y, int w, int h, Color? color = null, bool sliced = false)
        {
            RectTransform rt = Node(parent, name, x, y, w, h);
            var image = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.color = color ?? Color.white;
            image.raycastTarget = false;
            return image;
        }

        public static UnityEngine.UI.Image Panel(Transform parent, string name, int x, int y, int w, int h, Color? tint = null) =>
            Image(parent, name, PixelArt.Panel, x, y, w, h, tint, sliced: true);

        public static PixelText Label(Transform parent, string name, string text, int x, int y, int w, int h, Color color,
            Align align = Align.Left, float scale = Body, bool shadow = true)
            => Label(parent, name, text, x, y, w, h, color, align, scale, shadow ? TextShadow.Drop : TextShadow.None);

        public static PixelText Label(Transform parent, string name, string text, int x, int y, int w, int h, Color color,
            Align align, float scale, TextShadow shadow, bool vCenter = false)
        {
            RectTransform rt = Node(parent, name, x, y, w, h);
            var label = rt.gameObject.AddComponent<PixelText>();
            label.raycastTarget = false;
            label.color = color;
            label.Configure(scale, align, shadow, 1f, vCenter);
            label.Text = text;
            return label;
        }

        public static UnityEngine.UI.Button Button(Transform parent, string name, string text, int x, int y, int w, int h,
            Color fill, Color textColor, Action onClick, out PixelText label)
        {
            UnityEngine.UI.Image image = Image(parent, name, PixelArt.Button, x, y, w, h, fill, sliced: true);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;

            UnityEngine.UI.ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            // Pasif düğme koyulaşır; yazısı ButtonLabelTint ile açık renge döner (koyu üstüne siyah okunmuyordu).
            colors.disabledColor = new Color(0.3f, 0.28f, 0.27f, 1f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            if (onClick != null) button.onClick.AddListener(() => onClick());

            // Yazı düğmenin yüzüne (üst kontur ile alttaki 3 piksellik gölge arası) ortalanır.
            label = Label(image.transform, "Label", text, 3, 2, w - 6, h - 6, textColor, Align.Center, Large, TextShadow.None, vCenter: true);
            var tint = image.gameObject.AddComponent<ButtonLabelTint>();
            tint.Init(button, label);
            return button;
        }

        /// <summary>Puan çubuğu: çerçeve + dolgu + yazı.</summary>
        public static ScoreBar Bar(Transform parent, string name, int x, int y, int w, Color fill) => new ScoreBar(parent, name, x, y, w, fill);

        public sealed class ScoreBar
        {
            private readonly UnityEngine.UI.Image frame;
            private readonly RectTransform fill;
            private readonly PixelText label;
            private readonly int innerWidth;
            private readonly Color color;

            public ScoreBar(Transform parent, string name, int x, int y, int w, Color fillColor)
            {
                color = fillColor;
                innerWidth = w - 4;
                frame = Image(parent, name, PixelArt.Pixel, x, y, w, 13, UI.Theme.Night);
                Image(frame.transform, "Back", PixelArt.Pixel, 1, 1, w - 2, 11, UI.Theme.Panel);
                fill = Image(frame.transform, "Fill", PixelArt.Pixel, 2, 2, 0, 9, fillColor).rectTransform;
                label = Label(frame.transform, "Value", "", 0, 0, w, 13, UI.Theme.Ink, Align.Center, Body, TextShadow.Outline, vCenter: true);
            }

            public void Set(int score, int target, bool active)
            {
                int width = Mathf.RoundToInt(innerWidth * Mathf.Clamp01(score / (float)Mathf.Max(1, target)));
                fill.sizeDelta = new Vector2(width, 9);
                label.Text = score + " / " + target;
                frame.color = active ? color : UI.Theme.Night;
            }
        }
    }

    /// <summary>
    /// Düğme pasifken yazısını okunur açık renge çevirir, etkinleşince asıl rengine döndürür.
    /// Asıl renk her yazışta (label.color) güncellenebilir: pasifken atanan renk de saklanır.
    /// </summary>
    public sealed class ButtonLabelTint : MonoBehaviour
    {
        public static readonly Color DisabledText = new Color(0.72f, 0.68f, 0.63f, 1f);

        private UnityEngine.UI.Button button;
        private PixelText label;
        private Color enabledColor;
        private bool shownDisabled;

        public void Init(UnityEngine.UI.Button target, PixelText text)
        {
            button = target;
            label = text;
            enabledColor = text.color;
        }

        /// <summary>Etkin hâldeki yazı rengini değiştirir (pasifken de çağrılabilir).</summary>
        public void SetColor(Color c)
        {
            enabledColor = c;
            if (!shownDisabled) label.color = c;
        }

        private void LateUpdate()
        {
            if (button == null || label == null) return;
            bool disabled = !button.IsInteractable();
            if (!disabled && !shownDisabled && label.color != enabledColor) enabledColor = label.color;
            if (disabled == shownDisabled) return;
            shownDisabled = disabled;
            label.color = disabled ? DisabledText : enabledColor;
        }
    }
}
