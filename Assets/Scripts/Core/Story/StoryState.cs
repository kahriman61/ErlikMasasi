using System;
using System.Collections.Generic;

namespace ErlikMasasi.Story
{
    /// <summary>Ülgen (Ak, +100) ile Erlik (Kara, −100) arasındaki beş kademe.</summary>
    public enum KarmaTier
    {
        Kara = 0,
        KaraEgilimli = 1,
        Denge = 2,
        AkEgilimli = 3,
        Ak = 4,
    }

    public sealed class ChoiceRecord
    {
        public ChoiceRecord(int floor, string dialogueId, string choiceId, int karmaBefore, int karmaAfter)
        {
            Floor = floor;
            DialogueId = dialogueId;
            ChoiceId = choiceId;
            KarmaBefore = karmaBefore;
            KarmaAfter = karmaAfter;
        }

        public int Floor { get; }
        public string DialogueId { get; }
        public string ChoiceId { get; }
        public int KarmaBefore { get; }
        public int KarmaAfter { get; }
    }

    /// <summary>Bir run'ın hikâye durumu. Ölünce sıfırlanır.</summary>
    public sealed class StoryState
    {
        public const int MinKarma = -100;
        public const int MaxKarma = 100;

        private readonly HashSet<string> flags = new HashSet<string>();
        private readonly Dictionary<string, int> affinity = new Dictionary<string, int>();
        private readonly List<ChoiceRecord> history = new List<ChoiceRecord>();

        public int Karma { get; private set; }
        public KarmaTier Tier => TierOf(Karma);
        public IReadOnlyCollection<string> Flags => flags;
        public IReadOnlyList<ChoiceRecord> History => history;

        public static KarmaTier TierOf(int karma)
        {
            if (karma <= -60) return KarmaTier.Kara;
            if (karma <= -20) return KarmaTier.KaraEgilimli;
            if (karma < 20) return KarmaTier.Denge;
            if (karma < 60) return KarmaTier.AkEgilimli;
            return KarmaTier.Ak;
        }

        public void AddKarma(int delta) => Karma = Math.Max(MinKarma, Math.Min(MaxKarma, Karma + delta));

        public void SetFlag(string flag) => flags.Add(flag);
        public void ClearFlag(string flag) => flags.Remove(flag);
        public bool HasFlag(string flag) => flags.Contains(flag);

        public int Affinity(string character) => affinity.TryGetValue(character, out int value) ? value : 0;
        public void AddAffinity(string character, int delta) => affinity[character] = Affinity(character) + delta;

        public void Record(ChoiceRecord record) => history.Add(record);
    }

    /// <summary>Run'lar arası kalıcı durum: ölüm sayısı, görülen sonlar, kalıcı bayraklar.</summary>
    public sealed class MetaState
    {
        private readonly HashSet<string> seenEndings = new HashSet<string>();
        private readonly HashSet<string> permanentFlags = new HashSet<string>();

        public int Deaths { get; private set; }
        public IReadOnlyCollection<string> SeenEndings => seenEndings;
        public IReadOnlyCollection<string> PermanentFlags => permanentFlags;

        public void RecordDeath() => Deaths++;
        public void RecordEnding(string endingId) => seenEndings.Add(endingId);
        public bool HasSeenEnding(string endingId) => seenEndings.Contains(endingId);
        public void SetPermanentFlag(string flag) => permanentFlags.Add(flag);
        public bool HasPermanentFlag(string flag) => permanentFlags.Contains(flag);

        /// <summary>Kayıt dosyasından geri yükleme için.</summary>
        public void Restore(int deaths, IEnumerable<string> endings, IEnumerable<string> flags)
        {
            Deaths = deaths;
            seenEndings.Clear();
            permanentFlags.Clear();
            foreach (string e in endings) seenEndings.Add(e);
            foreach (string f in flags) permanentFlags.Add(f);
        }
    }

    /// <summary>Hikâye etkilerinin değiştirebildiği run kaynakları (can, Kut, Joker). RunState bunu uygular.</summary>
    public interface IRunResources
    {
        int Floor { get; }
        int Life { get; }
        int Kut { get; }
        void AddLife(int delta);
        void AddKut(int delta);
        bool TryAddJoker(string jokerId);
        bool GiveDie(string dieId);

        /// <summary>Slot dolu olduğu için eklenemeyen Joker: Kam'a değiştirme sorulana kadar bekler.</summary>
        void QueueJoker(string jokerId);
        bool Heal();
    }

    /// <summary>Şartların okuduğu, etkilerin yazdığı her şey.</summary>
    public sealed class StoryContext
    {
        public StoryContext(StoryState story, MetaState meta, IRunResources run)
        {
            Story = story;
            Meta = meta;
            Run = run;
        }

        public StoryState Story { get; }
        public MetaState Meta { get; }
        public IRunResources Run { get; }
    }
}
