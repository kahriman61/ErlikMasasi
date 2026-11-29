using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Map;
using ErlikMasasi.Run;
using ErlikMasasi.Story;
using ErlikMasasi.Zar;
using NUnit.Framework;

namespace ErlikMasasi.Tests
{
    public class JokerTests
    {
        private static DiceMatch MatchWith(string jokerId, int level = 1, int target = 10000) =>
            DiceMatch.Create(1, target, new MatchModifier[] { Jokerler.ById(jokerId).Create(level) });

        [Test]
        public void SuIyesi_AddsBonusPerFive_OnlyForKam()
        {
            DiceMatch match = MatchWith("su_iyesi", 2);
            match.Roll(5, 5, 2, 3, 4, 6);
            Assert.AreEqual(100 + 100, match.Keep(0, 1));
            match.Bank();

            match.Roll(5, 2, 3, 4, 6, 6);
            Assert.AreEqual(50, match.Keep(0), "rakibe etkisi yok");
        }

        [Test]
        public void AtesIyesi_BoostsSets()
        {
            DiceMatch match = MatchWith("ates_iyesi");
            match.Roll(4, 4, 4, 2, 3, 6);
            Assert.AreEqual(500, match.Keep(0, 1, 2));
        }

        [Test]
        public void PreviewKeep_IncludesJokerBonus()
        {
            DiceMatch match = MatchWith("su_iyesi");
            match.Roll(5, 2, 3, 4, 6, 6);
            Assert.AreEqual(75, match.PreviewKeep(new[] { 0 }));
            Assert.AreEqual(FarkleScoring.Invalid, match.PreviewKeep(new[] { 1 }));
        }

        [Test]
        public void OcakIyesi_SalvagesPartOfBust()
        {
            DiceMatch match = MatchWith("ocak_iyesi", 2);
            match.Roll(1, 1, 1, 2, 3, 4);
            match.Keep(0, 1, 2);
            match.Roll(2, 3, 4);
            Assert.AreEqual(500, match.Score(Side.Kam));
            Assert.AreEqual(Side.Rakip, match.Current);
        }

        [Test]
        public void AyTamgasi_BonusOnBigBank()
        {
            DiceMatch match = MatchWith("ay_tamgasi");
            match.Roll(1, 1, 1, 2, 3, 4);
            match.Keep(0, 1, 2);
            match.Bank();
            Assert.AreEqual(1150, match.Score(Side.Kam));
        }

        [Test]
        public void BoruTamgasi_BonusOnHotDice()
        {
            DiceMatch match = MatchWith("boru_tamgasi");
            match.Roll(1, 2, 3, 4, 5, 6);
            match.Keep(0, 1, 2, 3, 4, 5);
            Assert.AreEqual(1500 + 200, match.TurnPoints);
            Assert.AreEqual(6, match.DiceLeft);
        }

        [Test]
        public void YerIyesi_TwoDiceLeftIsHotAtLevelTwo()
        {
            DiceMatch match = MatchWith("yer_iyesi", 2);
            match.Roll(1, 1, 5, 5, 2, 3);
            match.Keep(0, 1, 2, 3);
            Assert.AreEqual(6, match.DiceLeft);
        }

        [Test]
        public void KokTamga_StartsAhead()
        {
            Assert.AreEqual(400, MatchWith("kok_tamga", 2).Score(Side.Kam));
        }

        [Test]
        public void ErlikZari_RerollsABustOncePerTurn()
        {
            int saved = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                DiceMatch match = DiceMatch.Create(seed, 10000, new MatchModifier[] { Jokerler.ById(Jokerler.ErlikZari).Create(1) });
                if (!match.Roll(2, 2, 3, 4, 6, 6)) saved++;
            }
            Assert.Greater(saved, 100, "puansız atışın çoğu yeniden atışla kurtulmalı");
        }

        [Test]
        public void Run_JokerSlotsLevelsAndYabasSeal()
        {
            RunState run = RunState.Start(1, new MetaState());
            Assert.IsTrue(run.TryAddJoker("su_iyesi"));
            Assert.IsFalse(run.TryAddJoker("su_iyesi"), "aynı Joker iki kez alınmaz");
            Assert.IsTrue(run.TryAddJoker("ay_tamgasi"));
            Assert.IsFalse(run.TryAddJoker("kok_tamga"), "2 slot");

            Assert.IsTrue(run.UpgradeJoker("su_iyesi"));
            Assert.IsFalse(run.UpgradeJoker("su_iyesi"), "en fazla seviye 2");
            Assert.AreEqual(2, run.JokerLevel("su_iyesi"));

            Assert.IsTrue(run.ReplaceJoker("ay_tamgasi", "kok_tamga"));
            CollectionAssert.AreEqual(new[] { "su_iyesi", "kok_tamga" }, run.Jokers.ToArray());

            run.EnterFloor(6);
            TableSetup yabas = Encounters.Table(run, MapNodeType.KatBeyi);
            List<JokerModifier> active = run.JokerModifiersFor(yabas, out List<string> sealedJokers);
            Assert.AreEqual(1, active.Count);
            Assert.AreEqual(2, active[0].Level);
            CollectionAssert.AreEqual(new[] { "kok_tamga" }, sealedJokers);
        }

        [Test]
        public void ShopAndReward_OfferJokersKamDoesNotOwn()
        {
            RunState run = RunState.Start(9, new MetaState());
            run.TryAddJoker("su_iyesi");
            MapNode node = run.Map.Nodes.First();
            JokerDef[] offers = Encounters.ShopJokers(run, node);
            Assert.AreEqual(2, offers.Length);
            Assert.That(offers.Select(j => j.Id), Has.None.EqualTo("su_iyesi").And.None.EqualTo(Jokerler.ErlikZari));
            Assert.IsNotNull(Encounters.RewardJoker(run, node));

            Assert.AreEqual(Encounters.BuyResult.NotEnoughKut, Encounters.BuyJoker(run, offers[0]));
            run.AddKut(500);
            Assert.AreEqual(Encounters.BuyResult.Bought, Encounters.BuyJoker(run, offers[0]));
            Assert.AreEqual(Encounters.BuyResult.NoSlot, Encounters.BuyJoker(run, offers[1]));
        }
    }
}
