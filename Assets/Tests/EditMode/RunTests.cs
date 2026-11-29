using System.Linq;
using ErlikMasasi.Map;
using ErlikMasasi.Run;
using ErlikMasasi.Story;
using ErlikMasasi.Zar;
using NUnit.Framework;

namespace ErlikMasasi.Tests
{
    public class RunTests
    {
        private static void WalkToBoss(RunState run)
        {
            while (!run.Navigator.AtBoss) run.Navigator.MoveTo(run.Navigator.Available.First());
        }

        [Test]
        public void Run_StartsWithSixBoneDiceAndThreeLives()
        {
            RunState run = RunState.Start(1, new MetaState());
            Assert.AreEqual(3, run.Life);
            Assert.AreEqual(6, run.Dice.Count);
            Assert.That(run.Dice, Is.All.EqualTo("kemik"));
        }

        [Test]
        public void WinningATable_GivesKutAndStaysOnFloor()
        {
            RunState run = RunState.Start(2, new MetaState());
            TableSetup table = Encounters.Table(run, MapNodeType.Masa);
            Assert.AreEqual(TableResult.Won, run.ResolveTable(table, won: true));
            Assert.AreEqual(table.RewardKut, run.Kut);
            Assert.AreEqual(1, run.Floor);
        }

        [Test]
        public void BeatingBosses_DescendsToPalaceAndErlikWinsTheRun()
        {
            RunState run = RunState.Start(3, new MetaState());
            for (int floor = 1; floor <= RunState.LastFloor; floor++)
            {
                WalkToBoss(run);
                TableSetup boss = Encounters.Table(run, MapNodeType.KatBeyi);
                Assert.AreEqual(TableKind.KatBeyi, boss.Kind);
                Assert.AreEqual(TableResult.Descended, run.ResolveTable(boss, won: true));
                Assert.AreEqual(floor + 1, run.Floor);
            }

            Assert.IsTrue(run.InPalace);
            TableSetup erlik = Encounters.Table(run, MapNodeType.KatBeyi);
            Assert.AreEqual(TableKind.Erlik, erlik.Kind);
            Assert.AreEqual("Erlik Han", erlik.Opponent);
            Assert.AreEqual(TableResult.RunWon, run.ResolveTable(erlik, won: true));
            Assert.IsTrue(run.Won);
        }

        [Test]
        public void LosingTables_CostsLivesUntilDeath()
        {
            RunState run = RunState.Start(4, new MetaState());
            TableSetup table = Encounters.Table(run, MapNodeType.Masa);
            Assert.AreEqual(TableResult.LostLife, run.ResolveTable(table, won: false));
            Assert.AreEqual(TableResult.LostLife, run.ResolveTable(table, won: false));
            Assert.AreEqual(TableResult.Died, run.ResolveTable(table, won: false));
            Assert.IsTrue(run.IsDead);
        }

        [Test]
        public void Rest_RestoresOneLifeUpToStartingLife()
        {
            RunState run = RunState.Start(5, new MetaState());
            Assert.IsFalse(run.Rest());
            run.AddLife(-2);
            Assert.IsTrue(run.Rest());
            Assert.AreEqual(2, run.Life);
        }

        [Test]
        public void ShopOffers_AreDeterministicAndDistinct()
        {
            RunState run = RunState.Start(6, new MetaState());
            MapNode node = run.Map.Nodes.First();
            DieDef[] a = Encounters.ShopOffers(run, node);
            DieDef[] b = Encounters.ShopOffers(run, node);
            Assert.AreEqual(3, a.Length);
            CollectionAssert.AreEqual(a.Select(d => d.Id), b.Select(d => d.Id));
            Assert.AreEqual(3, a.Select(d => d.Id).Distinct().Count());
            Assert.That(a.Select(d => d.Id), Has.None.EqualTo("kemik").And.None.EqualTo("kormos"));
        }

        [Test]
        public void Buying_ReplacesABoneDieAndSpendsKut()
        {
            RunState run = RunState.Start(7, new MetaState());
            DieDef fisilti = ZarKatalogu.ById("fisilti");
            Assert.AreEqual(Encounters.BuyResult.NotEnoughKut, Encounters.Buy(run, fisilti, out _, out _));

            run.AddKut(100);
            Assert.AreEqual(Encounters.BuyResult.Bought, Encounters.Buy(run, fisilti, out int slot, out DieDef replaced));
            Assert.AreEqual("kemik", replaced.Id);
            Assert.AreEqual("fisilti", run.Dice[slot]);
            Assert.AreEqual(100 - fisilti.Price, run.Kut);
        }

        [Test]
        public void ReplaceDie_RespectsSetLimits()
        {
            RunState run = RunState.Start(8, new MetaState());
            Assert.IsTrue(run.ReplaceDie(0, "demir"));
            Assert.IsTrue(run.ReplaceDie(1, "demir"));
            Assert.IsFalse(run.ReplaceDie(2, "demir"));
            Assert.AreEqual("kemik", run.Dice[2]);
        }

        [Test]
        public void Simulator_PlaysWholeRunsWithoutErrors()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                RunSimulator.RunResult result = RunSimulator.Play(seed);
                Assert.That(result.LastFloor, Is.InRange(1, RunState.PalaceFloor + 1));
            }
            TestContext.WriteLine(RunSimulator.Report(40));
        }

        [Test]
        public void KormosDice_GetStrongerDeeper()
        {
            Assert.AreEqual(4, Encounters.KormosDice(1).Count(d => d.Id == "kormos"));
            Assert.AreEqual(0, Encounters.KormosDice(9).Count(d => d.Id == "kormos"));
            Assert.AreEqual(0, Encounters.KormosDice(1).Count(d => d.Id == "fisilti"));
            Assert.AreEqual(4, Encounters.KormosDice(9).Count(d => d.Id == "fisilti"));
            Assert.That(Enumerable.Range(1, 9).All(f => ZarKatalogu.IsValidSet(Encounters.KormosDice(f))));
        }
    }
}
