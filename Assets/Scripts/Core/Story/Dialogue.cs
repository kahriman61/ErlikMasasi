using System;
using System.Collections.Generic;
using System.Linq;

namespace ErlikMasasi.Story
{
    public sealed class DialogueChoice
    {
        public DialogueChoice(string id, string text, IEnumerable<Effect> effects, Condition condition = null, bool hiddenWhenLocked = false, string nextDialogueId = null)
        {
            Id = id;
            Text = text;
            Effects = effects?.ToList() ?? new List<Effect>();
            Condition = condition;
            HiddenWhenLocked = hiddenWhenLocked;
            NextDialogueId = nextDialogueId;
        }

        public string Id { get; }
        public string Text { get; }
        public IReadOnlyList<Effect> Effects { get; }
        public Condition Condition { get; }

        /// <summary>Sürpriz seçenekler (meta hafıza gibi) kilitliyken hiç gösterilmez.</summary>
        public bool HiddenWhenLocked { get; }

        public string NextDialogueId { get; }
    }

    public sealed class Dialogue
    {
        public Dialogue(string id, string speaker, string text, IEnumerable<DialogueChoice> choices)
        {
            Id = id;
            Speaker = speaker;
            Text = text;
            Choices = choices.ToList();
        }

        public string Id { get; }
        public string Speaker { get; }
        public string Text { get; }
        public IReadOnlyList<DialogueChoice> Choices { get; }

        public DialogueChoice Choice(string choiceId) =>
            Choices.FirstOrDefault(c => c.Id == choiceId) ?? throw new ArgumentException($"'{Id}' diyaloğunda '{choiceId}' seçeneği yok");
    }

    /// <summary>Arayüze gösterilecek seçenek: seçilebilir mi, kilitliyse ipucu ne.</summary>
    public readonly struct ChoiceView
    {
        public ChoiceView(DialogueChoice choice, bool available, string lockHint)
        {
            Choice = choice;
            Available = available;
            LockHint = lockHint;
        }

        public DialogueChoice Choice { get; }
        public bool Available { get; }
        public string LockHint { get; }
    }

    public static class DialogueRunner
    {
        /// <summary>Gösterilecek seçenekler. Kilitliler ipucuyla gelir; gizli kilitliler hiç gelmez.</summary>
        public static List<ChoiceView> VisibleChoices(Dialogue dialogue, StoryContext context)
        {
            var views = new List<ChoiceView>();
            foreach (DialogueChoice choice in dialogue.Choices)
            {
                bool available = choice.Condition == null || choice.Condition.Evaluate(context);
                if (!available && choice.HiddenWhenLocked) continue;
                views.Add(new ChoiceView(choice, available, available ? null : choice.Condition.Hint));
            }
            return views;
        }

        /// <summary>Seçimi uygular, geçmişe kaydeder ve varsa sonraki diyaloğun kimliğini döndürür.</summary>
        public static string Choose(Dialogue dialogue, string choiceId, StoryContext context)
        {
            DialogueChoice choice = dialogue.Choice(choiceId);
            if (choice.Condition != null && !choice.Condition.Evaluate(context))
                throw new InvalidOperationException($"'{choiceId}' seçeneği kilitli: {choice.Condition.Hint}");

            int before = context.Story.Karma;
            choice.Effects.ApplyAll(context);
            context.Story.Record(new ChoiceRecord(context.Run?.Floor ?? 0, dialogue.Id, choice.Id, before, context.Story.Karma));
            return choice.NextDialogueId;
        }
    }
}
