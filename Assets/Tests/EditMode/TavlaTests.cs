using System.Linq;
using ErlikMasasi.Tavla;
using NUnit.Framework;

namespace ErlikMasasi.Tests
{
    public class TavlaTests
    {
        [Test]
        public void StandardBoard_Has15CheckersEach_And167Pips()
        {
            BoardState board = BoardState.CreateStandard();
            Assert.AreEqual(15, board.TotalCheckers(Side.Kam));
            Assert.AreEqual(15, board.TotalCheckers(Side.Rakip));
            Assert.AreEqual(167, board.PipCount(Side.Kam));
            Assert.AreEqual(167, board.PipCount(Side.Rakip));
        }

        [Test]
        public void OpeningRoll31_CanMakeThe5Point()
        {
            BoardState board = BoardState.CreateStandard();
            var sequences = MoveGenerator.Generate(board, Side.Kam, new DiceRoll(3, 1));
            Assert.IsTrue(sequences.All(s => s.Moves.Count == 2));
            Assert.IsTrue(sequences.Any(s => s.Result.Count(Side.Kam, 5) == 2 && s.Result.Count(Side.Kam, 8) == 2 && s.Result.Count(Side.Kam, 6) == 4));
        }

        [Test]
        public void Doubles_UseFourDice()
        {
            BoardState board = BoardState.CreateStandard();
            var sequences = MoveGenerator.Generate(board, Side.Kam, new DiceRoll(4, 4));
            Assert.IsTrue(sequences.All(s => s.Moves.Count == 4));
        }

        [Test]
        public void CheckerOnBar_MustEnterFirst()
        {
            BoardState board = BoardState.CreateStandard();
            board.Place(Side.Kam, 6, -1);
            board.Place(Side.Kam, BoardState.Bar, 1);
            var sequences = MoveGenerator.Generate(board, Side.Kam, new DiceRoll(6, 2));
            Assert.IsTrue(sequences.All(s => s.Moves[0].IsEntry));
        }

        [Test]
        public void ClosedHomeBoard_BlocksEntry_NoMoves()
        {
            BoardState board = BoardState.CreateEmpty();
            board.Place(Side.Kam, BoardState.Bar, 1);
            board.Place(Side.Kam, 6, 14);
            for (int p = 1; p <= 6; p++) board.Place(Side.Rakip, p, 2);
            board.Place(Side.Rakip, 24, 3);

            var sequences = MoveGenerator.Generate(board, Side.Kam, new DiceRoll(5, 3));
            Assert.AreEqual(1, sequences.Count);
            Assert.AreEqual(0, sequences[0].Moves.Count);
        }

        [Test]
        public void OnlyOneDiePlayable_MustPlayHigherDie()
        {
            BoardState board = BoardState.CreateEmpty();
            board.Place(Side.Kam, 13, 1);
            board.Place(Side.Kam, BoardState.Off, 14);
            board.Place(Side.Rakip, 23, 2); // Kam'ın 2. hanesi kapalı: 13→7→2 ve 13→8→2 yok
            board.Place(Side.Rakip, 24, 13);

            var sequences = MoveGenerator.Generate(board, Side.Kam, new DiceRoll(6, 5));
            Assert.AreEqual(1, sequences.Count);
            Assert.AreEqual(6, sequences[0].Moves[0].Die);
            Assert.AreEqual(1, sequences[0].Result.Count(Side.Kam, 7));
        }

        [Test]
        public void Hit_SendsBlotToBar()
        {
            BoardState board = BoardState.CreateEmpty();
            board.Place(Side.Kam, 8, 1);
            board.Place(Side.Kam, 1, 14);
            board.Place(Side.Rakip, 20, 1); // Kam'ın 5. hanesi
            board.Place(Side.Rakip, 24, 14);

            Assert.IsTrue(MoveRules.TryCreate(board, Side.Kam, 8, 3, out Move move));
            Assert.IsTrue(move.Hit);
            MoveRules.Apply(board, Side.Kam, move);
            Assert.AreEqual(1, board.OnBar(Side.Rakip));
            Assert.AreEqual(1, board.Count(Side.Kam, 5));
        }

        [Test]
        public void BearOff_HigherDieFromHighestPoint()
        {
            BoardState board = BoardState.CreateEmpty();
            board.Place(Side.Kam, 3, 1);
            board.Place(Side.Kam, 2, 1);
            board.Place(Side.Kam, BoardState.Off, 13);
            board.Place(Side.Rakip, 24, 15);

            var sequences = MoveGenerator.Generate(board, Side.Kam, new DiceRoll(6, 5));
            Assert.IsTrue(sequences.Any(s => s.Result.HasWon(Side.Kam)));
        }

        [Test]
        public void Matir_StartsWithExtraChecker()
        {
            MatchState match = MatchState.Create(1, new[] { new MatirHile() });
            Assert.AreEqual(16, match.Board.TotalCheckers(Side.Rakip));
        }

        [Test]
        public void Temir_FirstHitBouncesOffArmor()
        {
            BoardState board = BoardState.CreateEmpty();
            board.Place(Side.Kam, 8, 1);
            board.Place(Side.Kam, 1, 14);
            board.Place(Side.Rakip, 20, 1);
            board.Place(Side.Rakip, 24, 14);
            board.RakipShield = 1;

            Assert.IsTrue(MoveRules.TryCreate(board, Side.Kam, 8, 3, out Move first));
            Assert.IsTrue(first.Bounced);
            MoveRules.Apply(board, Side.Kam, first);
            Assert.AreEqual(0, board.OnBar(Side.Rakip));
            Assert.AreEqual(1, board.Count(Side.Kam, 8));
            Assert.AreEqual(0, board.RakipShield);

            Assert.IsTrue(MoveRules.TryCreate(board, Side.Kam, 8, 3, out Move second));
            Assert.IsFalse(second.Bounced);
            MoveRules.Apply(board, Side.Kam, second);
            Assert.AreEqual(1, board.OnBar(Side.Rakip));
        }

        [Test]
        public void Komur_VacatedPointBurnsForTwoKamTurns()
        {
            var komur = new KomurHile();
            BoardState before = BoardState.CreateStandard();
            BoardState after = before.Clone();
            after.Place(Side.Kam, 8, -3);
            after.Place(Side.Kam, 5, 3);

            komur.OnTurnEnd(Side.Kam, before, after, null);
            Assert.AreEqual(KomurHile.BurnDuration, after.BurnTurns[8]);
            Assert.IsTrue(MoveRules.IsClosedFor(after, Side.Kam, 8));
            Assert.IsFalse(MoveRules.IsClosedFor(after, Side.Rakip, BoardState.Bar - 8));

            komur.OnTurnEnd(Side.Kam, after.Clone(), after, null);
            Assert.AreEqual(1, after.BurnTurns[8]);
            komur.OnTurnEnd(Side.Kam, after.Clone(), after, null);
            Assert.AreEqual(0, after.BurnTurns[8]);
        }

        [Test]
        public void Badis_SwampShortensKamMoveByOne()
        {
            BoardState board = BoardState.CreateStandard();
            board.Swamp[13] = true;
            Assert.IsTrue(MoveRules.TryCreate(board, Side.Kam, 13, 5, out Move move));
            Assert.AreEqual(9, move.To);
        }

        [Test]
        public void Ucar_LeapsOverClosedPoint()
        {
            BoardState board = BoardState.CreateEmpty();
            board.Place(Side.Rakip, 10, 1);
            board.Place(Side.Rakip, 1, 14);
            board.Place(Side.Kam, 19, 2); // Rakip'in 6. hanesi kapalı
            board.Place(Side.Kam, 1, 13);

            Assert.IsFalse(MoveRules.TryCreate(board, Side.Rakip, 10, 4, out _));
            board.RakipLeapsGates = true;
            Assert.IsTrue(MoveRules.TryCreate(board, Side.Rakip, 10, 4, out Move leap));
            Assert.AreEqual(5, leap.To);
        }

        [Test]
        public void Erlik_OffersBestTwoOfThree_AndCarriesHeldDie()
        {
            var erlik = new ErlikHile();
            MatchState match = MatchState.Create(7, new[] { erlik }, first: Side.Rakip);
            var options = match.RollDice(new DiceRoll(6, 1));
            Assert.Greater(options.Count, 1);
            Assert.IsTrue(options.All(o => o.HeldDie > 0));

            var bot = new TavlaBot();
            var (option, sequence) = bot.Choose(match, options);
            match.Commit(option, sequence);
            Assert.AreEqual(option.HeldDie, erlik.HeldDie);
        }

        [Test]
        public void Erlik_WeakenedBySaci_CannotHoldDice()
        {
            var erlik = new ErlikHile(weakenedBySaci: true);
            MatchState match = MatchState.Create(7, new[] { erlik }, first: Side.Rakip);
            var options = match.RollDice(new DiceRoll(6, 1));
            Assert.IsTrue(options.All(o => o.HeldDie == 0));
        }

        [Test]
        public void Commit_RejectsIllegalSequence()
        {
            MatchState match = MatchState.Create(3);
            var options = match.RollDice(new DiceRoll(3, 1));
            var fake = new MoveSequence(new Move[0], match.Board.Clone());
            Assert.Throws<System.InvalidOperationException>(() => match.Commit(options[0], fake));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        [TestCase(10)]
        public void BotVsBot_FullMatchFinishes(int floor)
        {
            var modifiers = floor == 0 ? new RuleModifier[0] : new[] { KatBeyiHileleri.ForFloor(floor) };
            MatchState match = MatchState.Create(1000 + floor, modifiers);
            var kamBot = new TavlaBot();
            var rakipBot = new TavlaBot(BotProfile.Aggressive);

            int guard = 0;
            while (match.Winner == null && guard++ < 3000)
            {
                var options = match.RollDice();
                var (option, sequence) = (match.Current == Side.Kam ? kamBot : rakipBot).Choose(match, options);
                match.Commit(option, sequence);
            }

            Assert.IsNotNull(match.Winner, $"Kat {floor} maçı bitmedi");
        }
    }
}
