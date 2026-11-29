using System;
using System.Text;

namespace ErlikMasasi.Tavla
{
    public enum Side
    {
        Kam = 0,
        Rakip = 1,
    }

    public static class SideExtensions
    {
        public static Side Opponent(this Side side) => side == Side.Kam ? Side.Rakip : Side.Kam;
    }

    /// <summary>
    /// Tavla tahtası. Her taraf tahtayı kendi bakış açısından görür:
    /// 1..24 haneler (1-6 ev), 25 = bar (kırık pul), 0 = toplanmış pul.
    /// Bir tarafın p hanesi, rakibin (25 - p) hanesidir.
    ///
    /// Kat beylerinin hileleri için tahtada birkaç tehlike alanı tutulur (hepsi KAM'ın bakış açısında):
    /// yanan haneler (Kömür), bataklık haneleri (Badış), karanlık haneler (Karaş),
    /// rakibin demir zırhı (Temir) ve rakibin kapı üstünden atlaması (Uçar).
    /// </summary>
    public sealed class BoardState
    {
        public const int Off = 0;
        public const int Bar = 25;
        public const int PointCount = 24;
        public const int HomeSize = 6;

        private readonly int[][] counts = { new int[26], new int[26] };
        private readonly int[] totals = new int[2];

        /// <summary>Kam için kapalı (yanan) haneler: kalan tur sayısı.</summary>
        public readonly int[] BurnTurns = new int[26];

        /// <summary>Kam'ın bu hanelerden çıkan pulları 1 eksik hareket eder.</summary>
        public readonly bool[] Swamp = new bool[26];

        /// <summary>Kam'ın bu hanelerdeki kendi pullarını göremediği haneler (sadece arayüz).</summary>
        public readonly bool[] Dark = new bool[26];

        /// <summary>Rakibin açık pulu bu kadar kez vurulmaktan kurtulur (Temir Han).</summary>
        public int RakipShield;

        /// <summary>Rakip, kapalı haneye denk gelirse ötesindeki ilk açık haneye atlar (Uçar Han).</summary>
        public bool RakipLeapsGates;

        public int Count(Side side, int point) => counts[(int)side][point];

        public int TotalCheckers(Side side) => totals[(int)side];

        public int BorneOff(Side side) => counts[(int)side][Off];

        public int OnBar(Side side) => counts[(int)side][Bar];

        /// <summary>Rakip pullarının, <paramref name="side"/> tarafının p hanesindeki sayısı.</summary>
        public int OpponentCountAt(Side side, int point)
        {
            if (point < 1 || point > PointCount) return 0;
            return counts[(int)side.Opponent()][Bar - point];
        }

        public bool HasWon(Side side) => BorneOff(side) == TotalCheckers(side) && TotalCheckers(side) > 0;

        public void Place(Side side, int point, int amount)
        {
            counts[(int)side][point] += amount;
            totals[(int)side] += amount;
            if (counts[(int)side][point] < 0) throw new InvalidOperationException($"{side} {point}. hanede negatif pul");
        }

        internal void Shift(Side side, int from, int to)
        {
            if (counts[(int)side][from] <= 0) throw new InvalidOperationException($"{side} {from}. hanede pul yok");
            counts[(int)side][from]--;
            counts[(int)side][to]++;
        }

        internal void SendToBar(Side side, int point)
        {
            Shift(side, point, Bar);
        }

        /// <summary>Tüm pullar evde mi (bar boş, 7..24 boş)?</summary>
        public bool AllHome(Side side)
        {
            int[] c = counts[(int)side];
            if (c[Bar] > 0) return false;
            for (int p = HomeSize + 1; p <= PointCount; p++)
            {
                if (c[p] > 0) return false;
            }
            return true;
        }

        public int HighestOccupied(Side side)
        {
            int[] c = counts[(int)side];
            if (c[Bar] > 0) return Bar;
            for (int p = PointCount; p >= 1; p--)
            {
                if (c[p] > 0) return p;
            }
            return Off;
        }

        /// <summary>Pip sayısı: tüm pulları toplamak için gereken toplam adım.</summary>
        public int PipCount(Side side)
        {
            int[] c = counts[(int)side];
            int pips = 0;
            for (int p = 1; p <= Bar; p++) pips += c[p] * p;
            return pips;
        }

        public static BoardState CreateStandard()
        {
            var board = new BoardState();
            foreach (Side side in new[] { Side.Kam, Side.Rakip })
            {
                board.Place(side, 24, 2);
                board.Place(side, 13, 5);
                board.Place(side, 8, 3);
                board.Place(side, 6, 5);
            }
            return board;
        }

        public static BoardState CreateEmpty() => new BoardState();

        public BoardState Clone()
        {
            var copy = new BoardState();
            for (int s = 0; s < 2; s++)
            {
                Array.Copy(counts[s], copy.counts[s], counts[s].Length);
                copy.totals[s] = totals[s];
            }
            Array.Copy(BurnTurns, copy.BurnTurns, BurnTurns.Length);
            Array.Copy(Swamp, copy.Swamp, Swamp.Length);
            Array.Copy(Dark, copy.Dark, Dark.Length);
            copy.RakipShield = RakipShield;
            copy.RakipLeapsGates = RakipLeapsGates;
            return copy;
        }

        /// <summary>Pul dizilişini ve tehlike alanlarını kapsayan kararlı anahtar (aynı sonucu veren hamleleri ayıklamak için).</summary>
        public string Key()
        {
            var sb = new StringBuilder(128);
            for (int s = 0; s < 2; s++)
            {
                for (int p = 0; p <= Bar; p++)
                {
                    sb.Append(counts[s][p]).Append(',');
                }
                sb.Append('|');
            }
            sb.Append(RakipShield);
            return sb.ToString();
        }

        public bool SameCheckers(BoardState other) => Key() == other.Key();
    }
}
