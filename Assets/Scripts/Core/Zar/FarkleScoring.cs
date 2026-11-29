using System.Collections.Generic;
using System.Linq;

namespace ErlikMasasi.Zar
{
    /// <summary>
    /// Bas-kalk puanlaması. Kenara ayrılan her zar puana katkı yapmalıdır.
    /// Tek 1 = 100, tek 5 = 50; üçlü = yüz × 100 (1'ler 1000); dörtlü ×2, beşli ×4, altılı ×8;
    /// 6 zarla: kent (1-6) 1500, üç çift 1500, iki üçlü 2500.
    /// </summary>
    public static class FarkleScoring
    {
        public const int Invalid = -1;
        public const int StraightScore = 1500;
        public const int ThreePairsScore = 1500;
        public const int TwoTripletsScore = 2500;

        /// <summary>Kenara ayrılacak zarların puanı. Puan yapmayan zar varsa <see cref="Invalid"/>.</summary>
        public static int Score(IReadOnlyList<int> dice, ICollection<int> burnedFaces = null)
        {
            if (dice == null || dice.Count == 0) return Invalid;

            int[] counts = new int[7];
            foreach (int die in dice)
            {
                if (die < 1 || die > 6) return Invalid;
                counts[die]++;
            }

            if (burnedFaces != null)
            {
                foreach (int face in burnedFaces)
                {
                    if (face >= 1 && face <= 6 && counts[face] > 0) return Invalid;
                }
            }

            if (dice.Count == 6)
            {
                if (Enumerable.Range(1, 6).All(f => counts[f] == 1)) return StraightScore;
                if (Enumerable.Range(1, 6).Count(f => counts[f] == 3) == 2) return TwoTripletsScore;
                if (Enumerable.Range(1, 6).Count(f => counts[f] == 2) == 3) return ThreePairsScore;
            }

            int total = 0;
            for (int face = 1; face <= 6; face++)
            {
                int n = counts[face];
                if (n == 0) continue;
                if (n >= 3)
                {
                    int baseScore = face == 1 ? 1000 : face * 100;
                    total += baseScore << (n - 3);
                }
                else if (face == 1) total += 100 * n;
                else if (face == 5) total += 50 * n;
                else return Invalid;
            }
            return total;
        }

        /// <summary>Atışta en az bir puanlı seçim var mı? Yoksa oyuncu batar.</summary>
        public static bool HasAnyScore(IReadOnlyList<int> roll, ICollection<int> burnedFaces = null) => BestScore(roll, burnedFaces) > 0;

        /// <summary>Atıştan kenara ayrılabilecek en yüksek puan.</summary>
        public static int BestScore(IReadOnlyList<int> roll, ICollection<int> burnedFaces = null)
        {
            int best = 0;
            foreach (int[] selection in ValidSelections(roll, burnedFaces)) best = System.Math.Max(best, Score(Values(roll, selection), burnedFaces));
            return best;
        }

        /// <summary>Atıştaki tüm geçerli seçimler (zar indeksleri). Aynı değerleri veren seçimler bir kez döner.</summary>
        public static List<int[]> ValidSelections(IReadOnlyList<int> roll, ICollection<int> burnedFaces = null)
        {
            var result = new List<int[]>();
            var seen = new HashSet<string>();
            int n = roll.Count;
            for (int mask = 1; mask < (1 << n); mask++)
            {
                var indices = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    if ((mask & (1 << i)) != 0) indices.Add(i);
                }

                int[] values = Values(roll, indices);
                if (Score(values, burnedFaces) <= 0) continue;

                string key = string.Join(",", values.OrderBy(v => v));
                if (seen.Add(key)) result.Add(indices.ToArray());
            }
            return result;
        }

        public static int[] Values(IReadOnlyList<int> roll, IEnumerable<int> indices) => indices.Select(i => roll[i]).ToArray();
    }
}
