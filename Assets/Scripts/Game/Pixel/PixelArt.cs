using System.Collections.Generic;
using ErlikMasasi.Game.UI;
using ErlikMasasi.Zar;
using UnityEngine;

namespace ErlikMasasi.Game.Pixel
{
    /// <summary>Resources/Art sayfalarından sprite keser; panel ve çubuk gibi basit parçaları paletle kodda çizer.</summary>
    public static class PixelArt
    {
        public const int DieSize = 32;
        public const int JokerFrame = 0;
        public const int FirstTumbleFrame = 7;
        public const int TumbleFrames = 4;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Texture2D> Sheets = new Dictionary<string, Texture2D>();

        // Zar kaplamaları (dice_N.png): 0 kemik, 1 kum, 2 kızıl, 3 yeşil, 4 kara, 5 bal, 6 gök, 7 altın, 8 mor.
        private static readonly Dictionary<string, int> Skins = new Dictionary<string, int>
        {
            { "kemik", 0 }, { "fisilti", 1 }, { "cift_ruh", 2 }, { "cukur", 4 }, { "uc_goz", 2 }, { "balcik", 5 },
            { "tek_tamga", 3 }, { "ulgen", 6 }, { "kara", 4 }, { "kut", 7 }, { "iye", 8 }, { "demir", 8 }, { "kormos", 4 },
        };

        public static Texture2D Sheet(string name)
        {
            if (!Sheets.TryGetValue(name, out Texture2D tex) || tex == null)
            {
                tex = Resources.Load<Texture2D>("Art/" + name);
                if (tex == null) Debug.LogError("Eksik görsel: Resources/Art/" + name);
                Sheets[name] = tex;
            }
            return tex;
        }

        /// <summary>Sol üst köşe koordinatlarıyla kesim.</summary>
        private static Sprite Cut(string sheet, int x, int y, int w, int h, int border = 0)
        {
            string key = sheet + ":" + x + "," + y + "," + w + "," + h;
            if (Cache.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;
            Texture2D tex = Sheet(sheet);
            sprite = Sprite.Create(tex, new Rect(x, tex.height - y - h, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, Vector4.one * border);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite Whole(string sheet)
        {
            Texture2D tex = Sheet(sheet);
            return Cut(sheet, 0, 0, tex.width, tex.height);
        }

        public static int SkinOf(DieDef die) => die != null && Skins.TryGetValue(die.Id, out int skin) ? skin : 0;

        /// <summary>frame: 0 joker, 1-6 yüz, 7-10 yuvarlanma karesi.</summary>
        public static Sprite Die(int skin, int frame) => Cut("dice_" + skin, frame * DieSize, 0, DieSize, DieSize);

        public static Sprite Die(DieDef die, int value) => Die(SkinOf(die), value);

        // ------------------------------------------------------------ kodla çizilen parçalar

        /// <summary>Düz renk 1 piksel (çubuk ve şerit için).</summary>
        public static Sprite Pixel => Generated("pixel", 1, 1, 0, (x, y) => Color.white);

        /// <summary>9-dilimli taş panel: 1 px gece konturu, 1 px açık iç kenar, koyu taş iç.</summary>
        public static Sprite Panel => Generated("panel", 12, 12, 3, (x, y) =>
        {
            bool outer = x == 0 || y == 0 || x == 11 || y == 11;
            bool corner = (x == 0 || x == 11) && (y == 0 || y == 11);
            if (corner) return Color.clear;
            if (outer) return Theme.Night;
            bool highlight = x == 1 || y == 10;
            bool lowlight = x == 10 || y == 1;
            return highlight ? Theme.PanelLine : lowlight ? Theme.Night : Theme.Panel;
        });

        /// <summary>9-dilimli düğme: beyaz tabanlı (renk Image.color ile verilir), alt kenarı koyu.</summary>
        public static Sprite Button => Generated("button", 12, 12, 4, (x, y) =>
        {
            bool corner = (x == 0 || x == 11) && (y == 0 || y == 11);
            if (corner) return Color.clear;
            if (x == 0 || x == 11 || y == 11) return new Color(0.05f, 0.04f, 0.04f);
            if (y <= 2) return new Color(0.05f, 0.04f, 0.04f);
            if (y == 3) return new Color(0.55f, 0.55f, 0.55f);
            if (y == 10) return new Color(1f, 1f, 1f);
            return new Color(0.85f, 0.85f, 0.85f);
        });

        /// <summary>
        /// 9-dilimli yarı saydam plaka: gece konturu, renkli ince çizgi, köşelerde altın tamga çivileri.
        /// Arka plan içinden hafifçe görünür, böylece paneller sahneyle kavga etmez.
        /// </summary>
        public static Sprite BoneFrame(Color line) => Generated("bone" + ColorUtility.ToHtmlStringRGB(line), 16, 16, 5, (x, y) =>
        {
            int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(15 - x, 15 - y));
            int cx = x < 8 ? x : 15 - x;
            int cy = y < 8 ? y : 15 - y;
            if (cx == 0 && cy == 0) return Color.clear;
            // Köşe çivisi: 3x3 elmas, ortası kemik.
            int stud = Mathf.Abs(cx - 2) + Mathf.Abs(cy - 2);
            if (stud == 0) return Theme.DieFace;
            if (stud == 1) return Theme.Gold;
            if (stud == 2 && cx <= 4 && cy <= 4) return Theme.Night;
            if (d == 0) return Theme.Night;
            if (d == 1) return line;
            if (d == 2) return Theme.Night;
            return Theme.Background.WithAlpha(0.82f);
        });

        /// <summary>Kenar karartması: 96x54, sahneye 5 katla gerilir; alfa kademeli (piksel sanatı bantları).</summary>
        public static Sprite Vignette => Generated("vignette", 96, 54, 0, (x, y) =>
        {
            float dx = (x + 0.5f) / 96f * 2f - 1f;
            float dy = (y + 0.5f) / 54f * 2f - 1f;
            float r = Mathf.Sqrt(dx * dx * 0.85f + dy * dy * 1.15f);
            float a = Mathf.Clamp01((r - 0.62f) / 0.6f);
            a = Mathf.Round(a * a * 6f) / 6f * 0.85f;
            return Theme.Night.WithAlpha(a);
        });

        /// <summary>Dolu eşkenar dörtgen (beyaz; renk Image.color ile).</summary>
        public static Sprite Diamond(int size) => Generated("diamond" + size, size, size, 0, (x, y) =>
        {
            float c = (size - 1) / 2f;
            return Mathf.Abs(x - c) + Mathf.Abs(y - c) <= c + 0.25f ? Color.white : Color.clear;
        });

        /// <summary>Yumuşak, kademeli parıltı (merkezde opak, kenarda saydam).</summary>
        public static Sprite Glow(int size) => Generated("glow" + size, size, size, 0, (x, y) =>
        {
            float c = (size - 1) / 2f;
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
            float a = Mathf.Clamp01(1f - d);
            // Piksel sanatına uygun: alfa 4 kademeye yuvarlanır.
            a = Mathf.Round(a * a * 4f) / 4f;
            return new Color(1f, 1f, 1f, a);
        });

        /// <summary>Metin deseninden sprite: '#' beyaz piksel, diğerleri saydam. Satırlar yukarıdan aşağı.</summary>
        public static Sprite Mask(string key, string[] rows)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            return Generated("mask:" + key, w, h, 0, (x, y) =>
            {
                string row = rows[h - 1 - y];
                return x < row.Length && row[x] == '#' ? Color.white : Color.clear;
            });
        }

        private static Sprite Generated(string key, int w, int h, int border, System.Func<int, int, Color> paint)
        {
            if (Cache.TryGetValue("gen:" + key, out Sprite cached) && cached != null) return cached;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "gen_" + key,
                hideFlags = HideFlags.DontSave,
            };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, paint(x, y));
            tex.Apply(false, true);

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
            Cache["gen:" + key] = sprite;
            return sprite;
        }
    }
}
