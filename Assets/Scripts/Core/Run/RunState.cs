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

        /// <summary>Olay armağanı (ya da laneti): zar setindeki en ucuz zarın yerine geçer.</summary>
        public bool GiveDie(string dieId)
        {
            DieDef[] set = DiceSet();
            foreach (int i in Enumerable.Range(0, set.Length).OrderBy(i => set[i].Price).ThenBy(i => i))
            {
                if (ReplaceDie(i, dieId)) return true;
            }
            return false;
        }

        public bool Heal() => Rest();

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
                // Kıl köprüden inerken nefeslenir: bir can yenilenir.
                Rest();
                DescendAfterBoss();
                return TableResult.Descended;
            }
            return TableResult.Won;
        }

        private readonly Dictionary<string, int> jokerLevels = new Dictionary<string, int>();

        public bool HasFreeJokerSlot => jokers.Count < JokerSlotCount;

        /// <summary>Joker ekler. Slot doluysa ya da aynı Joker zaten varsa reddeder.</summary>
        public bool TryAddJoker(string jokerId)
        {
            if (jokers.Count >= JokerSlotCount || jokers.Contains(jokerId)) return false;
            jokers.Add(jokerId);
            jokerLevels[jokerId] = 1;
            return true;
        }

        public bool RemoveJoker(string jokerId)
        {
            jokerLevels.Remove(jokerId);
            return jokers.Remove(jokerId);
        }

        /// <summary>Dolu bir slottaki Jokeri yenisiyle değiştirir (eskisi kaybolur).</summary>
        public bool ReplaceJoker(string oldId, string newId)
        {
            int index = jokers.IndexOf(oldId);
            if (index < 0 || jokers.Contains(newId)) return false;
            jokerLevels.Remove(oldId);
            jokers[index] = newId;
            jokerLevels[newId] = 1;
            return true;
        }

        private readonly Queue<string> pendingJokers = new Queue<string>();

        /// <summary>Kam'da zaten olan Jokerler kuyruğa girmez.</summary>
        public void QueueJoker(string jokerId)
        {
            if (!jokers.Contains(jokerId) && !pendingJokers.Contains(jokerId)) pendingJokers.Enqueue(jokerId);
        }

        /// <summary>Değiştirme sorulacak sıradaki Joker, yoksa null.</summary>
        public string TakePendingJoker() => pendingJokers.Count > 0 ? pendingJokers.Dequeue() : null;

        public int JokerLevel(string jokerId) => jokerLevels.TryGetValue(jokerId, out int level) ? level : 0;

        /// <summary>Ocakta güçlendirme: seviye 1 → 2.</summary>
        public bool UpgradeJoker(string jokerId)
        {
            if (!jokers.Contains(jokerId) || JokerLevel(jokerId) >= Jokerler.MaxLevel) return false;
            jokerLevels[jokerId] = JokerLevel(jokerId) + 1;
            return true;
        }

        /// <summary>
        /// Bu masada çalışacak Joker etkileri. Kat beyi slot mühürlerse (Yabaş Han) son Jokerler masa boyunca uyur.
        /// </summary>
        public List<JokerModifier> JokerModifiersFor(TableSetup table, out List<string> sealedJokers)
        {
            int sealedCount = table.Modifiers.Sum(m => m.SealedJokerSlots);
            int active = Math.Max(0, jokers.Count - sealedCount);
            sealedJokers = jokers.Skip(active).ToList();
            return jokers.Take(active).Where(Jokerler.Exists).Select(id => Jokerler.ById(id).Create(JokerLevel(id))).ToList();
        }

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
