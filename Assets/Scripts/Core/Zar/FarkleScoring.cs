using System.Collections.Generic;
using System.Linq;

namespace ErlikMasasi.Zar
{
    /// <summary>
    /// Bas-kalk puanlaması (Zar Hanı kuralları). Kenara ayrılan her zar bir kombinasyona girmelidir.
    /// Tek 1 = 100, tek 5 = 50; N'li set = taban × 2^(N−3), taban yüz × 100 (1'ler 1000);
    /// kısmi kent 1-5 = 500, 2-6 = 750, tam kent 1-6 = 1500. Joker (0) her yüzün yerine geçer,
    /// tek başına puan vermez. Seçim birden çok kombinasyona bölünebilir; en yüksek bölünme sayılır.
    /// </summary>
    public static class FarkleScoring
    {
        public const int Invalid = -1;
        public const int Joker = 0;
        public const int MaxDice = 7;
        public const int LowStraightScore = 500;
        public const int HighStraightScore = 750;
        public const int StraightScore = 1500;

        /// <summary>N'li set puanı: taban × 2^(adet − 3).</summary>
        public static int SetPoints(int face, int count) => (face == 1 ? 1000 : face * 100) << (count - 3);

        /// <summary>Tek bir kombinasyon grubunun puanı; geçersizse 0.</summary>
        public static int GroupPoints(IReadOnlyList<int> group, ICollection<int> burnedFaces = null)
        {
            int k = group.Count;
            if (k == 0) return 0;

            int first = 0;
            bool same = true;
            bool distinct = true;
            int present = 0;
            foreach (int v in group)
            {
                if (v == Joker) continue;
                if (burnedFaces != null && burnedFaces.Contains(v)) return 0;
                if (first == 0) first = v;
                else if (v != first) same = false;
                int bit = 1 << v;
                if ((present & bit) != 0) distinct = false;
                present |= bit;
            }

            if (first == 0) return 0; // yalnız joker
            if (k == 1) return first == 1 ? 100 : first == 5 ? 50 : 0;

            int best = 0;
            if (k >= 3 && same) best = SetPoints(first, k);

            if (distinct)
            {
                const int low = 0b0111110, high = 0b1111100, full = 0b1111110;
                if (k == 5 && (present & ~low) == 0 && best < LowStraightScore) best = LowStraightScore;
                if (k == 5 && (present & ~high) == 0 && best < HighStraightScore) best = HighStraightScore;
                if (k == 6 && (present & ~full) == 0 && best < StraightScore) best = StraightScore;
            }
            return best;
        }

        /// <summary>Kenara ayrılacak zarların puanı. Kombinasyona girmeyen zar varsa <see cref="Invalid"/>.</summary>
        public static int Score(IReadOnlyList<int> dice, ICollection<int> burnedFaces = null)
        {
            if (dice == null || dice.Count == 0 || dice.Count > MaxDice) return Invalid;
            if (dice.Any(d => d < 0 || d > 6)) return Invalid;
            int[] best = Partition(GroupTable(dice, burnedFaces), null);
            int value = best[best.Length - 1];
            return value > 0 ? value : Invalid;
        }

        /// <summary>Atışta en az bir puanlı seçim var mı? Yoksa oyuncu batar.</summary>
        public static bool HasAnyScore(IReadOnlyList<int> roll, ICollection<int> burnedFaces = null)
        {
            if (roll == null || roll.Count == 0) return false;
            int[] table = GroupTable(roll, burnedFaces);
            for (int i = 1; i < table.Length; i++)
            {
                if (table[i] > 0) return true;
            }
            return false;
        }

        /// <summary>Atıştan kenara ayrılabilecek en yüksek puan.</summary>
        public static int BestScore(IReadOnlyList<int> roll, ICollection<int> burnedFaces = null)
        {
            if (roll == null || roll.Count == 0) return 0;
            int[] best = Partition(GroupTable(roll, burnedFaces), null);
            return best.Length > 1 ? System.Math.Max(0, best.Skip(1).Max()) : 0;
        }

        /// <summary>Atıştaki tüm geçerli seçimler (zar indeksleri). Aynı değerleri veren seçimler bir kez döner.</summary>
        public static List<int[]> ValidSelections(IReadOnlyList<int> roll, ICollection<int> burnedFaces = null)
        {
            var result = new List<int[]>();
            if (roll == null || roll.Count == 0) return result;

            int[] best = Partition(GroupTable(roll, burnedFaces), null);
            var seen = new HashSet<string>();
            for (int mask = 1; mask < best.Length; mask++)
            {
                if (best[mask] <= 0) continue;
                int[] indices = Enumerable.Range(0, roll.Count).Where(i => (mask & (1 << i)) != 0).ToArray();
                string key = string.Join(",", indices.Select(i => roll[i]).OrderBy(v => v));
                if (seen.Add(key)) result.Add(indices);
            }
            return result;
        }

        public static int[] Values(IReadOnlyList<int> roll, IEnumerable<int> indices) => indices.Select(i => roll[i]).ToArray();

        private static int[] GroupTable(IReadOnlyList<int> dice, ICollection<int> burnedFaces)
        {
            int n = dice.Count;
            int size = 1 << n;
            var table = new int[size];
            var group = new List<int>(n);
            for (int mask = 1; mask < size; mask++)
            {
                group.Clear();
                for (int i = 0; i < n; i++)
                {
                    if ((mask & (1 << i)) != 0) group.Add(dice[i]);
                }
                table[mask] = GroupPoints(group, burnedFaces);
            }
            return table;
        }

        /// <summary>best[mask]: mask'teki zarların tamamı gruplara bölünürse en yüksek puan, yoksa −1.</summary>
        private static int[] Partition(int[] table, int[] choice)
        {
            int size = table.Length;
            var best = new int[size];
            for (int mask = 1; mask < size; mask++)
            {
                best[mask] = -1;
                int low = mask & -mask;
                int rest = mask ^ low;
                for (int sub = rest; ; sub = (sub - 1) & rest)
                {
                    int group = sub | low;
                    if (table[group] > 0 && best[mask ^ group] >= 0)
                    {
                        int value = table[group] + best[mask ^ group];
                        if (value > best[mask])
                        {
                            best[mask] = value;
                            if (choice != null) choice[mask] = group;
                        }
                    }
                    if (sub == 0) break;
                }
            }
            return best;
        }
    }
}
