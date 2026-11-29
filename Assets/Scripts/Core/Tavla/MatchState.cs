using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Common;

namespace ErlikMasasi.Tavla
{
    /// <summary>
    /// Bir masa (maç). Akış: <see cref="RollDice"/> → seçenekler → <see cref="LegalSequences"/> → <see cref="Commit"/>.
    /// Görselden bağımsızdır; arayüz ve bot aynı API'yi kullanır.
    /// </summary>
    public sealed class MatchState
    {
        private readonly GameRandom rng;
        private readonly List<RuleModifier> modifiers;
        private readonly DiceRoll?[] lastRolls = new DiceRoll?[2];
        private List<RollOption> pendingOptions;

        private MatchState(BoardState board, GameRandom rng, List<RuleModifier> modifiers, Side first)
        {
            Board = board;
            this.rng = rng;
            this.modifiers = modifiers;
            Current = first;
        }

        public BoardState Board { get; private set; }
        public Side Current { get; private set; }
        public int TurnNumber { get; private set; }
        public IReadOnlyList<RuleModifier> Modifiers => modifiers;
        public IReadOnlyList<RollOption> PendingOptions => pendingOptions;

        public Side? Winner
        {
            get
            {
                if (Board.HasWon(Side.Kam)) return Side.Kam;
                if (Board.HasWon(Side.Rakip)) return Side.Rakip;
                return null;
            }
        }

        public int SealedJokerSlots => modifiers.Sum(m => m.SealedJokerSlots);

        public static MatchState Create(int seed, IEnumerable<RuleModifier> modifiers = null, Side first = Side.Kam, BoardState board = null)
        {
            var rng = new GameRandom(seed);
            var mods = modifiers?.ToList() ?? new List<RuleModifier>();
            board ??= BoardState.CreateStandard();
            foreach (RuleModifier modifier in mods) modifier.OnSetup(board, rng);
            return new MatchState(board, rng, mods, first);
        }

        public DiceRoll? LastRoll(Side side) => lastRolls[(int)side];

        /// <summary>Sıradaki taraf için zar atar ve hilelerle genişletilmiş seçenekleri döndürür.</summary>
        public IReadOnlyList<RollOption> RollDice()
        {
            return RollDice(new DiceRoll(rng.RollDie(), rng.RollDie()));
        }

        /// <summary>Belirli bir atışla devam et (testler ve tekrar oynatma için).</summary>
        public IReadOnlyList<RollOption> RollDice(DiceRoll roll)
        {
            if (Winner != null) throw new InvalidOperationException("Maç bitti");
            foreach (RuleModifier modifier in modifiers) roll = modifier.ModifyRoll(Current, roll, rng, this);

            var options = new List<RollOption> { new RollOption(roll) };
            foreach (RuleModifier modifier in modifiers) options = modifier.ExpandOptions(Current, options, rng, this);

            pendingOptions = options;
            return pendingOptions;
        }

        public List<MoveSequence> LegalSequences(DiceRoll roll) => MoveGenerator.Generate(Board, Current, roll);

        /// <summary>Seçilen atış ve hamle dizisini uygular, sırayı karşıya geçirir.</summary>
        public void Commit(RollOption option, MoveSequence sequence)
        {
            if (pendingOptions == null || !pendingOptions.Contains(option))
                throw new InvalidOperationException("Önce zar atılmalı ve atılan seçeneklerden biri seçilmeli");

            string resultKey = sequence.Result.Key();
            if (!LegalSequences(option.Roll).Any(s => s.Result.Key() == resultKey))
                throw new InvalidOperationException($"Yasal olmayan hamle: {sequence}");

            BoardState before = Board;
            BoardState after = sequence.Result.Clone();
            foreach (RuleModifier modifier in modifiers)
            {
                modifier.OnRollChosen(Current, option);
                modifier.OnTurnEnd(Current, before, after, rng);
            }

            Board = after;
            lastRolls[(int)Current] = option.Roll;
            pendingOptions = null;
            TurnNumber++;
            if (Winner == null) Current = Current.Opponent();
        }
    }
}
