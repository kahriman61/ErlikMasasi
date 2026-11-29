using System;
using UnityEngine;

namespace ErlikMasasi.Game.Pixel
{
    /// <summary>480x270 sahnede sol-üst köşeye göre piksel koordinatlarıyla uGUI kurma yardımcıları.</summary>
    public static class PixelUi
    {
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
            Align align = Align.Left, int scale = 1, bool shadow = true)
        {
            RectTransform rt = Node(parent, name, x, y, w, h);
            var label = rt.gameObject.AddComponent<PixelText>();
            label.raycastTarget = false;
            label.color = color;
            label.Configure(scale, align, shadow);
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
            colors.disabledColor = new Color(0.35f, 0.33f, 0.32f, 1f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            if (onClick != null) button.onClick.AddListener(() => onClick());

            // En az 3 piksel aşağıda: büyük harflerin noktası (İ) koyu çerçeveye düşmesin.
            label = Label(image.transform, "Label", text, 0, Mathf.Max(3, (h - 3 - PixelFont.CellH + 4) / 2), w, PixelFont.CellH, textColor, Align.Center, 1, shadow: false);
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
                label = Label(frame.transform, "Value", "", 0, 1, w, 12, UI.Theme.Ink, Align.Center);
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
}
