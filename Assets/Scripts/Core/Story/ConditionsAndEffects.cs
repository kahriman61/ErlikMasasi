using System.Collections.Generic;
using System.Linq;

namespace ErlikMasasi.Story
{
    /// <summary>Bir seçeneğin, sonun ya da olayın açılma şartı.</summary>
    public abstract class Condition
    {
        public abstract bool Evaluate(StoryContext context);

        /// <summary>Kilitli seçeneğin yanında gösterilecek ipucu ("Ak ≥ 20" gibi).</summary>
        public abstract string Hint { get; }

        public static Condition KarmaAtLeast(int value) => new KarmaCondition(value, true);
        public static Condition KarmaAtMost(int value) => new KarmaCondition(value, false);
        public static Condition Flag(string flag) => new FlagCondition(flag, true);
        public static Condition NotFlag(string flag) => new FlagCondition(flag, false);
        public static Condition AffinityAtLeast(string character, int value) => new AffinityCondition(character, value);
        public static Condition DeathsAtLeast(int value) => new DeathsCondition(value);
        public static Condition All(params Condition[] conditions) => new AllCondition(conditions);
        public static Condition KutAtLeast(int value) => new KutCondition(value);

        /// <summary>Aynı şart, arayüzde gösterilecek ipucu değiştirilmiş.</summary>
        public static Condition Hinted(Condition inner, string hint) => new HintedCondition(inner, hint);
    }

    public sealed class KutCondition : Condition
    {
        private readonly int value;
        public KutCondition(int value) => this.value = value;
        public override bool Evaluate(StoryContext context) => context.Run != null && context.Run.Kut >= value;
        public override string Hint => $"{value} Kut gerek";
    }

    public sealed class HintedCondition : Condition
    {
        private readonly Condition inner;
        private readonly string hint;

        public HintedCondition(Condition inner, string hint)
        {
            this.inner = inner;
            this.hint = hint;
        }

        public override bool Evaluate(StoryContext context) => inner.Evaluate(context);
        public override string Hint => hint;
    }

    public sealed class KarmaCondition : Condition
    {
        private readonly int value;
        private readonly bool atLeast;

        public KarmaCondition(int value, bool atLeast)
        {
            this.value = value;
            this.atLeast = atLeast;
        }

        public override bool Evaluate(StoryContext context) => atLeast ? context.Story.Karma >= value : context.Story.Karma <= value;

        public override string Hint => atLeast
            ? (value > 0 ? $"Ak en az {value}" : $"karma en az {value}")
            : (value <= 0 ? $"Kara, karma en çok {value}" : $"karma en çok {value}");
    }

    public sealed class FlagCondition : Condition
    {
        private readonly string flag;
        private readonly bool required;

        public FlagCondition(string flag, bool required)
        {
            this.flag = flag;
            this.required = required;
        }

        public override bool Evaluate(StoryContext context) => context.Story.HasFlag(flag) == required;
        public override string Hint => required ? "bir şey eksik" : "artık olmaz";
    }

    public sealed class AffinityCondition : Condition
    {
        private readonly string character;
        private readonly int value;

        public AffinityCondition(string character, int value)
        {
            this.character = character;
            this.value = value;
        }

        public override bool Evaluate(StoryContext context) => context.Story.Affinity(character) >= value;
        public override string Hint => $"{character} yakınlığı en az {value}";
    }

    public sealed class DeathsCondition : Condition
    {
        private readonly int value;

        public DeathsCondition(int value) => this.value = value;

        public override bool Evaluate(StoryContext context) => context.Meta.Deaths >= value;
        public override string Hint => $"{value} ölüm";
    }

    public sealed class AllCondition : Condition
    {
        private readonly Condition[] conditions;

        public AllCondition(Condition[] conditions) => this.conditions = conditions;

        public override bool Evaluate(StoryContext context) => conditions.All(c => c.Evaluate(context));
        public override string Hint => string.Join(" + ", conditions.Select(c => c.Hint));
    }

    /// <summary>Bir seçimin sonucu: karma, bayrak, yakınlık, Kut, can, Joker.</summary>
    public abstract class Effect
    {
        public abstract void Apply(StoryContext context);
        public abstract string Describe();

        public static Effect Karma(int delta) => new KarmaEffect(delta);
        public static Effect SetFlag(string flag) => new FlagEffect(flag);
        public static Effect Affinity(string character, int delta) => new AffinityEffect(character, delta);
        public static Effect Kut(int delta) => new KutEffect(delta);
        public static Effect Life(int delta) => new LifeEffect(delta);
        public static Effect Joker(string jokerId) => new JokerEffect(jokerId);
        public static Effect MetaFlag(string flag) => new MetaFlagEffect(flag);

        /// <summary>Kam'ın setindeki en ucuz zarın yerine bu zar geçer (lanetli Kormos zarı da olabilir).</summary>
        public static Effect Die(string dieId) => new DieEffect(dieId);

        /// <summary>Bir can yenilenir (başlangıç canını aşmaz).</summary>
        public static Effect Heal() => new HealEffect();
    }

    public sealed class KarmaEffect : Effect
    {
        public KarmaEffect(int delta) => Delta = delta;
        public int Delta { get; }
        public override void Apply(StoryContext context) => context.Story.AddKarma(Delta);
        public override string Describe() => $"karma {(Delta >= 0 ? "+" : "-")}{System.Math.Abs(Delta)}";
    }

    public sealed class FlagEffect : Effect
    {
        private readonly string flag;
        public FlagEffect(string flag) => this.flag = flag;
        public override void Apply(StoryContext context) => context.Story.SetFlag(flag);
        public override string Describe() => flag;
    }

    public sealed class AffinityEffect : Effect
    {
        private readonly string character;
        private readonly int delta;

        public AffinityEffect(string character, int delta)
        {
            this.character = character;
            this.delta = delta;
        }

        public override void Apply(StoryContext context) => context.Story.AddAffinity(character, delta);
        public override string Describe() => $"{character} {(delta >= 0 ? "+" : "-")}{System.Math.Abs(delta)}";
    }

    public sealed class KutEffect : Effect
    {
        private readonly int delta;
        public KutEffect(int delta) => this.delta = delta;
        public override void Apply(StoryContext context) => context.Run?.AddKut(delta);
        public override string Describe() => $"Kut {(delta >= 0 ? "+" : "-")}{System.Math.Abs(delta)}";
    }

    public sealed class LifeEffect : Effect
    {
        private readonly int delta;
        public LifeEffect(int delta) => this.delta = delta;
        public override void Apply(StoryContext context) => context.Run?.AddLife(delta);
        public override string Describe() => $"can {(delta >= 0 ? "+" : "-")}{System.Math.Abs(delta)}";
    }

    public sealed class JokerEffect : Effect
    {
        private readonly string jokerId;
        public JokerEffect(string jokerId) => this.jokerId = jokerId;
        public override void Apply(StoryContext context)
        {
            // Slot doluysa Joker kaybolmaz: arayüz Kam'a hangisini bırakacağını sorar.
            if (context.Run != null && !context.Run.TryAddJoker(jokerId)) context.Run.QueueJoker(jokerId);
        }
        public override string Describe() => $"Joker {jokerId}";
    }

    public sealed class MetaFlagEffect : Effect
    {
        private readonly string flag;
        public MetaFlagEffect(string flag) => this.flag = flag;
        public override void Apply(StoryContext context) => context.Meta.SetPermanentFlag(flag);
        public override string Describe() => $"kalıcı: {flag}";
    }

    public sealed class DieEffect : Effect
    {
        private readonly string dieId;
        public DieEffect(string dieId) => this.dieId = dieId;
        public override void Apply(StoryContext context) => context.Run?.GiveDie(dieId);
        public override string Describe() => $"zar {dieId}";
    }

    public sealed class HealEffect : Effect
    {
        public override void Apply(StoryContext context) => context.Run?.Heal();
        public override string Describe() => "can yenilenir";
    }

    public static class EffectExtensions
    {
        public static void ApplyAll(this IEnumerable<Effect> effects, StoryContext context)
        {
            foreach (Effect effect in effects) effect.Apply(context);
        }
    }
}
