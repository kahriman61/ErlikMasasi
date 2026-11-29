using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Common;

namespace ErlikMasasi.Zar
{
    public enum Rarity
    {
        Common,
        Uncommon,
        Rare,
        Legendary,
    }

    /// <summary>
    /// Bir zarın tanımı: yüz ağırlıkları ve özel kurallar. Ağırlıklar Zar Hanı'ndan alınmıştır.
    /// </summary>
    public sealed class DieDef
    {
        public DieDef(string id, string name, string desc, int[] weights, Rarity rarity, int price, int jokerFace = 0, int maxInSet = 0)
        {
            if (weights == null || weights.Length != 6 || weights.Sum() <= 0) throw new ArgumentException("6 yüz ağırlığı gerekli", nameof(weights));
            Id = id;
            Name = name;
            Desc = desc;
            Weights = weights;
            Rarity = rarity;
            Price = price;
            JokerFace = jokerFace;
            MaxInSet = maxInSet;
        }

        public string Id { get; }
        public string Name { get; }
        public string Desc { get; }

        /// <summary>1..6 yüzlerinin tam sayı ağırlıkları.</summary>
        public int[] Weights { get; }

        public Rarity Rarity { get; }

        /// <summary>Kut fiyatı; 0 = satılmaz.</summary>
        public int Price { get; }

        /// <summary>0 = yok; 1..6 = bu yüz joker (her şeye uyan) olarak gelir.</summary>
        public int JokerFace { get; }

        /// <summary>0 = sınırsız. Deterministik zarların ekonomiyi kırmasını önler.</summary>
        public int MaxInSet { get; }

        public int TotalWeight => Weights.Sum();

        public float Chance(int face) => (float)Weights[face - 1] / TotalWeight;

        /// <summary>Zarı atar. Joker yüzü <see cref="FarkleScoring.Joker"/> (0) olarak döner.</summary>
        public int Roll(GameRandom rng)
        {
            int r = rng.Range(0, TotalWeight);
            for (int face = 1; face <= 6; face++)
            {
                r -= Weights[face - 1];
                if (r < 0) return face == JokerFace ? FarkleScoring.Joker : face;
            }
            return 6;
        }

        public override string ToString() => Name;
    }

    /// <summary>Erlik'in Masası'nın zarları (ağırlıklar Zar Hanı ile aynı, isimler yeraltına göre).</summary>
    public static class ZarKatalogu
    {
        private static DieDef D(string id, string name, string desc, int a, int b, int c, int d, int e, int f, Rarity rarity, int price, int joker = 0, int max = 0) =>
            new DieDef(id, name, desc, new[] { a, b, c, d, e, f }, rarity, price, joker, max);

        public static readonly DieDef Kemik = D("kemik", "Kemik Zar", "Hilesiz, dürüst aşık kemiği.", 1, 1, 1, 1, 1, 1, Rarity.Common, 4);

        public static readonly IReadOnlyList<DieDef> All = new[]
        {
            Kemik,
            D("fisilti", "Fısıltı Zarı", "1 ve 5'e usulca meyillidir.", 5, 3, 2, 3, 5, 3, Rarity.Common, 30),
            D("cift_ruh", "Çift Ruh Zarı", "Çift yüzleri sever.", 1, 6, 1, 6, 1, 6, Rarity.Common, 24),
            D("cukur", "Çukur Zar", "Küçük sayılara düşkündür.", 5, 5, 4, 2, 2, 1, Rarity.Common, 26),
            D("uc_goz", "Üç Göz Zarı", "3 kovalayanların dostu.", 2, 2, 7, 2, 2, 2, Rarity.Uncommon, 55),
            D("balcik", "Balçık Zarı", "1, 2 ve 5'e kayar.", 6, 6, 1, 1, 6, 3, Rarity.Uncommon, 65),
            D("tek_tamga", "Tek Tamga", "1, 3 ve 5 avcısı.", 6, 1, 6, 1, 6, 1, Rarity.Uncommon, 70),
            D("ulgen", "Ülgen Zarı", "1'e sıkça oturur.", 8, 2, 2, 2, 2, 2, Rarity.Uncommon, 95),
            D("kara", "Kara Zar", "6'ya çeker, üçlüde parlar.", 2, 2, 2, 2, 2, 8, Rarity.Rare, 110),
            D("kut", "Kut Zarı", "1 ve 5 sık gelir.", 5, 2, 2, 2, 5, 2, Rarity.Rare, 130),
            D("iye", "İye Zarı", "1 yerine joker gelir. Sette en fazla 2.", 1, 1, 1, 1, 1, 1, Rarity.Rare, 320, joker: 1, max: 2),
            D("demir", "Demir Zar", "Daima 3 gelir. Sette en fazla 2.", 0, 0, 1, 0, 0, 0, Rarity.Legendary, 420, max: 2),
            D("kormos", "Kormos Zarı", "Puan vermekten kaçar.", 1, 3, 3, 3, 1, 3, Rarity.Common, 0),
        };

        public static DieDef ById(string id) =>
            All.FirstOrDefault(d => d.Id == id) ?? throw new ArgumentException($"Bilinmeyen zar: {id}", nameof(id));

        public static DieDef[] Set(params string[] ids) => ids.Select(ById).ToArray();

        public static DieDef[] Plain() => Enumerable.Repeat(Kemik, DiceMatch.DiceCount).ToArray();

        /// <summary>Set kuralları: 6 zar, sınırlı zarlardan en fazla izin verilen kadar.</summary>
        public static bool IsValidSet(IReadOnlyList<DieDef> set) =>
            set != null && set.Count == DiceMatch.DiceCount &&
            set.GroupBy(d => d.Id).All(g => g.First().MaxInSet == 0 || g.Count() <= g.First().MaxInSet);
    }
}
