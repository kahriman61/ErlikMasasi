using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Common;

namespace ErlikMasasi.Tavla
{
    // Erlik'in dokuz oğlu ve Erlik Han'ın kendisi: her biri tavla kuralını bir yerden büker.
    // Hileler yalnızca masadaki rakip (kat beyi) lehine çalışır.

    /// <summary>Kat 1 · Karanlık: tahtanın bazı hanelerinde Kam kendi pullarını göremez (arayüzde gizlenir).</summary>
    public sealed class KarasHile : RuleModifier
    {
        public const int DarkPointCount = 4;
        public override string Id => "karas";

        public override void OnSetup(BoardState board, GameRandom rng)
        {
            foreach (int p in PickDistinct(rng, 1, BoardState.PointCount, DarkPointCount)) board.Dark[p] = true;
        }

        internal static IEnumerable<int> PickDistinct(GameRandom rng, int min, int max, int count)
        {
            var pool = Enumerable.Range(min, max - min + 1).ToList();
            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                int index = rng.Range(0, pool.Count);
                yield return pool[index];
                pool.RemoveAt(index);
            }
        }
    }

    /// <summary>Kat 2 · Kaba kuvvet: oyuna fazladan bir pulla başlar.</summary>
    public sealed class MatirHile : RuleModifier
    {
        public override string Id => "matir";
        public override void OnSetup(BoardState board, GameRandom rng) => board.Place(Side.Rakip, 6, 1);
    }

    /// <summary>Kat 3 · Yankı: Kam'ın bir önceki atışındaki zarlardan birini kendi zarının yerine kullanabilir.</summary>
    public sealed class SingayHile : RuleModifier
    {
        public override string Id => "singay";

        public override List<RollOption> ExpandOptions(Side mover, List<RollOption> options, GameRandom rng, MatchState match)
        {
            DiceRoll? echo = match.LastRoll(Side.Kam);
            if (mover != Side.Rakip || echo == null) return options;

            var expanded = new List<RollOption>(options);
            foreach (RollOption option in options)
            {
                foreach (int echoDie in new[] { echo.Value.A, echo.Value.B }.Distinct())
                {
                    TryAdd(expanded, new DiceRoll(echoDie, option.Roll.B), $"yankı {echoDie}");
                    TryAdd(expanded, new DiceRoll(option.Roll.A, echoDie), $"yankı {echoDie}");
                }
            }
            return expanded;
        }

        private static void TryAdd(List<RollOption> list, DiceRoll roll, string note)
        {
            if (list.All(o => !o.Roll.Equals(roll))) list.Add(new RollOption(roll, 0, note));
        }
    }

    /// <summary>Kat 4 · Ateş: Kam'ın boşalttığı haneler 2 Kam turu boyunca yanar, oraya pul konamaz.</summary>
    public sealed class KomurHile : RuleModifier
    {
        public const int BurnDuration = 2;
        public override string Id => "komur";

        public override void OnTurnEnd(Side mover, BoardState before, BoardState after, GameRandom rng)
        {
            if (mover != Side.Kam) return;
            for (int p = 1; p <= BoardState.PointCount; p++)
            {
                if (after.BurnTurns[p] > 0) after.BurnTurns[p]--;
            }
            for (int p = 1; p <= BoardState.PointCount; p++)
            {
                if (before.Count(Side.Kam, p) > 0 && after.Count(Side.Kam, p) == 0) after.BurnTurns[p] = BurnDuration;
            }
        }
    }

    /// <summary>Kat 5 · Bataklık: dış alandaki bazı hanelerden çıkan Kam pulları 1 eksik hareket eder.</summary>
    public sealed class BadisHile : RuleModifier
    {
        public const int SwampCount = 3;
        public override string Id => "badis";

        public override void OnSetup(BoardState board, GameRandom rng)
        {
            foreach (int p in KarasHile.PickDistinct(rng, 7, 18, SwampCount)) board.Swamp[p] = true;
        }
    }

    /// <summary>Kat 6 · Hırsız: maç boyunca Kam'ın bir Joker slotunu mühürler.</summary>
    public sealed class YabasHile : RuleModifier
    {
        public override string Id => "yabas";
        public override int SealedJokerSlots => 1;
    }

    /// <summary>Kat 7 · Demir: Kam'ın ilk vuruşu demir zırha çarpar; rakip pulu yerinde kalır, Kam'ın zarı boşa gider.</summary>
    public sealed class TemirHile : RuleModifier
    {
        public override string Id => "temir";
        public override void OnSetup(BoardState board, GameRandom rng) => board.RakipShield = 1;
    }

    /// <summary>Kat 8 · Kanat: rakip pulu kapalı haneye denk gelirse ötesindeki ilk açık haneye atlar.</summary>
    public sealed class UcarHile : RuleModifier
    {
        public override string Id => "ucar";
        public override void OnSetup(BoardState board, GameRandom rng) => board.RakipLeapsGates = true;
    }

    /// <summary>Kat 9 · Babasının gölgesi: her tur küçük zarını bir kez yeniden atar, büyük geleni tutar.</summary>
    public sealed class KereyHile : RuleModifier
    {
        public override string Id => "kerey";

        public override DiceRoll ModifyRoll(Side mover, DiceRoll roll, GameRandom rng, MatchState match)
        {
            if (mover != Side.Rakip || roll.IsDouble) return roll;
            int reroll = rng.RollDie();
            return reroll > roll.Low ? new DiceRoll(roll.High, reroll) : roll;
        }
    }

    /// <summary>
    /// Final · İlk hilebaz: üç zar atar, en iyi ikisini kullanır, kalanlardan birini "ağzında saklayıp" sonraki tura taşır.
    /// Sunakta verilen saçı, saklama hakkını bu maç için kapatır.
    /// </summary>
    public sealed class ErlikHile : RuleModifier
    {
        private int heldDie;

        public ErlikHile(bool weakenedBySaci = false)
        {
            WeakenedBySaci = weakenedBySaci;
        }

        public bool WeakenedBySaci { get; }
        public int HeldDie => heldDie;
        public override string Id => "erlik";

        public override List<RollOption> ExpandOptions(Side mover, List<RollOption> options, GameRandom rng, MatchState match)
        {
            if (mover != Side.Rakip) return options;

            DiceRoll rolled = options[0].Roll;
            var pool = new List<int> { rolled.A, rolled.B, rng.RollDie() };
            if (heldDie > 0) pool.Add(heldDie);

            var result = new List<RollOption>();
            for (int i = 0; i < pool.Count; i++)
            {
                for (int j = i + 1; j < pool.Count; j++)
                {
                    var roll = new DiceRoll(pool[i], pool[j]);
                    int held = 0;
                    if (!WeakenedBySaci)
                    {
                        held = pool.Where((_, k) => k != i && k != j).DefaultIfEmpty(0).Max();
                    }
                    if (result.All(o => !o.Roll.Equals(roll) || o.HeldDie != held)) result.Add(new RollOption(roll, held, "Erlik'in zarı"));
                }
            }
            return result;
        }

        public override void OnRollChosen(Side mover, RollOption option)
        {
            if (mover == Side.Rakip) heldDie = option.HeldDie;
        }
    }

    public static class KatBeyiHileleri
    {
        /// <summary>Kat numarasına (1-9) göre kat beyinin hilesini, 10 için Erlik'inkini üretir.</summary>
        public static RuleModifier ForFloor(int floor, bool saciGiven = false)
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
    }
}
