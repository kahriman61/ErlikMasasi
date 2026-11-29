using UnityEngine;

namespace ErlikMasasi.Game.UI
{
    /// <summary>Yeraltı paleti (brifle aynı): kemik, mürekkep, kan kırmızısı, turkuaz.</summary>
    public static class Theme
    {
        public static readonly Color Night = Hex(0x0d0b0a);
        public static readonly Color Background = Hex(0x141110);
        public static readonly Color Blood = Hex(0xa3192a);
        public static readonly Color TealDeep = Hex(0x1f7f6d);
        public static readonly Color Iron = Hex(0x5f574f);
        public static readonly Color Panel = Hex(0x1b1716);
        public static readonly Color PanelLine = Hex(0x353029);
        public static readonly Color Felt = Hex(0x2a1a19);
        public static readonly Color Ink = Hex(0xe9e1d3);
        public static readonly Color Muted = Hex(0xa39a8e);
        public static readonly Color Accent = Hex(0xe85a66);
        public static readonly Color AccentDeep = Hex(0xa3192a);
        public static readonly Color Teal = Hex(0x3fb8a0);
        public static readonly Color DieFace = Hex(0xefebe3);
        public static readonly Color DieFaceSelected = Hex(0xc9eee5);
        public static readonly Color DieFaceDark = Hex(0x2b2321);
        public static readonly Color DiePip = Hex(0x1d1817);
        public static readonly Color Gold = Hex(0xc9b98d);

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f, alpha);

        public static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
