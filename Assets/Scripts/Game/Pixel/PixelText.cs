using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ErlikMasasi.Game.Pixel
{
    public enum TextShadow
    {
        None,

        /// <summary>Sağ alta bir font pikseli gölge (panel üstündeki yazılar).</summary>
        Drop,

        /// <summary>Her yönde koyu kontur + gölge: resimli zeminin üstündeki yazılar okunsun.</summary>
        Outline,
    }

    /// <summary>
    /// Sarmalayan piksel metin. Harfler kalın (dolgun) çizilir ve ekranın gerçek piksellerine oturur.
    /// Yazı, kutusuna sığan en büyük ölçekle çizilir: Scale'den başlar, sığmazsa MinScale'e kadar küçülür.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PixelText : MaskableGraphic
    {
        private static readonly Color ShadowColor = new Color(0.05f, 0.04f, 0.04f, 1f);

        private string text = "";
        private float maxScale = 1f;
        private float minScale = 1f;
        private Align align = Align.Left;
        private TextShadow shadow = TextShadow.Drop;
        private bool centerVertically;

        public override Texture mainTexture => PixelFont.Texture;

        /// <summary>Son çizimde seçilen ölçek.</summary>
        public float UsedScale { get; private set; } = 1f;

        public string Text
        {
            get => text;
            set
            {
                value ??= "";
                if (text == value) return;
                text = value;
                SetVerticesDirty();
            }
        }

        public void Configure(float scale, Align newAlign, bool newShadow) =>
            Configure(scale, newAlign, newShadow ? TextShadow.Drop : TextShadow.None);

        public void Configure(float scale, Align newAlign, TextShadow newShadow, float min = 1f, bool vCenter = false)
        {
            maxScale = Mathf.Max(1f, scale);
            minScale = Mathf.Clamp(min, 1f, maxScale);
            align = newAlign;
            shadow = newShadow;
            centerVertically = vCenter;
            SetVerticesDirty();
        }

        public TextShadow Shadow
        {
            get => shadow;
            set
            {
                shadow = value;
                SetVerticesDirty();
            }
        }

        /// <summary>Ekran pikseli / sahne pikseli (iPhone 15'te 4).</summary>
        private int PhysicalScale
        {
            get
            {
                Canvas c = canvas;
                float f = c != null ? c.rootCanvas.scaleFactor : 1f;
                return Mathf.Max(1, Mathf.RoundToInt(f));
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            if (rect.width <= 0 || string.IsNullOrEmpty(text)) return;

            int ps = PhysicalScale;
            float unit = 1f / ps;

            // Aday ölçekler: ekranda tam sayı piksele düşenler, büyükten küçüğe.
            int kMax = Mathf.Max(ps, Mathf.FloorToInt(maxScale * ps + 0.001f));
            int kMin = Mathf.Max(ps, Mathf.CeilToInt(minScale * ps - 0.001f));
            List<string> lines = null;
            float scale = 1f, bold = 0f;
            for (int k = kMax; k >= kMin; k--)
            {
                scale = k * unit;
                bold = BoldFor(k) * unit;
                lines = PixelFont.Wrap(text, rect.width, scale, bold);
                if (k == kMin || Fits(lines, rect, scale, bold)) break;
            }
            UsedScale = scale;

            float blockTop = rect.yMax;
            if (centerVertically)
            {
                float capBlock = ((lines.Count - 1) * PixelFont.LineHeight + PixelFont.CapHeight) * scale;
                blockTop = rect.yMax - (rect.height - capBlock) / 2f;
            }
            blockTop = Snap(blockTop, ps);

            if (shadow != TextShadow.None)
            {
                Color sc = ShadowColor;
                sc.a = color.a;
                if (shadow == TextShadow.Outline)
                {
                    float o = Mathf.Max(unit, Mathf.Round(scale * ps * 0.5f) * unit);
                    for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if (dx != 0 || dy != 0) Emit(vh, lines, rect, blockTop, scale, bold, dx * o, dy * o, sc, ps);
                }
                Emit(vh, lines, rect, blockTop, scale, bold, scale, -scale, sc, ps);
            }
            Emit(vh, lines, rect, blockTop, scale, bold, 0, 0, color, ps);
        }

        /// <summary>Kalınlık (ekran pikseli): harf pikselinin ~%40'ı; çok küçük ekranda kapalı (harf içleri dolmasın).</summary>
        private static int BoldFor(int glyphPhysical) => glyphPhysical < 2 ? 0 : Mathf.Max(1, Mathf.RoundToInt(glyphPhysical * 0.4f));

        private static float Snap(float v, int ps) => Mathf.Round(v * ps) / ps;

        private static bool Fits(List<string> lines, Rect rect, float scale, float bold)
        {
            float height = ((lines.Count - 1) * PixelFont.LineHeight + PixelFont.InkHeight) * scale;
            if (height > rect.height + 1.01f) return false;
            foreach (string line in lines)
                if (PixelFont.Measure(line, scale, bold) > rect.width + 0.01f) return false;
            return true;
        }

        private void Emit(VertexHelper vh, List<string> lines, Rect rect, float blockTop, float scale, float bold, float dx, float dy, Color col, int ps)
        {
            Color32 c32 = col;
            float lineTop = blockTop;
            foreach (string line in lines)
            {
                float width = PixelFont.Measure(line, scale, bold);
                float x = rect.xMin;
                if (align == Align.Center) x += (rect.width - width) / 2f;
                if (align == Align.Right) x += rect.width - width;
                x = Snap(x, ps);

                foreach (char ch in line)
                {
                    if (PixelFont.TryGet(ch, out Rect uv))
                    {
                        Quad(vh, x + dx, lineTop + dy, scale, uv, c32);
                        if (bold > 0f) Quad(vh, x + dx + bold, lineTop + dy, scale, uv, c32);
                        x += bold;
                    }
                    x += PixelFont.Advance(ch) * scale;
                }
                lineTop -= PixelFont.LineHeight * scale;
            }
        }

        private static void Quad(VertexHelper vh, float x0, float lineTop, float scale, Rect uv, Color32 c32)
        {
            float x1 = x0 + PixelFont.CellW * scale;
            float y1 = lineTop + PixelFont.Top * scale;
            float y0 = y1 - PixelFont.CellH * scale;
            int i = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0), c32, new Vector2(uv.xMin, uv.yMin));
            vh.AddVert(new Vector3(x0, y1), c32, new Vector2(uv.xMin, uv.yMax));
            vh.AddVert(new Vector3(x1, y1), c32, new Vector2(uv.xMax, uv.yMax));
            vh.AddVert(new Vector3(x1, y0), c32, new Vector2(uv.xMax, uv.yMin));
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
