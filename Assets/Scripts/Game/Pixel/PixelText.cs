using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ErlikMasasi.Game.Pixel
{
    /// <summary>Tam sayı ölçekli, sarmalayan piksel metin. Tüm harfler tek bir ızgaraya oturur.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PixelText : MaskableGraphic
    {
        private string text = "";
        private int scale = 1;
        private Align align = Align.Left;
        private bool shadow = true;

        public override Texture mainTexture => PixelFont.Texture;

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

        public void Configure(int newScale, Align newAlign, bool newShadow)
        {
            scale = Mathf.Max(1, newScale);
            align = newAlign;
            shadow = newShadow;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            if (rect.width <= 0 || string.IsNullOrEmpty(text)) return;

            List<string> lines = PixelFont.Wrap(text, Mathf.RoundToInt(rect.width) / scale);
            if (shadow) Emit(vh, lines, rect, scale, -scale, new Color(0.05f, 0.04f, 0.04f, color.a));
            Emit(vh, lines, rect, 0, 0, color);
        }

        private void Emit(VertexHelper vh, List<string> lines, Rect rect, int dx, int dy, Color col)
        {
            Color32 c32 = col;
            int lineTop = Mathf.RoundToInt(rect.yMax);
            foreach (string line in lines)
            {
                int width = PixelFont.Measure(line) * scale;
                int x = Mathf.RoundToInt(rect.xMin);
                if (align == Align.Center) x += (Mathf.RoundToInt(rect.width) - width) / 2;
                if (align == Align.Right) x += Mathf.RoundToInt(rect.width) - width;

                foreach (char ch in line)
                {
                    if (PixelFont.TryGet(ch, out Rect uv))
                    {
                        float x0 = x + dx;
                        float x1 = x0 + PixelFont.CellW * scale;
                        float y1 = lineTop + dy + PixelFont.Top * scale;
                        float y0 = y1 - PixelFont.CellH * scale;
                        int i = vh.currentVertCount;
                        vh.AddVert(new Vector3(x0, y0), c32, new Vector2(uv.xMin, uv.yMin));
                        vh.AddVert(new Vector3(x0, y1), c32, new Vector2(uv.xMin, uv.yMax));
                        vh.AddVert(new Vector3(x1, y1), c32, new Vector2(uv.xMax, uv.yMax));
                        vh.AddVert(new Vector3(x1, y0), c32, new Vector2(uv.xMax, uv.yMin));
                        vh.AddTriangle(i, i + 1, i + 2);
                        vh.AddTriangle(i, i + 2, i + 3);
                    }
                    x += PixelFont.Advance(ch) * scale;
                }
                lineTop -= PixelFont.LineHeight * scale;
            }
        }
    }
}
