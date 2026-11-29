using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Map;
using ErlikMasasi.Story;
using ErlikMasasi.Zar;

namespace ErlikMasasi.Run
{
    /// <summary>
    /// Bir run'ın (kıl köprüden Erlik'in sarayına inişin) tüm durumu.
    /// Kat 1-9 kat beyleri, kat 10 Erlik'in sarayı.
    /// </summary>
    public sealed class RunState : IRunResources
    {
        public const int StartingLife = 3;
        public const int JokerSlotCount = 2;
        public const int LastFloor = 9;
        public const int PalaceFloor = 10;

        private readonly List<string> jokers = new List<string>();

        private RunState(int seed, MetaState meta, MapConfig mapConfig)
        {
            Seed = seed;
            Meta = meta;
            MapConfig = mapConfig ?? MapConfig.Default;
            Story = new StoryState();
            Context = new StoryContext(Story, Meta, this);
            Life = StartingLife;
        }

        public int Seed { get; }
        public MetaState Meta { get; }
        public StoryState Story { get; }
        public StoryContext Context { get; }
        public MapConfig MapConfig { get; }

        public int Floor { get; private set; }
        public int Life { get; private set; }
        public int Kut { get; private set; }
        public IReadOnlyList<string> Jokers => jokers;
        public FloorMap Map { get; private set; }
        public MapNavigator Navigator { get; private set; }

        /// <summary>Bu katın sunağında saçı verildi mi (kat beyinin hilesi zayıflar).</summary>
        public bool SaciGiven { get; private set; }

        public bool IsDead => Life <= 0;
        public bool InPalace => Floor == PalaceFloor;

        public static RunState Start(int seed, MetaState meta, MapConfig mapConfig = null)
        {
            var run = new RunState(seed, meta ?? new MetaState(), mapConfig);
            run.EnterFloor(1);
            return run;
        }

        /// <summary>Kata girerken harita o anki karma kademesine göre üretilir.</summary>
        public void EnterFloor(int floor)
        {
            if (floor < 1 || floor > PalaceFloor) throw new ArgumentOutOfRangeException(nameof(floor));
            Floor = floor;
            SaciGiven = false;
            if (floor == PalaceFloor)
            {
                Map = null;
                Navigator = null;
                return;
            }
            Map = MapGenerator.Generate(Seed, floor, Story.Tier, MapConfig);
            Navigator = new MapNavigator(Map);
        }

        /// <summary>Kat beyi yenildi: kıl köprüden bir kat aşağı.</summary>
        public void DescendAfterBoss()
        {
            if (Navigator == null || !Navigator.AtBoss) throw new InvalidOperationException("Önce kat beyinin masasına oturulmalı");
            EnterFloor(Floor + 1);
        }

        public void GiveSaci(int kutCost)
        {
            if (Kut < kutCost) throw new InvalidOperationException("Saçı için yeterli Kut yok");
            Kut -= kutCost;
            SaciGiven = true;
        }

        public void AddLife(int delta) => Life = Math.Max(0, Life + delta);
        public void AddKut(int delta) => Kut = Math.Max(0, Kut + delta);

        /// <summary>Ocakta dinlenme: bir can yenilenir, başlangıç canını aşmaz.</summary>
        public bool Rest()
        {
            if (Life >= StartingLife) return false;
            Life++;
            return true;
        }

        // ---------------------------------------------------------------- Zar seti

        private readonly List<string> dice = Enumerable.Repeat(ZarKatalogu.Kemik.Id, DiceMatch.DiceCount).ToList();

        /// <summary>Kam'ın 6 zarlık seti (katalog kimlikleri). Run 6 Kemik Zar ile başlar.</summary>
        public IReadOnlyList<string> Dice => dice;

        public DieDef[] DiceSet() => ZarKatalogu.Set(dice.ToArray());

        /// <summary>Setteki bir zarı değiştirir; set kurallarını bozacaksa reddeder.</summary>
        public bool ReplaceDie(int index, string dieId)
        {
            if (index < 0 || index >= dice.Count) return false;
            var trial = new List<string>(dice) { [index] = dieId };
            if (!ZarKatalogu.IsValidSet(ZarKatalogu.Set(trial.ToArray()))) return false;
            dice[index] = dieId;
            return true;
        }

        // ---------------------------------------------------------------- Masalar

        /// <summary>Run bitti mi: Erlik yenildi.</summary>
        public bool Won { get; private set; }

        /// <summary>
        /// Bir masanın sonucunu run'a işler. Kazanınca Kut, kat beyi yenildiyse bir kat aşağı (saraydaysa run kazanılır).
        /// Kaybedince bir can gider; kat beyine kaybeden aynı masaya yeniden oturur.
        /// </summary>
        public TableResult ResolveTable(TableSetup table, bool won)
        {
            if (!won)
            {
                AddLife(-1);
                return IsDead ? TableResult.Died : TableResult.LostLife;
            }

            AddKut(table.RewardKut);
            if (table.Kind == TableKind.Erlik)
            {
                Won = true;
                return TableResult.RunWon;
            }
            if (table.Kind == TableKind.KatBeyi)
            {
                DescendAfterBoss();
                return TableResult.Descended;
            }
            return TableResult.Won;
        }

        public bool TryAddJoker(string jokerId)
        {
            if (jokers.Count >= JokerSlotCount) return false;
            jokers.Add(jokerId);
            return true;
        }

        public bool RemoveJoker(string jokerId) => jokers.Remove(jokerId);

        /// <summary>Erlik ruhu geri alır: ölüm sayısı kalıcı olarak artar, yeni run köprü başından başlar.</summary>
        public RunState DieAndRestart(int newSeed)
        {
            Meta.RecordDeath();
            return Start(newSeed, Meta, MapConfig);
        }

        public override string ToString() =>
            $"Kat {Floor} · can {Life} · Kut {Kut} · karma {Story.Karma} ({Story.Tier}) · Joker [{string.Join(", ", jokers)}]";
    }
}
