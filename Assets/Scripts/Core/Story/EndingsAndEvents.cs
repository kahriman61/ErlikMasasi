using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Common;

namespace ErlikMasasi.Story
{
    public sealed class Ending
    {
        public Ending(string id, string title, string text, int priority, Condition condition = null, bool secret = false)
        {
            Id = id;
            Title = title;
            Text = text;
            Priority = priority;
            Condition = condition;
            Secret = secret;
        }

        public string Id { get; }
        public string Title { get; }
        public string Text { get; }
        public int Priority { get; }

        /// <summary>null = şartsız (varsayılan son).</summary>
        public Condition Condition { get; }

        public bool Secret { get; }
    }

    public static class EndingSelector
    {
        /// <summary>Şartı tutan sonlar arasından önceliği en yüksek olanı seçer ve kalıcı olarak kaydeder.</summary>
        public static Ending Select(IEnumerable<Ending> endings, StoryContext context, bool record = true)
        {
            Ending chosen = endings
                .Where(e => e.Condition == null || e.Condition.Evaluate(context))
                .OrderByDescending(e => e.Priority)
                .FirstOrDefault() ?? throw new InvalidOperationException("Hiçbir son seçilemedi: şartsız varsayılan son eksik");

            if (record) context.Meta.RecordEnding(chosen.Id);
            return chosen;
        }
    }

    /// <summary>Bilinmez düğümünde çıkabilecek olay.</summary>
    public sealed class StoryEvent
    {
        public StoryEvent(string id, Dialogue dialogue, int weight = 10, Condition condition = null, int minFloor = 1)
        {
            Id = id;
            Dialogue = dialogue;
            Weight = weight;
            Condition = condition;
            MinFloor = minFloor;
        }

        public string Id { get; }
        public Dialogue Dialogue { get; }
        public int Weight { get; }
        public Condition Condition { get; }
        public int MinFloor { get; }

        public string SeenFlag => SeenFlagFor(Id);
        public static string SeenFlagFor(string id) => "olay_goruldu:" + id;
    }

    public static class EventPicker
    {
        /// <summary>Şartı tutan ve bu run'da görülmemiş olaylardan ağırlıklı rastgele birini seçer. Yoksa null.</summary>
        public static StoryEvent Pick(IEnumerable<StoryEvent> events, StoryContext context, GameRandom rng)
        {
            int floor = context.Run?.Floor ?? 1;
            List<StoryEvent> pool = events
                .Where(e => !context.Story.HasFlag(e.SeenFlag))
                .Where(e => floor >= e.MinFloor)
                .Where(e => e.Condition == null || e.Condition.Evaluate(context))
                .ToList();
            if (pool.Count == 0) return null;

            int total = pool.Sum(e => e.Weight);
            int roll = rng.Range(0, total);
            foreach (StoryEvent storyEvent in pool)
            {
                roll -= storyEvent.Weight;
                if (roll < 0)
                {
                    context.Story.SetFlag(storyEvent.SeenFlag);
                    return storyEvent;
                }
            }
            return null;
        }
    }
}
