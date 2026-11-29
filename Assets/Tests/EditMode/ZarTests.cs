using System.Linq;
using ErlikMasasi.Zar;
using NUnit.Framework;

namespace ErlikMasasi.Tests
{
    public class ZarTests
    {
        [TestCase(new[] { 1 }, 100)]
        [TestCase(new[] { 5 }, 50)]
        [TestCase(new[] { 1, 5, 5 }, 200)]
        [TestCase(new[] { 2, 2, 2 }, 200)]
        [TestCase(new[] { 1, 1, 1 }, 1000)]
        [TestCase(new[] { 4, 4, 4, 4 }, 800)]
        [TestCase(new[] { 6, 6, 6, 6, 6 }, 2400)]
        [TestCase(new[] { 3, 3, 3, 3, 3, 3 }, 2400)]
        [TestCase(new[] { 1, 2, 3, 4, 5, 6 }, 1500)]
        [TestCase(new[] { 1, 2, 3, 4, 5 }, 500)]
        [TestCase(new[] { 2, 3, 4, 5, 6 }, 750)]
        [TestCase(new[] { 1, 2, 3, 4, 5, 5 }, 550)]
        [TestCase(new[] { 2, 2, 2, 6, 6, 6 }, 800)]
        [TestCase(new[] { 3, 3, 3, 1, 5 }, 450)]
        [TestCase(new[] { 0, 1, 1 }, 1000)]
        [TestCase(new[] { 0, 0, 4 }, 400)]
        [TestCase(new[] { 0, 2, 3, 4, 5 }, 750)]
        [TestCase(new[] { 0, 1 }, FarkleScoring.Invalid)]
        public void Score_MatchesRules(int[] dice, int expected)
        {
            Assert.AreEqual(expected, FarkleScoring.Score(dice));
        }

        [TestCase(new[] { 2 })]
        [TestCase(new[] { 1, 3 })]
        [TestCase(new[] { 4, 4 })]
        [TestCase(new[] { 2, 2, 4, 4, 6, 6 })]
        [TestCase(new[] { 0 })]
        [TestCase(new[] { 1, 2, 3, 4 })]
        public void Score_RejectsNonScoringDice(int[] dice)
        {
            Assert.AreEqual(FarkleScoring.Invalid, FarkleScoring.Score(dice));
        }

        [Test]
        public void BurnedFace_DoesNotScore()
        {
            Assert.AreEqual(FarkleScoring.Invalid, FarkleScoring.Score(new[] { 1 }, new[] { 1 }));
            Assert.IsFalse(FarkleScoring.HasAnyScore(new[] { 1, 2, 3, 4 }, new[] { 1 }));
        }

        [Test]
        public void WeightedDice_FollowTheirWeights()
        {
            var rng = new Common.GameRandom(9);
            DieDef demir = ZarKatalogu.ById("demir");
            DieDef iye = ZarKatalogu.ById("iye");
            DieDef ulgen = ZarKatalogu.ById("ulgen");

            Assert.IsTrue(Enumerable.Range(0, 200).All(_ => demir.Roll(rng) == 3), "Demir Zar daima 3");
            Assert.IsTrue(Enumerable.Range(0, 300).Any(_ => iye.Roll(rng) == FarkleScoring.Joker), "İye Zarı joker getirir");
            Assert.IsFalse(Enumerable.Range(0, 300).Any(_ => iye.Roll(rng) == 1), "İye Zarı'nda 1 yüzü jokerdir");

            int ones = Enumerable.Range(0, 3000).Count(_ => ulgen.Roll(rng) == 1);
            Assert.That(ones / 3000f, Is.InRange(0.37f, 0.52f), "Ülgen Zarı 1'e 8/18 ≈ %44 oturur");
        }

        [Test]
        public void SetRules_LimitRestrictedDice()
        {
            Assert.IsTrue(ZarKatalogu.IsValidSet(ZarKatalogu.Set("iye", "iye", "kemik", "kemik", "kemik", "kemik")));
            Assert.IsFalse(ZarKatalogu.IsValidSet(ZarKatalogu.Set("iye", "iye", "iye", "kemik", "kemik", "kemik")));
            Assert.IsFalse(ZarKatalogu.IsValidSet(ZarKatalogu.Set("kemik", "kemik")));
        }

        [Test]
        public void Match_UsesEachSidesOwnDice()
        {
            var demirSet = ZarKatalogu.Set("demir", "demir", "kemik", "kemik", "kemik", "kemik");
            DiceMatch match = DiceMatch.Create(3, 9000, kamSet: demirSet);
            match.Roll();
            Assert.AreEqual(3, match.LastRollValues[0]);
            Assert.AreEqual(3, match.LastRollValues[1]);
            Assert.AreEqual("demir", match.LastRollDice[0].Id);
            Assert.AreEqual("kemik", match.LastRollDice[5].Id);
        }

        [Test]
        public void Keep_RemovesThoseExactDiceFromHand()
        {
            var set = ZarKatalogu.Set("demir", "kemik", "kemik", "kemik", "kemik", "kemik");
            DiceMatch match = DiceMatch.Create(3, 9000, kamSet: set);
            match.Roll(3, 1, 2, 4, 6, 6);
            match.Keep(1);
            Assert.AreEqual(5, match.DiceLeft);
            Assert.AreEqual("demir", match.CurrentDice[0].Id);
            Assert.AreEqual(5, match.CurrentDice.Length);
        }

        [Test]
        public void NoScoringDice_IsBust()
        {
            Assert.IsFalse(FarkleScoring.HasAnyScore(new[] { 2, 3, 4, 6, 2, 3 }));
            Assert.IsTrue(FarkleScoring.HasAnyScore(new[] { 2, 3, 4, 6, 2, 5 }));
            Assert.IsTrue(FarkleScoring.HasAnyScore(new[] { 2, 0, 2, 6, 3, 4 }), "Joker iki 2 ile üçlü yapar");
        }

        [Test]
        public void Turn_KeepThenBank_AddsScoreAndPassesTurn()
        {
            DiceMatch match = DiceMatch.Create(1, 2000);
            Assert.IsFalse(match.Roll(1, 1, 1, 2, 3, 4));
            Assert.AreEqual(1000, match.Keep(0, 1, 2));
            Assert.AreEqual(3, match.DiceLeft);
            match.Bank();

            Assert.AreEqual(1000, match.Score(Side.Kam));
            Assert.AreEqual(Side.Rakip, match.Current);
            Assert.AreEqual(MatchPhase.NeedRoll, match.Phase);
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, match.LastKept(Side.Kam).ToArray());
        }

        [Test]
        public void Bust_LosesTurnPoints()
        {
            DiceMatch match = DiceMatch.Create(1, 2000);
            match.Roll(1, 2, 3, 4, 6, 6);
            match.Keep(0);
            Assert.IsTrue(match.Roll(2, 3, 4, 6, 6));
            Assert.AreEqual(0, match.Score(Side.Kam));
            Assert.AreEqual(Side.Rakip, match.Current);
            Assert.AreEqual(TurnOutcome.Busted, match.History.Last().Outcome);
        }

        [Test]
        public void HotDice_AllScored_RollSixAgain()
        {
            DiceMatch match = DiceMatch.Create(1, 5000);
            match.Roll(1, 2, 3, 4, 5, 6);
            Assert.AreEqual(1500, match.Keep(0, 1, 2, 3, 4, 5));
            Assert.AreEqual(DiceMatch.DiceCount, match.DiceLeft);
        }

        [Test]
        public void Keep_RejectsNonScoringSelection_AndDoubleKeep()
        {
            DiceMatch match = DiceMatch.Create(1, 2000);
            match.Roll(1, 2, 3, 4, 6, 6);
            Assert.Throws<System.InvalidOperationException>(() => match.Keep(1));
            match.Keep(0);
            Assert.Throws<System.InvalidOperationException>(() => match.Keep(0));
        }

        [Test]
        public void Bank_RequiresKeepFirst()
        {
            DiceMatch match = DiceMatch.Create(1, 2000);
            Assert.Throws<System.InvalidOperationException>(() => match.Bank());
        }

        [Test]
        public void ReachingTarget_WinsMatch()
        {
            DiceMatch match = DiceMatch.Create(1, 1000);
            match.Roll(1, 1, 1, 2, 3, 4);
            match.Keep(0, 1, 2);
            match.Bank();
            Assert.AreEqual(Side.Kam, match.Winner);
            Assert.AreEqual(MatchPhase.Over, match.Phase);
        }

        [Test]
        public void Karas_HidesOneKamDie()
        {
            DiceMatch match = DiceMatch.Create(1, 2000, new[] { new KarasHile() });
            match.Roll(1, 2, 3, 4, 6, 6);
            Assert.That(match.DarkDieIndex, Is.InRange(0, 5));
        }

        [Test]
        public void Matir_StartsAhead()
        {
            DiceMatch match = DiceMatch.Create(1, 3000, new[] { new MatirHile() });
            Assert.AreEqual(MatirHile.HeadStart, match.Score(Side.Rakip));
        }

        [Test]
        public void Singay_EchoesKamsBestKeptDie()
        {
            DiceMatch match = DiceMatch.Create(1, 5000, new[] { new SingayHile() });
            match.Roll(1, 2, 3, 4, 6, 6);
            match.Keep(0);
            match.Bank();

            match.Roll(2, 3, 4, 6, 2, 3); // normalde batardı
            Assert.AreEqual(MatchPhase.NeedKeep, match.Phase);
            Assert.Contains(1, match.CurrentRoll);
        }

        [Test]
        public void Komur_BurnsMostUsedFaceForNextKamTurn()
        {
            var komur = new KomurHile();
            DiceMatch match = DiceMatch.Create(1, 5000, new[] { komur });
            match.Roll(5, 5, 2, 3, 4, 6);
            match.Keep(0, 1);
            match.Bank();
            Assert.AreEqual(5, komur.BurnedFace);

            match.Roll(2, 2, 3, 3, 4, 1); // Rakip
            match.Keep(5);
            match.Bank();

            Assert.IsTrue(match.Roll(5, 2, 3, 4, 6, 6), "Yanan 5 puan yazmamalı: batma");
            Assert.AreEqual(0, komur.BurnedFace, "Yanma bir tur sürer");
        }

        [Test]
        public void Badis_KamStartsTurnWithFiveDice_DieReturnsAfterFirstKeep()
        {
            DiceMatch match = DiceMatch.Create(1, 2000, new[] { new BadisHile() });
            Assert.AreEqual(5, match.DiceLeft);
            match.Roll(1, 2, 3, 4, 6);
            match.Keep(0);
            Assert.AreEqual(5, match.DiceLeft, "Balçıktaki zar ilk ayırmadan sonra geri döner");
            match.Bank();
            Assert.AreEqual(DiceMatch.DiceCount, match.DiceLeft, "Rakip 6 zarla başlar");
        }

        [Test]
        public void Badis_KeepingAllFiveDice_IsHotDice()
        {
            DiceMatch match = DiceMatch.Create(1, 9000, new[] { new BadisHile() });
            match.Roll(1, 1, 1, 5, 5);
            match.Keep(0, 1, 2, 3, 4);
            Assert.AreEqual(DiceMatch.DiceCount, match.DiceLeft);
        }

        [Test]
        public void Kerey_RescuesBustOncePerTurn()
        {
            int rescued = 0;
            for (int seed = 0; seed < 50; seed++)
            {
                DiceMatch match = DiceMatch.Create(seed, 9000, new[] { new KereyHile() }, first: Side.Rakip);
                if (!match.Roll(2, 2, 3, 3, 4, 6)) rescued++;
            }
            Assert.Greater(rescued, 40, "Batacak atışların çoğu kurtarılmalı");
        }

        [Test]
        public void Temir_ArmorSavesFirstTwoBustsOnly()
        {
            var temir = new TemirHile();
            DiceMatch match = DiceMatch.Create(1, 9000, new[] { temir }, first: Side.Rakip);
            for (int bust = 1; bust <= TemirHile.ArmorCharges + 1; bust++)
            {
                match.Roll(1, 2, 3, 4, 6, 6);
                match.Keep(0);
                match.Roll(2, 3, 4, 6, 6);
                bool saved = bust <= TemirHile.ArmorCharges;
                Assert.AreEqual(saved ? TurnOutcome.BustSaved : TurnOutcome.Busted, match.History.Last().Outcome, $"batış {bust}");
                Assert.AreEqual(100 * System.Math.Min(bust, TemirHile.ArmorCharges), match.Score(Side.Rakip));

                // Kam turunu hemen bitir.
                match.Roll(2, 2, 3, 3, 4, 6);
            }
            Assert.IsFalse(temir.ArmorIntact);
        }

        [Test]
        public void Ucar_OneDieLeft_CountsAsHotDice()
        {
            DiceMatch match = DiceMatch.Create(1, 9000, new[] { new UcarHile() }, first: Side.Rakip);
            match.Roll(1, 1, 1, 5, 5, 3);
            match.Keep(0, 1, 2, 3, 4);
            Assert.AreEqual(DiceMatch.DiceCount, match.DiceLeft);
        }

        [Test]
        public void Erlik_RollsExtraDie_AndDropsOne()
        {
            var erlik = new ErlikHile();
            DiceMatch match = DiceMatch.Create(1, 9000, new[] { erlik }, first: Side.Rakip);
            match.Roll(1, 1, 1, 2, 3, 4, 6);
            Assert.AreEqual(6, match.CurrentRoll.Length);
            Assert.AreEqual(3, match.CurrentRoll.Count(d => d == 1));
            Assert.Greater(erlik.HeldDie, 0);
        }

        [Test]
        public void Erlik_WeakenedBySaci_HoldsNothing()
        {
            var erlik = new ErlikHile(weakenedBySaci: true);
            DiceMatch match = DiceMatch.Create(1, 9000, new[] { erlik }, first: Side.Rakip);
            match.Roll(1, 1, 1, 2, 3, 4, 6);
            Assert.AreEqual(0, erlik.HeldDie);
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
            var modifiers = floor == 0 ? new MatchModifier[0] : new[] { KatBeyiHileleri.ForFloor(floor) };
            int target = KatBeyiHileleri.TargetForFloor(System.Math.Max(1, System.Math.Min(floor, 9)), boss: floor > 0);
            DiceMatch match = DiceMatch.Create(500 + floor, target, modifiers);
            var kam = new ZarBot();
            var rakip = new ZarBot(ZarBotProfile.Greedy);

            int turns = 0;
            while (match.Winner == null && turns++ < 1000)
            {
                (match.Current == Side.Kam ? kam : rakip).PlayTurn(match);
            }

            Assert.IsNotNull(match.Winner, $"Kat {floor} maçı bitmedi");
        }

        [Test]
        public void Bosses_HurtWinRate()
        {
            int Wins(int floor)
            {
                int wins = 0;
                for (int seed = 0; seed < 200; seed++)
                {
                    var mods = floor == 0 ? new MatchModifier[0] : new[] { KatBeyiHileleri.ForFloor(floor) };
                    DiceMatch match = DiceMatch.Create(seed, 3000, mods);
                    var bot = new ZarBot();
                    int turns = 0;
                    while (match.Winner == null && turns++ < 1000) bot.PlayTurn(match);
                    if (match.Winner == Side.Kam) wins++;
                }
                return wins;
            }

            int baseline = Wins(0);
            var report = Enumerable.Range(1, 10).Select(f => (floor: f, wins: Wins(f))).ToList();
            TestContext.WriteLine($"Hilesiz: {baseline}/200 · " + string.Join(" · ", report.Select(r => $"K{r.floor}: {r.wins}")));

            foreach (int floor in new[] { 2, 4, 5, 10 })
            {
                Assert.Less(report[floor - 1].wins, baseline, $"Kat {floor} hilesi Kam'ı zorlamalı");
            }
        }
    }
}
