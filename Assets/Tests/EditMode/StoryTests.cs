using System.Linq;
using ErlikMasasi.Content;
using ErlikMasasi.Run;
using ErlikMasasi.Story;
using NUnit.Framework;
using static ErlikMasasi.Content.SampleContent;

namespace ErlikMasasi.Tests
{
    public class StoryTests
    {
        private static RunState NewRun(int deaths = 0)
        {
            var meta = new MetaState();
            for (int i = 0; i < deaths; i++) meta.RecordDeath();
            return RunState.Start(42, meta);
        }

        private static void Choose(RunState run, Dialogue dialogue, string choiceId) =>
            DialogueRunner.Choose(dialogue, choiceId, run.Context);

        [Test]
        public void KarmaTiers_MatchBrief()
        {
            Assert.AreEqual(KarmaTier.Kara, StoryState.TierOf(-60));
            Assert.AreEqual(KarmaTier.KaraEgilimli, StoryState.TierOf(-59));
            Assert.AreEqual(KarmaTier.KaraEgilimli, StoryState.TierOf(-20));
            Assert.AreEqual(KarmaTier.Denge, StoryState.TierOf(-19));
            Assert.AreEqual(KarmaTier.Denge, StoryState.TierOf(19));
            Assert.AreEqual(KarmaTier.AkEgilimli, StoryState.TierOf(20));
            Assert.AreEqual(KarmaTier.Ak, StoryState.TierOf(60));
        }

        [Test]
        public void Karma_IsClamped()
        {
            var story = new StoryState();
            story.AddKarma(500);
            Assert.AreEqual(100, story.Karma);
            story.AddKarma(-1000);
            Assert.AreEqual(-100, story.Karma);
        }

        [Test]
        public void LockedChoice_ShownWithHint()
        {
            RunState run = NewRun();
            var views = DialogueRunner.VisibleChoices(KayipRuh, run.Context);
            ChoiceView davul = views.Single(v => v.Choice.Id == "davul");
            Assert.IsFalse(davul.Available);
            Assert.AreEqual("Ak en az 20", davul.LockHint);
            Assert.Throws<System.InvalidOperationException>(() => Choose(run, KayipRuh, "davul"));
        }

        [Test]
        public void SecretChoice_HiddenUntilThreeDeaths()
        {
            Assert.IsFalse(DialogueRunner.VisibleChoices(ErlikKizi, NewRun(2).Context).Any(v => v.Choice.Id == "beni_taniyorsun"));
            Assert.IsTrue(DialogueRunner.VisibleChoices(ErlikKizi, NewRun(3).Context).Any(v => v.Choice.Id == "beni_taniyorsun" && v.Available));
        }

        [Test]
        public void ChoiceEffects_ChangeRunResources_AndRecordHistory()
        {
            RunState run = NewRun();
            Choose(run, ErlikKizi, "kabul");
            Assert.AreEqual(-15, run.Story.Karma);
            Assert.AreEqual(RunState.StartingLife - 1, run.Life);
            CollectionAssert.Contains(run.Jokers.ToList(), Jokers.ErlikZari);
            Assert.AreEqual(1, run.Story.Affinity(Characters.ErlikKizlari));
            Assert.AreEqual(1, run.Story.History.Count);
            Assert.AreEqual(0, run.Story.History[0].KarmaBefore);
            Assert.AreEqual(-15, run.Story.History[0].KarmaAfter);
        }

        [Test]
        public void AkPlayer_ReachesUlgeninIsigi()
        {
            RunState run = NewRun();
            Choose(run, KayipRuh, "yol_tarif");        // 10
            Choose(run, ErlikKizi, "pazarliga_girme"); // 15
            Choose(run, KayipRuh, "yol_tarif");        // 25
            Choose(run, KayipRuh, "davul");            // 40
            Choose(run, KereyHan, "bagisla");          // 55
            Choose(run, ErlikKizi, "pazarliga_girme"); // 60

            var finalChoices = DialogueRunner.VisibleChoices(ErlikFinal, run.Context).Where(v => v.Available).Select(v => v.Choice.Id);
            CollectionAssert.AreEquivalent(new[] { "can", "ruh", "takas" }, finalChoices);

            Choose(run, ErlikFinal, "ruh");
            Ending ending = EndingSelector.Select(Endings, run.Context);
            Assert.AreEqual("ulgenin_isigi", ending.Id);
            Assert.IsTrue(run.Meta.HasSeenEnding("ulgenin_isigi"));
            Assert.IsTrue(run.Meta.HasPermanentFlag(Flags.BirRuhuKurtardi));
        }

        [Test]
        public void KaraPlayer_ReachesYeniErlik()
        {
            RunState run = NewRun();
            Choose(run, KayipRuh, "kut_al");   // -12
            Choose(run, ErlikKizi, "kabul");   // -27, kızlar 1
            Choose(run, ErlikKizi, "kabul");   // -42, kızlar 2
            Choose(run, KayipRuh, "kut_al");   // -54
            Choose(run, KereyHan, "ittifak");  // -59
            Choose(run, KayipRuh, "kut_al");   // -71

            var finalChoices = DialogueRunner.VisibleChoices(ErlikFinal, run.Context).Where(v => v.Available).Select(v => v.Choice.Id);
            CollectionAssert.AreEquivalent(new[] { "can", "taht" }, finalChoices);

            Choose(run, ErlikFinal, "taht");
            Assert.AreEqual("yeni_erlik", EndingSelector.Select(Endings, run.Context).Id);
        }

        [Test]
        public void TahtBetweenMinus60AndMinus69_FallsBackToKaraKam()
        {
            RunState run = NewRun();
            run.Story.AddKarma(-65);
            run.Story.AddAffinity(Characters.ErlikKizlari, 2);
            Choose(run, ErlikFinal, "taht");
            Assert.AreEqual("kara_kam", EndingSelector.Select(Endings, run.Context).Id);
        }

        [Test]
        public void UndecidedPlayer_ReachesBozkiraDonus()
        {
            RunState run = NewRun();
            Choose(run, KayipRuh, "gec");
            Choose(run, ErlikKizi, "vazgec");
            Choose(run, KereyHan, "soy");

            var finalChoices = DialogueRunner.VisibleChoices(ErlikFinal, run.Context).Where(v => v.Available).Select(v => v.Choice.Id);
            CollectionAssert.AreEquivalent(new[] { "can" }, finalChoices);

            Choose(run, ErlikFinal, "can");
            Assert.AreEqual("bozkira_donus", EndingSelector.Select(Endings, run.Context).Id);
        }

        [Test]
        public void SoulSwap_ReachesDeliDumrul()
        {
            RunState run = NewRun();
            run.Story.AddKarma(20);
            Choose(run, KayipRuh, "davul");
            Choose(run, ErlikFinal, "takas");
            Assert.AreEqual("deli_dumrul", EndingSelector.Select(Endings, run.Context).Id);
        }

        [Test]
        public void EventPicker_NeverRepeatsInOneRun()
        {
            RunState run = NewRun();
            var rng = new Common.GameRandom(1);
            var seen = new System.Collections.Generic.HashSet<string>();
            StoryEvent picked;
            while ((picked = EventPicker.Pick(Events, run.Context, rng)) != null)
                Assert.IsTrue(seen.Add(picked.Id), $"{picked.Id} iki kez çıktı");
            Assert.Greater(seen.Count, 0);
        }

        [Test]
        public void Death_KeepsMeta_ResetsStory()
        {
            RunState run = NewRun();
            run.Story.AddKarma(40);
            run.Story.SetFlag(Flags.KereyBagislandi);
            RunState next = run.DieAndRestart(99);
            Assert.AreEqual(1, next.Meta.Deaths);
            Assert.AreEqual(0, next.Story.Karma);
            Assert.IsFalse(next.Story.HasFlag(Flags.KereyBagislandi));
            Assert.AreEqual(1, next.Floor);
        }

        [Test]
        public void Content_HasNineBossesPlusErlik_AndSixEndings()
        {
            Assert.AreEqual(10, Bosses.Count);
            Assert.AreEqual(6, Endings.Count);
            Assert.AreEqual(2, Endings.Count(e => e.Secret));
            Assert.AreEqual(1, Endings.Count(e => e.Condition == null));
        }
    }
}
