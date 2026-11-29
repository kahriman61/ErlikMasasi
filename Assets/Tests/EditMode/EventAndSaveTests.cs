using System.Linq;
using ErlikMasasi.Common;
using ErlikMasasi.Content;
using ErlikMasasi.Run;
using ErlikMasasi.Story;
using NUnit.Framework;

namespace ErlikMasasi.Tests
{
    public class EventAndSaveTests
    {
        [Test]
        public void MetaSave_RoundTrips()
        {
            var meta = new MetaState();
            meta.RecordDeath();
            meta.RecordDeath();
            meta.RecordEnding("ak_kam");
            meta.SetPermanentFlag("bir_ruhu_kurtardi");

            var loaded = new MetaState();
            Assert.IsTrue(MetaSave.TryLoad(MetaSave.Serialize(meta), loaded));
            Assert.AreEqual(2, loaded.Deaths);
            Assert.IsTrue(loaded.HasSeenEnding("ak_kam"));
            Assert.IsTrue(loaded.HasPermanentFlag("bir_ruhu_kurtardi"));
        }

        [Test]
        public void MetaSave_ToleratesGarbage()
        {
            var meta = new MetaState();
            meta.RecordDeath();
            Assert.IsFalse(MetaSave.TryLoad("bozuk\n=\ndeaths=abc\nfoo=bar", meta));
            Assert.AreEqual(0, meta.Deaths);
            Assert.IsFalse(MetaSave.TryLoad(null, meta));
        }

        [Test]
        public void EventPool_HasElevenUniqueEvents()
        {
            Assert.AreEqual(11, SampleContent.Events.Count);
            Assert.AreEqual(11, SampleContent.Events.Select(e => e.Id).Distinct().Count());
            foreach (StoryEvent e in SampleContent.Events) Assert.AreSame(e.Dialogue, SampleContent.DialogueById(e.Id), e.Id);
        }

        [TestCase(0)]
        [TestCase(60)]
        [TestCase(-60)]
        public void EveryEvent_HasAnAvailableChoice_EvenBroke(int karma)
        {
            foreach (StoryEvent e in SampleContent.Events)
            {
                RunState run = RunState.Start(1, new MetaState());
                run.Story.AddKarma(karma);
                Assert.IsTrue(DialogueRunner.VisibleChoices(e.Dialogue, run.Context).Any(v => v.Available), e.Id);
            }
        }

        [Test]
        public void EveryChoice_CanBeAppliedWithoutError()
        {
            foreach (StoryEvent e in SampleContent.Events)
            {
                foreach (DialogueChoice choice in e.Dialogue.Choices)
                {
                    RunState run = RunState.Start(2, new MetaState());
                    run.AddKut(500);
                    run.Story.AddKarma(choice.Condition != null && choice.Condition.Hint.StartsWith("Kara") ? -60 : 40);
                    for (int i = 0; i < 3; i++) run.Meta.RecordDeath();
                    Assert.IsTrue(choice.Condition == null || choice.Condition.Evaluate(run.Context), $"{e.Id}/{choice.Id}");
                    DialogueRunner.Choose(e.Dialogue, choice.Id, run.Context);
                }
            }
        }

        [Test]
        public void DieGifts_ReplaceCheapestDie_AndCursesToo()
        {
            RunState run = RunState.Start(3, new MetaState());
            Assert.IsTrue(run.GiveDie("ulgen"));
            Assert.AreEqual(1, run.Dice.Count(d => d == "ulgen"));
            Assert.IsTrue(run.GiveDie("kormos"));
            Assert.AreEqual(1, run.Dice.Count(d => d == "kormos"));
            Assert.AreEqual(1, run.Dice.Count(d => d == "ulgen"), "lanet pahalı zarı değil Kemik Zarı götürür");
        }

        [Test]
        public void EventJoker_WithFullSlots_WaitsForReplaceChoice()
        {
            RunState run = RunState.Start(6, new MetaState());
            run.TryAddJoker("su_iyesi");
            run.TryAddJoker("ay_tamgasi");
            run.AddKut(100);

            DialogueRunner.Choose(Olaylar.SonmusOcak, "besle", run.Context);
            Assert.AreEqual("ocak_iyesi", run.TakePendingJoker());
            Assert.IsNull(run.TakePendingJoker());

            Effect.Joker("su_iyesi").Apply(run.Context);
            Assert.IsNull(run.TakePendingJoker(), "sahip olunan Joker kuyruğa girmez");
        }

        [Test]
        public void Heal_NeverExceedsStartingLife()
        {
            RunState run = RunState.Start(4, new MetaState());
            Effect.Heal().Apply(run.Context);
            Assert.AreEqual(RunState.StartingLife, run.Life);
        }

        [Test]
        public void EventPicker_DrawsAllEligibleEventsOverARun()
        {
            RunState run = RunState.Start(5, new MetaState());
            run.Story.AddKarma(30);
            run.EnterFloor(5);
            var rng = new GameRandom(1);
            int seen = 0;
            while (EventPicker.Pick(SampleContent.Events, run.Context, rng) != null) seen++;
            Assert.AreEqual(11, seen);
        }
    }
}
