using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Common;

namespace ErlikMasasi.Zar
{
    public enum JokerKind
    {
        Iye,
        Tamga,
    }

    /// <summary>
    /// Kam'ın yanındaki iyeler ve tamgalar. Her biri masada bir kuralı büker; yalnızca Kam'ın turlarında çalışır.
    /// Seviye 1 ya da 2 (Ocakta güçlendirilir).
    /// </summary>
    public sealed class JokerDef
    {
        private readonly Func<int, string> describe;
        private readonly Func<JokerDef, int, JokerModifier> create;

        public JokerDef(string id, string name, JokerKind kind, int price, Func<int, string> describe, Func<JokerDef, int, JokerModifier> create, bool forSale = true)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Price = price;
            ForSale = forSale;
            this.describe = describe;
            this.create = create;
        }

        public string Id { get; }
        public string Name { get; }
        public JokerKind Kind { get; }
        public int Price { get; }

        /// <summary>Tezgâhta satılır ya da Zorlu Masa ödülü olur (Erlik'in Zarı yalnızca pazarlıkla gelir).</summary>
        public bool ForSale { get; }

        public string Describe(int level) => describe(Math.Max(1, Math.Min(Jokerler.MaxLevel, level)));
        public JokerModifier Create(int level) => create(this, Math.Max(1, Math.Min(Jokerler.MaxLevel, level)));
        public override string ToString() => Name;
    }

    /// <summary>Masadaki Joker etkisi. Tetiklendiğinde arayüzün göstereceği kısa bir not bırakır.</summary>
    public abstract class JokerModifier : MatchModifier
    {
        private readonly List<string> notices = new List<string>();

        protected JokerModifier(JokerDef def, int level)
        {
            Def = def;
            Level = level;
        }

        public JokerDef Def { get; }
        public int Level { get; }
        public override string Id => Def.Id;

        protected void Notice(string text) => notices.Add(text);

        /// <summary>Son okumadan beri biriken tetiklenme notları.</summary>
        public List<string> TakeNotices()
        {
            var copy = new List<string>(notices);
            notices.Clear();
            return copy;
        }

        protected static int RoundTen(double value) => (int)(Math.Round(value / 10.0) * 10);
    }

    public static class Jokerler
    {
        public const int MaxLevel = 2;
        public const string ErlikZari = "erlik_zari";

        public static readonly IReadOnlyList<JokerDef> All = new[]
        {
            new JokerDef("ocak_iyesi", "Ocak İyesi", JokerKind.Iye, 90,
                l => $"Batınca tur puanının %{25 * l}'i yine de kasaya yazılır.",
                (d, l) => new OcakIyesi(d, l)),
            new JokerDef("su_iyesi", "Su İyesi", JokerKind.Iye, 80,
                l => $"Ayırdığın her 5 için +{25 * l} puan.",
                (d, l) => new SuIyesi(d, l)),
            new JokerDef("ates_iyesi", "Ateş İyesi", JokerKind.Iye, 110,
                l => $"Üçlü ya da daha büyük set ayırınca puanı %{25 * l} artar.",
                (d, l) => new AtesIyesi(d, l)),
            new JokerDef("yer_iyesi", "Yer İyesi", JokerKind.Iye, 130,
                l => l == 1 ? "Elinde 1 zar kalınca da sıcak zar sayılır." : "Elinde 2 zar kalınca da sıcak zar sayılır.",
                (d, l) => new YerIyesi(d, l)),
            new JokerDef("ay_tamgasi", "Ay Tamgası", JokerKind.Tamga, 90,
                l => $"1000 ya da daha fazla puanlık bir turu basınca +{150 * l}.",
                (d, l) => new AyTamgasi(d, l)),
            new JokerDef("boru_tamgasi", "Börü Tamgası", JokerKind.Tamga, 100,
                l => $"Her sıcak zarda tur puanına +{200 * l}.",
                (d, l) => new BoruTamgasi(d, l)),
            new JokerDef("kok_tamga", "Kök Tamga", JokerKind.Tamga, 70,
                l => $"Her masaya {200 * l} puan önde başlarsın.",
                (d, l) => new KokTamga(d, l)),
            new JokerDef(ErlikZari, "Erlik'in Zarı", JokerKind.Tamga, 0,
                l => l == 1 ? "Batacağın atış her tur bir kez yeniden atılır." : "Batacağın atış her tur iki kez yeniden atılır.",
                (d, l) => new ErlikZariJoker(d, l), forSale: false),
        };

        public static JokerDef ById(string id) =>
            All.FirstOrDefault(j => j.Id == id) ?? throw new ArgumentException($"Bilinmeyen Joker: {id}", nameof(id));

        public static bool Exists(string id) => All.Any(j => j.Id == id);

        public static IEnumerable<JokerDef> ForSale => All.Where(j => j.ForSale);
    }

    // ---------------------------------------------------------------- İyeler

    /// <summary>Ocak iyesi: batışta tur puanının bir kısmını ateşten çekip kurtarır.</summary>
    public sealed class OcakIyesi : JokerModifier
    {
        public OcakIyesi(JokerDef def, int level) : base(def, level) { }

        public override int BustSalvage(Side mover, int turnPoints)
        {
            if (mover != Side.Kam || turnPoints <= 0) return 0;
            int saved = RoundTen(turnPoints * 0.25 * Level);
            if (saved > 0) Notice($"{Def.Name} {saved} puanı ateşten çekti");
            return saved;
        }
    }

    public sealed class SuIyesi : JokerModifier
    {
        public SuIyesi(JokerDef def, int level) : base(def, level) { }

        public override int KeepPoints(Side mover, IReadOnlyList<int> values, int points)
        {
            if (mover != Side.Kam) return points;
            int fives = values.Count(v => v == 5);
            if (fives == 0) return points;
            int bonus = fives * 25 * Level;
            Notice($"{Def.Name} +{bonus}");
            return points + bonus;
        }
    }

    public sealed class AtesIyesi : JokerModifier
    {
        public AtesIyesi(JokerDef def, int level) : base(def, level) { }

        public override int KeepPoints(Side mover, IReadOnlyList<int> values, int points)
        {
            if (mover != Side.Kam) return points;
            int jokers = values.Count(v => v == FarkleScoring.Joker);
            bool hasSet = values.Where(v => v != FarkleScoring.Joker).GroupBy(v => v).Any(g => g.Count() + jokers >= 3);
            if (!hasSet) return points;
            int bonus = RoundTen(points * 0.25 * Level);
            Notice($"{Def.Name} +{bonus}");
            return points + bonus;
        }
    }

    public sealed class YerIyesi : JokerModifier
    {
        public YerIyesi(JokerDef def, int level) : base(def, level) { }

        public override int HotDiceAtRemaining(Side mover, int current) => mover == Side.Kam ? Math.Max(current, Level) : current;
    }

    // ---------------------------------------------------------------- Tamgalar

    public sealed class AyTamgasi : JokerModifier
    {
        public AyTamgasi(JokerDef def, int level) : base(def, level) { }

        public override int BankPoints(Side mover, int turnPoints)
        {
            if (mover != Side.Kam || turnPoints < 1000) return turnPoints;
            int bonus = 150 * Level;
            Notice($"{Def.Name} +{bonus}");
            return turnPoints + bonus;
        }
    }

    public sealed class BoruTamgasi : JokerModifier
    {
        public BoruTamgasi(JokerDef def, int level) : base(def, level) { }

        public override int HotDiceBonus(Side mover)
        {
            if (mover != Side.Kam) return 0;
            int bonus = 200 * Level;
            Notice($"{Def.Name} +{bonus}");
            return bonus;
        }
    }

    public sealed class KokTamga : JokerModifier
    {
        public KokTamga(JokerDef def, int level) : base(def, level) { }

        public override void OnMatchStart(DiceMatch match)
        {
            int bonus = 200 * Level;
            match.AddScore(Side.Kam, bonus);
            Notice($"{Def.Name}: {bonus} puan önde başladın");
        }
    }

    /// <summary>Erlik'in kızlarının armağanı: batacağın atışı yeniden attırır.</summary>
    public sealed class ErlikZariJoker : JokerModifier
    {
        private int usedThisTurn;

        public ErlikZariJoker(JokerDef def, int level) : base(def, level) { }

        public override int[] AfterRoll(Side mover, int[] roll, int expectedCount, bool firstRollOfTurn, DiceMatch match, GameRandom rng)
        {
            if (mover != Side.Kam) return roll;
            int[] result = roll;
            var burned = match.BurnedFaces();
            while (usedThisTurn < Level && !FarkleScoring.HasAnyScore(result, burned))
            {
                usedThisTurn++;
                result = result.Select(_ => rng.RollDie()).ToArray();
                Notice($"{Def.Name} batışı geri çevirdi");
            }
            return result;
        }

        public override void OnTurnEnd(Side mover, bool banked, IReadOnlyList<int> keptThisTurn)
        {
            if (mover == Side.Kam) usedThisTurn = 0;
        }
    }
}
