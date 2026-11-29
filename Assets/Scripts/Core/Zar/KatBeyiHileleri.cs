using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Common;

namespace ErlikMasasi.Zar
{
    // Erlik'in dokuz oğlu ve Erlik Han'ın kendisi: her biri bas-kalk kuralını bir yerden büker.

    /// <summary>Kat 1 · Karanlık: her atışta zarlarından biri karanlıkta kalır, değerini göremezsin (arayüz gizler).</summary>
    public sealed class KarasHile : MatchModifier
    {
        public override string Id => "karas";

        public override int[] AfterRoll(Side mover, int[] roll, int expectedCount, bool firstRollOfTurn, DiceMatch match, GameRandom rng)
        {
            if (mover == Side.Kam && roll.Length > 1) match.SetDarkDie(rng.Range(0, roll.Length));
            return roll;
        }
    }

    /// <summary>Kat 2 · Kaba kuvvet: masaya önden başlar.</summary>
    public sealed class MatirHile : MatchModifier
    {
        public const int HeadStart = 300;
        public override string Id => "matir";
        public override void OnMatchStart(DiceMatch match) => match.AddScore(Side.Rakip, HeadStart);
    }

    /// <summary>Kat 3 · Yankı: turunun ilk atışında puansız zarlarından biri, senin son turda ayırdığın en değerli zara dönüşür.</summary>
    public sealed class SingayHile : MatchModifier
    {
        public override string Id => "singay";

        public override int[] AfterRoll(Side mover, int[] roll, int expectedCount, bool firstRollOfTurn, DiceMatch match, GameRandom rng)
        {
            if (mover != Side.Rakip || !firstRollOfTurn) return roll;

            IReadOnlyList<int> echoSource = match.LastKept(Side.Kam);
            int echo = echoSource.Contains(1) ? 1 : echoSource.Contains(5) ? 5 : 0;
            if (echo == 0) return roll;

            int[] result = (int[])roll.Clone();
            int target = Array.FindIndex(result, d => d != FarkleScoring.Joker && d != 1 && d != 5 && result.Count(x => x == d) < 3);
            if (target >= 0) result[target] = echo;
            return result;
        }
    }

    /// <summary>Kat 4 · Ateş: bastığın turda en çok kullandığın yüz bir sonraki turunda yanar, puan yazmaz.</summary>
    public sealed class KomurHile : MatchModifier
    {
        private int burnedFace;

        public override string Id => "komur";
        public int BurnedFace => burnedFace;

        public override void AddBurnedFaces(Side mover, ISet<int> burned)
        {
            if (mover == Side.Kam && burnedFace > 0) burned.Add(burnedFace);
        }

        public override void OnTurnEnd(Side mover, bool banked, IReadOnlyList<int> keptThisTurn)
        {
            if (mover != Side.Kam) return;
            burnedFace = 0;
            if (!banked || keptThisTurn.All(d => d == FarkleScoring.Joker)) return;

            burnedFace = keptThisTurn
                .Where(d => d != FarkleScoring.Joker)
                .GroupBy(d => d)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key == 1 ? 0 : g.Key == 5 ? 1 : 2)
                .First().Key;
        }
    }

    /// <summary>
    /// Kat 5 · Bataklık: turun ilk atışında zarlarından biri balçıkta, 5 zarla atarsın.
    /// İlk zarı ayırınca balçıktaki zar kurtulur ve elindeki zarlara geri döner.
    /// </summary>
    public sealed class BadisHile : MatchModifier
    {
        public override string Id => "badis";
        public override int StartingDice(Side mover, int dice) => mover == Side.Kam ? Math.Min(dice, DiceMatch.DiceCount - 1) : dice;

        public override int DiceAfterKeep(Side mover, int diceLeft, bool firstKeepOfTurn) =>
            mover == Side.Kam && firstKeepOfTurn && diceLeft > 0 ? diceLeft + 1 : diceLeft;
    }

    /// <summary>Kat 6 · Hırsız: maç boyunca bir Joker slotunu mühürler.</summary>
    public sealed class YabasHile : MatchModifier
    {
        public override string Id => "yabas";
        public override int SealedJokerSlots => 1;
    }

    /// <summary>Kat 7 · Demir: ilk iki batışında demir zırhı tur puanını korur, puan kasaya yazılır.</summary>
    public sealed class TemirHile : MatchModifier
    {
        public const int ArmorCharges = 2;
        public override string Id => "temir";
        public int ArmorLeft { get; private set; } = ArmorCharges;
        public bool ArmorIntact => ArmorLeft > 0;

        public override bool SavesFromBust(Side mover, int turnPoints)
        {
            if (mover != Side.Rakip || ArmorLeft <= 0 || turnPoints <= 0) return false;
            ArmorLeft--;
            return true;
        }
    }

    /// <summary>Kat 8 · Kanat: elinde tek zar kalınca da sıcak zar sayılır, 6 zarı yeniden atar.</summary>
    public sealed class UcarHile : MatchModifier
    {
        public override string Id => "ucar";
        public override int HotDiceAtRemaining(Side mover, int current) => mover == Side.Rakip ? Math.Max(current, 1) : current;
    }

    /// <summary>
    /// Kat 9 · Babasının gölgesi: her atışta en kötü zarını (puan yapmayan bir zarını) bir kez yeniden atar.
    /// Ayrıca her tur bir kez, batacağı atışın tamamını yeniden atar.
    /// </summary>
    public sealed class KereyHile : MatchModifier
    {
        private bool rescueUsedThisTurn;
        public override string Id => "kerey";

        public override int[] AfterRoll(Side mover, int[] roll, int expectedCount, bool firstRollOfTurn, DiceMatch match, GameRandom rng)
        {
            if (mover != Side.Rakip) return roll;

            var burned = match.BurnedFaces();
            int[] result = (int[])roll.Clone();

            int worst = Array.FindIndex(result, d => d != FarkleScoring.Joker && d != 1 && d != 5 && result.Count(x => x == d) < 3);
            if (worst >= 0) result[worst] = rng.RollDie();

            if (!rescueUsedThisTurn && !FarkleScoring.HasAnyScore(result, burned))
            {
                rescueUsedThisTurn = true;
                for (int i = 0; i < result.Length; i++) result[i] = rng.RollDie();
            }
            return result;
        }

        public override void OnTurnEnd(Side mover, bool banked, IReadOnlyList<int> keptThisTurn)
        {
            if (mover == Side.Rakip) rescueUsedThisTurn = false;
        }
    }

    /// <summary>
    /// Final · İlk hilebaz: her atışta bir fazla zar atar, en işe yaramazını "ağzında saklar".
    /// Saklanan zar 1 ya da 5 ise sonraki turunun ilk atışına geri koyar. Sunakta verilen saçı saklamayı kapatır.
    /// </summary>
    public sealed class ErlikHile : MatchModifier
    {
        private int heldDie;

        public ErlikHile(bool weakenedBySaci = false) => WeakenedBySaci = weakenedBySaci;

        public bool WeakenedBySaci { get; }
        public int HeldDie => heldDie;
        public override string Id => "erlik";

        public override int ExtraDice(Side mover) => mover == Side.Rakip ? 1 : 0;

        public override int[] AfterRoll(Side mover, int[] roll, int expectedCount, bool firstRollOfTurn, DiceMatch match, GameRandom rng)
        {
            if (mover != Side.Rakip || roll.Length != expectedCount + 1) return roll;

            var burned = match.BurnedFaces();
            int dropIndex = 0;
            int bestScore = -1;
            for (int i = 0; i < roll.Length; i++)
            {
                int[] candidate = roll.Where((_, k) => k != i).ToArray();
                int score = FarkleScoring.BestScore(candidate, burned);
                if (score > bestScore)
                {
                    bestScore = score;
                    dropIndex = i;
                }
            }

            int[] kept = roll.Where((_, k) => k != dropIndex).ToArray();

            if (!WeakenedBySaci && firstRollOfTurn && (heldDie == 1 || heldDie == 5))
            {
                int replace = Array.FindIndex(kept, d => d != FarkleScoring.Joker && d != 1 && d != 5 && kept.Count(x => x == d) < 3);
                if (replace >= 0) kept[replace] = heldDie;
            }

            heldDie = WeakenedBySaci ? 0 : roll[dropIndex];
            return kept;
        }
    }

    public static class KatBeyiHileleri
    {
        /// <summary>Kat numarasına (1-9) göre kat beyinin hilesini, 10 için Erlik'inkini üretir.</summary>
        public static MatchModifier ForFloor(int floor, bool saciGiven = false)
        {
            switch (floor)
            {
                case 1: return new KarasHile();
                case 2: return new MatirHile();
                case 3: return new SingayHile();
                case 4: return new KomurHile();
                case 5: return new BadisHile();
                case 6: return new YabasHile();
                case 7: return new TemirHile();
                case 8: return new UcarHile();
                case 9: return new KereyHile();
                case 10: return new ErlikHile(saciGiven);
                default: throw new ArgumentOutOfRangeException(nameof(floor), floor, "Kat 1-9 ya da 10 (Erlik) olmalı");
            }
        }

        /// <summary>Masa hedef puanı: katla birlikte yükselir.</summary>
        public static int TargetForFloor(int floor, bool boss) => 2000 + (floor - 1) * 250 + (boss ? 1000 : 0);
    }
}
