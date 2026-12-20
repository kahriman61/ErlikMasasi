using System.Collections.Generic;
using UnityEngine;

namespace ErlikMasasi.Game.Pixel
{
    public enum Align
    {
        Left,
        Center,
        Right,
    }

    /// <summary>font.png atlasını okur; değişken genişlikli, Türkçe karakterli piksel font (Zar Hanı'ndan).</summary>
    public static class PixelFont
    {
        public const int CellW = 8;
        public const int CellH = 13;
        public const int Top = 2;
        public const int Cols = 16;
        public const int LineHeight = 11;

        /// <summary>Büyük harfin yüksekliği (satırın üstünden taban çizgisine), font pikseli.</summary>
        public const int CapHeight = 7;

        /// <summary>Satırın üstünden alt uzantının (g, ş, ç) dibine, font pikseli.</summary>
        public const int InkHeight = 9;

        private struct Glyph
        {
            public int Col;
            public int Row;
            public int Width;
        }

        private static Dictionary<char, Glyph> glyphs;

        public static Texture2D Texture => PixelArt.Sheet("font");

        private static void Load()
        {
            glyphs = new Dictionary<char, Glyph>();
            TextAsset asset = Resources.Load<TextAsset>("Art/font");
            if (asset == null)
            {
                Debug.LogError("Eksik font tanımı: Resources/Art/font.txt");
                return;
            }

            string[] lines = asset.text.Split('\n');
            string chars = lines[0].TrimEnd('\r');
            string[] widths = lines[1].Trim().Split(',');
            for (int i = 0; i < chars.Length; i++)
            {
                glyphs[chars[i]] = new Glyph { Col = i % Cols, Row = i / Cols, Width = int.Parse(widths[i]) };
            }
        }

        public static bool Has(char c)
        {
            if (glyphs == null) Load();
            return glyphs.ContainsKey(c);
        }

        /// <summary>Bir harfin ilerlemesi (font pikseli, 1 piksel ara dahil).</summary>
        public static int Advance(char c)
        {
            if (glyphs == null) Load();
            if (c == ' ') return 4;
            return glyphs.TryGetValue(c, out Glyph g) ? g.Width + 1 : 4;
        }

        /// <summary>Ölçek 1, kalınlık yok: font pikseli genişlik.</summary>
        public static int Measure(string s)
        {
            int w = 0;
            foreach (char c in s) w += Advance(c);
            return Mathf.Max(0, w - 1);
        }

        /// <summary>
        /// Sahne pikseli genişlik: her font pikseli <paramref name="scale"/> kadar, kalın harfler <paramref name="bold"/> kadar geniş.
        /// </summary>
        public static float Measure(string s, float scale, float bold)
        {
            float w = 0;
            foreach (char c in s) w += Advance(c) * scale + (c != ' ' && Has(c) ? bold : 0f);
            return Mathf.Max(0f, w - scale);
        }

        public static bool TryGet(char c, out Rect uv)
        {
            if (glyphs == null) Load();
            if (!glyphs.TryGetValue(c, out Glyph g))
            {
                uv = default;
                return false;
            }

            Texture2D tex = Texture;
            float u = (float)(g.Col * CellW) / tex.width;
            float h = (float)CellH / tex.height;
            float v = 1f - (g.Row + 1) * (float)CellH / tex.height;
            uv = new Rect(u, v, (float)CellW / tex.width, h);
            return true;
        }

        /// <summary>Metni sahne pikseli genişliğe göre sarar (\n yeni paragraf).</summary>
        public static List<string> Wrap(string text, float maxWidth, float scale, float bold)
        {
            var result = new List<string>();
            foreach (string paragraph in text.Split('\n'))
            {
                if (maxWidth <= 0)
                {
                    result.Add(paragraph);
                    continue;
                }

                string line = "";
                foreach (string word in paragraph.Split(' '))
                {
                    string candidate = line.Length == 0 ? word : line + " " + word;
                    if (Measure(candidate, scale, bold) <= maxWidth + 0.01f)
                    {
                        line = candidate;
                        continue;
                    }
                    if (line.Length > 0) result.Add(line);
                    line = word;
                }
                result.Add(line);
            }
            return result;
        }
    }
}
