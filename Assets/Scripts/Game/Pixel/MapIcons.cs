using ErlikMasasi.Map;
using UnityEngine;

namespace ErlikMasasi.Game.Pixel
{
    /// <summary>
    /// Kat haritasının piksel ikonları (briftaki çizgi ikonların 12x12 karşılıkları): zar, boynuzlu zar,
    /// soru, alev, tamga, göz, tütsü kâsesi, köprü, davul ve kat beyinin boynuzlu yüzü.
    /// </summary>
    public static class MapIcons
    {
        private static readonly string[] Masa =
        {
            ".##########.",
            "#..........#",
            "#.##.......#",
            "#.##.......#",
            "#..........#",
            "#....##....#",
            "#....##....#",
            "#..........#",
            "#.......##.#",
            "#.......##.#",
            "#..........#",
            ".##########.",
        };

        private static readonly string[] Zorlu =
        {
            "#..........#",
            "#..........#",
            ".#........#.",
            "..#......#..",
            "..########..",
            "..#......#..",
            "..#.##...#..",
            "..#.##...#..",
            "..#...##.#..",
            "..#...##.#..",
            "..#......#..",
            "..########..",
        };

        private static readonly string[] Bilinmez =
        {
            "....####....",
            "...##..##...",
            "..##....##..",
            "........##..",
            ".......##...",
            "......##....",
            ".....##.....",
            ".....##.....",
            "............",
            ".....##.....",
            ".....##.....",
            "............",
        };

        private static readonly string[] Ocak =
        {
            "......#.....",
            ".....##.....",
            ".....#.#....",
            "....#..#....",
            "...#....#...",
            "...#.#..#...",
            "..#..##..#..",
            "..#.#..#.#..",
            "..#.#..#.#..",
            "...#....#...",
            "....####....",
            "############",
        };

        private static readonly string[] Tamga =
        {
            ".....##.....",
            ".#...##...#.",
            ".#...##...#.",
            "..#..##..#..",
            "...######...",
            ".....##.....",
            ".....##.....",
            ".....##.....",
            ".....##.....",
            "...######...",
            "............",
            "............",
        };

        private static readonly string[] Cadir =
        {
            "............",
            "............",
            "....####....",
            "..##....##..",
            ".#...##...#.",
            "#...####...#",
            "#...####...#",
            ".#...##...#.",
            "..##....##..",
            "....####....",
            "............",
            "............",
        };

        private static readonly string[] Sunak =
        {
            "...#....#...",
            "..#....#....",
            "...#....#...",
            "..#....#....",
            "............",
            "############",
            "#..........#",
            ".#........#.",
            "..#......#..",
            "...######...",
            "............",
            "............",
        };

        private static readonly string[] Kopru =
        {
            "............",
            "............",
            "....####....",
            "..##....##..",
            ".#........#.",
            "#..........#",
            "#..#....#..#",
            "#..#....#..#",
            "#..#....#..#",
            "#..#....#..#",
            "............",
            "............",
        };

        private static readonly string[] Davul =
        {
            "....####....",
            "..##..#.##..",
            ".#....#...#.",
            ".#.#..#...#.",
            "#.....#....#",
            "############",
            "#.....#....#",
            ".#....#.#.#.",
            ".#....#...#.",
            "..##..#.##..",
            "....####....",
            "............",
        };

        private static readonly string[] KatBeyi =
        {
            "#..............#",
            "#..............#",
            ".#............#.",
            ".##..........##.",
            "..##........##..",
            "...##########...",
            "...#........#...",
            "...#........#...",
            "...#.##..##.#...",
            "...#........#...",
            "...#........#...",
            "....#......#....",
            "....#.####.#....",
            ".....#....#.....",
            "......####......",
            "................",
        };

        private static readonly string[] Kalp =
        {
            ".##...##.",
            "####.####",
            "#########",
            "#########",
            ".#######.",
            "..#####..",
            "...###...",
            "....#....",
        };

        private static readonly string[] Kut =
        {
            "..#####..",
            ".#.....#.",
            "#...#...#",
            "#...#...#",
            "#.#####.#",
            "#...#...#",
            "#...#...#",
            ".#.....#.",
            "..#####..",
        };

        // Dağınık runik işaretler (Orhun yazısını andıran süslemeler).
        private static readonly string[][] Runes =
        {
            new[] { "#...#", ".#.#.", ".#.#.", "..#..", "..#.." },
            new[] { "#...#", ".#.#.", "..#..", ".#.#.", "#...#" },
            new[] { "..#..", ".#.#.", "#####", "#...#", "#...#" },
            new[] { "#..#.", "#.#..", "##...", "#.#..", "#..#." },
            new[] { "#....", "##...", "#.#..", "##...", "#...." },
            new[] { "..#..", "..##.", "###..", ".##..", "..#.." },
        };

        public static Sprite ForType(MapNodeType type)
        {
            switch (type)
            {
                case MapNodeType.Masa: return PixelArt.Mask("masa", Masa);
                case MapNodeType.ZorluMasa: return PixelArt.Mask("zorlu", Zorlu);
                case MapNodeType.Bilinmez: return PixelArt.Mask("bilinmez", Bilinmez);
                case MapNodeType.Ocak: return PixelArt.Mask("ocak", Ocak);
                case MapNodeType.TamgaTezgahi: return PixelArt.Mask("tamga", Tamga);
                case MapNodeType.KizlarinCadiri: return PixelArt.Mask("cadir", Cadir);
                case MapNodeType.Sunak: return PixelArt.Mask("sunak", Sunak);
                case MapNodeType.KatBeyi: return Boss;
                default: return PixelArt.Mask("masa", Masa);
            }
        }

        public static Sprite Bridge => PixelArt.Mask("kopru", Kopru);
        public static Sprite Drum => PixelArt.Mask("davul", Davul);
        public static Sprite Boss => PixelArt.Mask("katbeyi", KatBeyi);
        public static Sprite Heart => PixelArt.Mask("kalp", Kalp);
        public static Sprite Coin => PixelArt.Mask("kut", Kut);
        public static Sprite Tamgacik => PixelArt.Mask("tamga", Tamga);
        public static Sprite Flame => PixelArt.Mask("ocak", Ocak);
        public static int RuneCount => Runes.Length;
        public static Sprite Rune(int i) => PixelArt.Mask("rune" + i, Runes[i % Runes.Length]);
    }
}
