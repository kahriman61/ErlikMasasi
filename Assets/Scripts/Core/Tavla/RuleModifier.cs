using System.Collections.Generic;
using ErlikMasasi.Common;

namespace ErlikMasasi.Tavla
{
    /// <summary>Atılan zarlardan seçilebilecek bir kullanım şekli (Erlik ve Şıngay gibi zar hilelerinde birden çok olur).</summary>
    public sealed class RollOption
    {
        public RollOption(DiceRoll roll, int heldDie = 0, string note = null)
        {
            Roll = roll;
            HeldDie = heldDie;
            Note = note;
        }

        public DiceRoll Roll { get; }

        /// <summary>Sonraki tura saklanan zar (0 = yok). Erlik Han'ın "ağzında sakladığı" zar.</summary>
        public int HeldDie { get; }

        public string Note { get; }

        public override string ToString() => HeldDie > 0 ? $"{Roll} (saklı {HeldDie})" : Roll.ToString();
    }

    /// <summary>
    /// Masadaki kuralları büken etki: kat beylerinin hileleri ve ileride oyuncunun Jokerleri.
    /// Tavla motoru bu kancalar dışında hiçbir hileden haberdar değildir.
    /// </summary>
    public abstract class RuleModifier
    {
        public abstract string Id { get; }

        /// <summary>Maç başında tahtayı hazırla (fazladan pul, bataklık, zırh...).</summary>
        public virtual void OnSetup(BoardState board, GameRandom rng) { }

        /// <summary>Zar atıldıktan hemen sonra tek bir atışı değiştir (yeniden atma gibi).</summary>
        public virtual DiceRoll ModifyRoll(Side mover, DiceRoll roll, GameRandom rng, MatchState match) => roll;

        /// <summary>Atıştan seçilebilecek kullanım şekillerini genişlet.</summary>
        public virtual List<RollOption> ExpandOptions(Side mover, List<RollOption> options, GameRandom rng, MatchState match) => options;

        public virtual void OnRollChosen(Side mover, RollOption option) { }

        /// <summary>Tur bittikten sonra tahtayı güncelle (yanan haneler gibi).</summary>
        public virtual void OnTurnEnd(Side mover, BoardState before, BoardState after, GameRandom rng) { }

        /// <summary>Maç boyunca mühürlenen Joker slotu sayısı (Yabaş Han).</summary>
        public virtual int SealedJokerSlots => 0;
    }
}
