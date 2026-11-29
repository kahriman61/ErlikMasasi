using System.Collections.Generic;
using ErlikMasasi.Common;

namespace ErlikMasasi.Zar
{
    public enum Side
    {
        Kam = 0,
        Rakip = 1,
    }

    public static class SideExtensions
    {
        public static Side Opponent(this Side side) => side == Side.Kam ? Side.Rakip : Side.Kam;
    }

    /// <summary>
    /// Masadaki kuralları büken etki: kat beylerinin hileleri, ileride oyuncunun Jokerleri.
    /// Maç motoru bu kancalar dışında hiçbir hileden haberdar değildir.
    /// </summary>
    public abstract class MatchModifier
    {
        public abstract string Id { get; }

        /// <summary>Maç başında (önden başlama puanı gibi).</summary>
        public virtual void OnMatchStart(DiceMatch match) { }

        /// <summary>Turun başında atılacak zar sayısı.</summary>
        public virtual int StartingDice(Side mover, int dice) => dice;

        /// <summary>Zar ayrıldıktan sonra elde kalan zar sayısı (sıcak zar kontrolünden önce).</summary>
        public virtual int DiceAfterKeep(Side mover, int diceLeft, bool firstKeepOfTurn) => diceLeft;

        /// <summary>Her atışta fazladan atılan zar (atış sonrası biri düşürülmeli).</summary>
        public virtual int ExtraDice(Side mover) => 0;

        /// <summary>Atış sonrası zarları değiştir. Dönen dizinin uzunluğu <paramref name="expectedCount"/> olmalı.</summary>
        public virtual int[] AfterRoll(Side mover, int[] roll, int expectedCount, bool firstRollOfTurn, DiceMatch match, GameRandom rng) => roll;

        /// <summary>Bu tur puan yazmayan yüzler.</summary>
        public virtual void AddBurnedFaces(Side mover, ISet<int> burned) { }

        /// <summary>Bu kadar zar kalınca (ya da daha az) sıcak zar sayılır ve 6 zar yeniden atılır. Varsayılan 0.</summary>
        public virtual int HotDiceAtRemaining(Side mover, int current) => current;

        /// <summary>Batınca çağrılır. true dönerse tur puanı kaybolmaz, kasaya yazılır.</summary>
        public virtual bool SavesFromBust(Side mover, int turnPoints) => false;

        /// <summary>Kenara ayrılan zarların puanı (ayrılan değerler ve normal puanı verilir).</summary>
        public virtual int KeepPoints(Side mover, IReadOnlyList<int> values, int points) => points;

        /// <summary>Sıcak zar yapılınca tur puanına eklenen bonus.</summary>
        public virtual int HotDiceBonus(Side mover) => 0;

        /// <summary>Kasaya yazılacak tur puanı (basarken).</summary>
        public virtual int BankPoints(Side mover, int turnPoints) => turnPoints;

        /// <summary>Batınca tur puanının yine de kasaya yazılan kısmı (kısmi kurtarma).</summary>
        public virtual int BustSalvage(Side mover, int turnPoints) => 0;

        /// <summary>Tur bitince: kasaya yazıldı mı ve bu tur kenara ayrılan zarlar.</summary>
        public virtual void OnTurnEnd(Side mover, bool banked, IReadOnlyList<int> keptThisTurn) { }

        /// <summary>Maç boyunca mühürlenen Joker slotu sayısı.</summary>
        public virtual int SealedJokerSlots => 0;
    }
}
