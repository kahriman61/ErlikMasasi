using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Common;

namespace ErlikMasasi.Zar
{
    public enum MatchPhase
    {
        /// <summary>Tur başı ya da kenara ayırma sonrası: zar atılmalı.</summary>
        NeedRoll,

        /// <summary>Zar atıldı: puanlı zarlardan en az biri kenara ayrılmalı.</summary>
        NeedKeep,

        /// <summary>Kenara ayrıldı: kalanları at ya da puanı bas.</summary>
        RollOrBank,

        Over,
    }

    public enum TurnOutcome
    {
        Banked,
        Busted,
        BustSaved,
    }

    public sealed class TurnRecord
    {
        public TurnRecord(Side side, TurnOutcome outcome, int points, IReadOnlyList<int> kept)
        {
            Side = side;
            Outcome = outcome;
            Points = points;
            Kept = kept;
        }

        public Side Side { get; }
        public TurnOutcome Outcome { get; }
        public int Points { get; }
        public IReadOnlyList<int> Kept { get; }
    }

    /// <summary>
    /// Bas-kalk masası: Kam ile rakip sırayla oynar, hedef puana önce ulaşan kazanır.
    /// Her tarafın 6 zarlık kendi seti vardır; her zar kendi ağırlıklarıyla atılır.
    /// Akış: <see cref="Roll()"/> → <see cref="Keep"/> → (<see cref="Roll()"/> ya da <see cref="Bank"/>).
    /// Görselden bağımsızdır; arayüz ve bot aynı API'yi kullanır.
    /// </summary>
    public sealed class DiceMatch
    {
        public const int DiceCount = 6;

        private readonly GameRandom rng;
        private readonly List<MatchModifier> modifiers;
        private readonly DieDef[][] sets;
        private readonly int[] scores = new int[2];
        private readonly List<int> keptThisTurn = new List<int>();
        private readonly List<int>[] lastKept = { new List<int>(), new List<int>() };
        private readonly List<TurnRecord> history = new List<TurnRecord>();

        // Eldeki zarlar (setteki indeksler) ve balçığa saplanıp bekleyenler.
        private readonly List<int> hand = new List<int>();
        private readonly List<int> bogged = new List<int>();
        private bool firstRollOfTurn;

        private DiceMatch(int target, GameRandom rng, List<MatchModifier> modifiers, Side first, DieDef[] kamSet, DieDef[] rakipSet)
        {
            Target = target;
            this.rng = rng;
            this.modifiers = modifiers;
            sets = new[] { kamSet, rakipSet };
            Current = first;
        }

        public int Target { get; }
        public Side Current { get; private set; }
        public MatchPhase Phase { get; private set; }
        public int TurnPoints { get; private set; }

        /// <summary>Elde kalan (atılacak) zar sayısı.</summary>
        public int DiceLeft => hand.Count;

        public int[] CurrentRoll { get; private set; } = Array.Empty<int>();

        /// <summary>Atıştaki her zarın tanımı (<see cref="CurrentRoll"/> ile aynı sırada).</summary>
        public DieDef[] CurrentDice { get; private set; } = Array.Empty<DieDef>();

        /// <summary>En son atılan zarlar; batınca tur bitse de okunabilir (arayüzde batan atışı göstermek için).</summary>
        public int[] LastRollValues { get; private set; } = Array.Empty<int>();

        public DieDef[] LastRollDice { get; private set; } = Array.Empty<DieDef>();

        /// <summary>Kam'ın göremediği zarın indeksi (Karaş Han), yoksa −1. Sadece arayüz için.</summary>
        public int DarkDieIndex { get; private set; } = -1;

        public Side? Winner { get; private set; }
        public IReadOnlyList<MatchModifier> Modifiers => modifiers;
        public IReadOnlyList<TurnRecord> History => history;
        public IReadOnlyList<int> KeptThisTurn => keptThisTurn;
        public int SealedJokerSlots => modifiers.Sum(m => m.SealedJokerSlots);

        public int Score(Side side) => scores[(int)side];

        public IReadOnlyList<DieDef> Set(Side side) => sets[(int)side];

        /// <summary>Tarafın son kasaya yazdığı turda kenara ayırdığı zarlar.</summary>
        public IReadOnlyList<int> LastKept(Side side) => lastKept[(int)side];

        public static DiceMatch Create(int seed, int target, IEnumerable<MatchModifier> modifiers = null, Side first = Side.Kam,
            IReadOnlyList<DieDef> kamSet = null, IReadOnlyList<DieDef> rakipSet = null)
        {
            if (target <= 0) throw new ArgumentOutOfRangeException(nameof(target));
            DieDef[] kam = (kamSet ?? ZarKatalogu.Plain()).ToArray();
            DieDef[] rakip = (rakipSet ?? ZarKatalogu.Plain()).ToArray();
            if (kam.Length != DiceCount || rakip.Length != DiceCount) throw new ArgumentException($"Zar seti {DiceCount} zar olmalı");

            var match = new DiceMatch(target, new GameRandom(seed), modifiers?.ToList() ?? new List<MatchModifier>(), first, kam, rakip);
            foreach (MatchModifier modifier in match.modifiers) modifier.OnMatchStart(match);
            match.BeginTurn();
            return match;
        }

        public void AddScore(Side side, int points) => scores[(int)side] += points;

        public void SetDarkDie(int index) => DarkDieIndex = index;

        /// <summary>Şu an sıradaki taraf için puan yazmayan yüzler.</summary>
        public HashSet<int> BurnedFaces()
        {
            var burned = new HashSet<int>();
            foreach (MatchModifier modifier in modifiers) modifier.AddBurnedFaces(Current, burned);
            return burned;
        }

        /// <summary>Eldeki zarları atar. Puanlı zar yoksa tur biter (batma) ve true döner.</summary>
        public bool Roll() => RollWith(null);

        /// <summary>Belirli değerlerle atış (testler ve tekrar oynatma için). 0 = joker.</summary>
        public bool Roll(params int[] forced) => RollWith(forced);

        private bool RollWith(int[] forced)
        {
            if (Phase != MatchPhase.NeedRoll && Phase != MatchPhase.RollOrBank)
                throw new InvalidOperationException($"Şu an zar atılamaz ({Phase})");

            DieDef[] set = sets[(int)Current];
            int expected = hand.Count;
            int extra = modifiers.Sum(m => m.ExtraDice(Current));
            int toRoll = expected + extra;

            int[] roll;
            if (forced != null)
            {
                if (forced.Length != toRoll) throw new ArgumentException($"{toRoll} zar bekleniyordu", nameof(forced));
                roll = (int[])forced.Clone();
            }
            else
            {
                roll = hand.Select(i => set[i].Roll(rng)).Concat(Enumerable.Range(0, extra).Select(_ => ZarKatalogu.Kemik.Roll(rng))).ToArray();
            }

            DarkDieIndex = -1;
            foreach (MatchModifier modifier in modifiers) roll = modifier.AfterRoll(Current, roll, expected, firstRollOfTurn, this, rng);
            if (roll.Length != expected) throw new InvalidOperationException("Hile zar sayısını bozdu");

            CurrentRoll = roll;
            CurrentDice = hand.Select(i => set[i]).ToArray();
            LastRollValues = (int[])roll.Clone();
            LastRollDice = (DieDef[])CurrentDice.Clone();
            firstRollOfTurn = false;

            if (!FarkleScoring.HasAnyScore(CurrentRoll, BurnedFaces()))
            {
                Bust();
                return true;
            }

            Phase = MatchPhase.NeedKeep;
            return false;
        }

        /// <summary>Bu seçim ayrılırsa kaç puan yazar (Joker bonusları dahil, sıcak zar bonusu hariç). Geçersizse <see cref="FarkleScoring.Invalid"/>.</summary>
        public int PreviewKeep(IReadOnlyCollection<int> indices)
        {
            if (Phase != MatchPhase.NeedKeep || indices == null || indices.Count == 0) return FarkleScoring.Invalid;
            int[] values = FarkleScoring.Values(CurrentRoll, indices.ToList());
            int points = FarkleScoring.Score(values, BurnedFaces());
            return points <= 0 ? FarkleScoring.Invalid : modifiers.Aggregate(points, (p, m) => m.KeepPoints(Current, values, p));
        }

        /// <summary>Atıştaki zarlardan puanlı olanları kenara ayırır (indeksler).</summary>
        public int Keep(params int[] indices)
        {
            if (Phase == MatchPhase.RollOrBank)
                throw new InvalidOperationException("Bu atıştan zaten zar ayrıldı; yeniden at ya da bas");
            if (Phase != MatchPhase.NeedKeep)
                throw new InvalidOperationException($"Şu an zar ayrılamaz ({Phase})");
            if (indices == null || indices.Length == 0 || indices.Distinct().Count() != indices.Length || indices.Any(i => i < 0 || i >= CurrentRoll.Length))
                throw new ArgumentException("Geçersiz zar seçimi", nameof(indices));

            int[] values = FarkleScoring.Values(CurrentRoll, indices);
            int points = FarkleScoring.Score(values, BurnedFaces());
            if (points <= 0) throw new InvalidOperationException($"Bu zarlar puan yapmaz: {string.Join(",", values)}");
            points = modifiers.Aggregate(points, (p, m) => m.KeepPoints(Current, values, p));

            bool firstKeep = keptThisTurn.Count == 0;
            TurnPoints += points;
            keptThisTurn.AddRange(values);

            foreach (int position in indices.OrderByDescending(i => i)) hand.RemoveAt(position);

            int wanted = modifiers.Aggregate(hand.Count, (count, m) => m.DiceAfterKeep(Current, count, firstKeep));
            while (hand.Count < wanted && bogged.Count > 0)
            {
                hand.Add(bogged[0]);
                bogged.RemoveAt(0);
            }

            int hotAt = modifiers.Aggregate(0, (current, m) => m.HotDiceAtRemaining(Current, current));
            if (hand.Count <= hotAt)
            {
                RefillHand();
                int bonus = modifiers.Sum(m => m.HotDiceBonus(Current));
                TurnPoints += bonus;
                points += bonus;
            }

            CurrentRoll = CurrentRoll.Where((_, i) => !indices.Contains(i)).ToArray();
            CurrentDice = CurrentDice.Where((_, i) => !indices.Contains(i)).ToArray();
            DarkDieIndex = -1;
            Phase = MatchPhase.RollOrBank;
            return points;
        }

        /// <summary>Tur puanını kasaya yazar ve sırayı devreder.</summary>
        public void Bank()
        {
            if (Phase != MatchPhase.RollOrBank) throw new InvalidOperationException("Puan basmak için önce zar ayrılmalı");

            TurnPoints = modifiers.Aggregate(TurnPoints, (p, m) => m.BankPoints(Current, p));
            AddScore(Current, TurnPoints);
            lastKept[(int)Current] = new List<int>(keptThisTurn);
            EndTurn(TurnOutcome.Banked, TurnPoints);
        }

        private void RefillHand()
        {
            hand.Clear();
            bogged.Clear();
            hand.AddRange(Enumerable.Range(0, DiceCount));
        }

        private void Bust()
        {
            bool saved = modifiers.Any(m => m.SavesFromBust(Current, TurnPoints)) && TurnPoints > 0;
            if (saved)
            {
                AddScore(Current, TurnPoints);
                EndTurn(TurnOutcome.BustSaved, TurnPoints);
                return;
            }

            int salvage = Math.Min(TurnPoints, modifiers.Sum(m => m.BustSalvage(Current, TurnPoints)));
            if (salvage > 0) AddScore(Current, salvage);
            EndTurn(TurnOutcome.Busted, salvage);
        }

        private void EndTurn(TurnOutcome outcome, int points)
        {
            history.Add(new TurnRecord(Current, outcome, points, keptThisTurn.ToArray()));
            foreach (MatchModifier modifier in modifiers) modifier.OnTurnEnd(Current, outcome != TurnOutcome.Busted, keptThisTurn);

            if (Score(Current) >= Target)
            {
                Winner = Current;
                Phase = MatchPhase.Over;
                return;
            }

            Current = Current.Opponent();
            BeginTurn();
        }

        private void BeginTurn()
        {
            TurnPoints = 0;
            keptThisTurn.Clear();
            CurrentRoll = Array.Empty<int>();
            CurrentDice = Array.Empty<DieDef>();
            DarkDieIndex = -1;
            firstRollOfTurn = true;

            RefillHand();
            int start = modifiers.Aggregate(DiceCount, (dice, m) => m.StartingDice(Current, dice));
            while (hand.Count > Math.Max(1, start))
            {
                bogged.Add(hand[hand.Count - 1]);
                hand.RemoveAt(hand.Count - 1);
            }
            Phase = MatchPhase.NeedRoll;
        }
    }
}
