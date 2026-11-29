using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Common;
using ErlikMasasi.Content;
using ErlikMasasi.Map;
using ErlikMasasi.Zar;

namespace ErlikMasasi.Run
{
    public enum TableKind
    {
        Masa,
        Zorlu,
        KatBeyi,
        Erlik,
    }

    public enum TableResult
    {
        Won,
        Descended,
        RunWon,
        LostLife,
        Died,
    }

    /// <summary>Bir masaya oturmadan önce bilinen her şey: rakip, hedef, rakibin zarları, hile, ödül.</summary>
    public sealed class TableSetup
    {
        public TableKind Kind;
        public int Floor;
        public string Opponent;
        public string PortraitId;
        public string Theme;
        public string Hack;
        public int Target;
        public DieDef[] OpponentDice;
        public MatchModifier[] Modifiers;
        public int RewardKut;

        /// <summary>Kat beyinin sözleri (sıradan masalarda null).</summary>
        public BossLines Lines;

        public bool IsBoss => Kind == TableKind.KatBeyi || Kind == TableKind.Erlik;
    }

    /// <summary>Harita düğümlerinin kuralları: masalar, ödüller, ocak, sunak, Tamga Tezgâhı.</summary>
    public static class Encounters
    {
        public static bool IsTable(MapNodeType type) =>
            type == MapNodeType.Masa || type == MapNodeType.ZorluMasa || type == MapNodeType.KatBeyi;

        public static TableSetup Table(RunState run, MapNodeType type)
        {
            int floor = run.Floor;
            if (run.InPalace) return Boss(SampleContent.Bosses[9], RunState.PalaceFloor, TableKind.Erlik, run.SaciGiven);

            switch (type)
            {
                case MapNodeType.Masa:
                    return new TableSetup
                    {
                        Kind = TableKind.Masa,
                        Floor = floor,
                        Opponent = "Kormos",
                        PortraitId = "kormos",
                        Theme = "Yolunu kaybetmiş ruh",
                        Hack = "Hilesi yok; zarları ürkek ve kırık.",
                        Target = MasaTarget(floor),
                        OpponentDice = KormosDice(floor),
                        Modifiers = Array.Empty<MatchModifier>(),
                        RewardKut = 22 + 2 * floor,
                    };
                case MapNodeType.ZorluMasa:
                    return new TableSetup
                    {
                        Kind = TableKind.Zorlu,
                        Floor = floor,
                        Opponent = "Kara Kam",
                        PortraitId = "kara_kam",
                        Theme = "Erlik'e satılmış kam",
                        Hack = "Hilesi yok ama kat beyinin zarlarıyla oynar.",
                        Target = KatBeyiHileleri.TargetForFloor(floor, boss: false),
                        OpponentDice = ZarKatalogu.Set(SampleContent.Bosses[Math.Min(floor, 8)].DiceIds.ToArray()),
                        Modifiers = Array.Empty<MatchModifier>(),
                        RewardKut = 40 + 3 * floor,
                    };
                case MapNodeType.KatBeyi:
                    return Boss(SampleContent.Bosses[floor - 1], floor, TableKind.KatBeyi, run.SaciGiven);
                default:
                    throw new ArgumentException($"{type} bir masa değil", nameof(type));
            }
        }

        private static TableSetup Boss(BossInfo boss, int floor, TableKind kind, bool saci) => new TableSetup
        {
            Kind = kind,
            Floor = floor,
            Opponent = boss.Name,
            PortraitId = PortraitIds[boss.Floor - 1],
            Theme = boss.Theme,
            Hack = boss.Hack,
            Target = KatBeyiHileleri.TargetForFloor(Math.Min(floor, RunState.LastFloor), boss: true),
            OpponentDice = ZarKatalogu.Set(boss.DiceIds.ToArray()),
            Modifiers = new[] { KatBeyiHileleri.ForFloor(floor, saci) },
            RewardKut = 55 + 4 * floor,
            Lines = KatBeyiSozleri.ForFloor(boss.Floor),
        };

        public static readonly IReadOnlyList<string> PortraitIds = new[]
        {
            "karas", "matir", "singay", "komur", "badis", "yabas", "temir", "ucar", "kerey", "erlik",
        };

        /// <summary>Sıradan masa kat beyininkinden bin puan kısa sürer (kısa maçta şans zayıf zarları fazla kayırır).</summary>
        public static int MasaTarget(int floor) => KatBeyiHileleri.TargetForFloor(floor, boss: false);

        /// <summary>Kormosların zarları: alt katlara indikçe Fısıltı zarları karışır.</summary>
        public static DieDef[] KormosDice(int floor)
        {
            int fisilti = Math.Min(4, (floor - 1) / 2);
            int kormos = KormosCount(floor);
            var ids = new List<string>();
            for (int i = 0; i < DiceMatch.DiceCount; i++)
                ids.Add(i < fisilti ? "fisilti" : i >= DiceMatch.DiceCount - kormos ? "kormos" : "kemik");
            return ZarKatalogu.Set(ids.ToArray());
        }

        /// <summary>Üst katların Kormosları daha ürkek: 1-2. katta dört kırık Kormos zarı, her iki katta bir azalır.</summary>
        public static int KormosCount(int floor) => Math.Max(0, 4 - (floor - 1) / 2);

        // ---------------------------------------------------------------- Sunak

        public static int SaciCost(int floor) => 10 + 5 * floor;

        // ---------------------------------------------------------------- Tamga Tezgâhı

        /// <summary>Tezgâhta satılan üç zar. Aynı run + kat + düğüm her zaman aynı teklifleri verir.</summary>
        public static DieDef[] ShopOffers(RunState run, MapNode node)
        {
            var rng = new GameRandom(GameRandom.Combine(run.Seed, run.Floor, node.Row * 10 + node.Column + 7));
            List<DieDef> pool = ZarKatalogu.All.Where(d => d.Price > 0 && d != ZarKatalogu.Kemik && d.Id != "kormos").ToList();
            var offers = new List<DieDef>();
            while (offers.Count < 3 && pool.Count > 0)
            {
                double total = pool.Sum(d => RarityWeight(d.Rarity, run.Floor));
                double roll = rng.NextDouble() * total;
                DieDef pick = pool[pool.Count - 1];
                foreach (DieDef die in pool)
                {
                    roll -= RarityWeight(die.Rarity, run.Floor);
                    if (roll < 0) { pick = die; break; }
                }
                offers.Add(pick);
                pool.Remove(pick);
            }
            return offers.ToArray();
        }

        private static double RarityWeight(Rarity rarity, int floor)
        {
            switch (rarity)
            {
                case Rarity.Common: return 10;
                case Rarity.Uncommon: return 4 + floor;
                case Rarity.Rare: return 1 + floor * 0.8;
                default: return floor >= 4 ? floor * 0.4 : 0.01;
            }
        }

        /// <summary>Alınan zar setteki en ucuz zarın yerine geçer (önce Kemik Zarlar). Geçersizse -1.</summary>
        public static int ReplaceSlotFor(RunState run, DieDef bought)
        {
            DieDef[] set = run.DiceSet();
            foreach (int i in Enumerable.Range(0, set.Length).OrderBy(i => set[i].Price).ThenBy(i => i))
            {
                if (set[i].Price >= bought.Price) break;
                var trial = (DieDef[])set.Clone();
                trial[i] = bought;
                if (ZarKatalogu.IsValidSet(trial)) return i;
            }
            return -1;
        }

        // ---------------------------------------------------------------- Jokerler

        /// <summary>Tezgâhtaki iki Joker (Kam'da olmayanlardan). Aynı run + kat + düğüm aynı teklifleri verir.</summary>
        public static JokerDef[] ShopJokers(RunState run, MapNode node) =>
            PickJokers(run, GameRandom.Combine(run.Seed, run.Floor, node.Row * 10 + node.Column + 31), 2);

        /// <summary>Zorlu Masa ödülü: Kam'da olmayan rastgele bir Joker (hiç kalmadıysa null).</summary>
        public static JokerDef RewardJoker(RunState run, MapNode node) =>
            PickJokers(run, GameRandom.Combine(run.Seed, run.Floor, node.Row * 10 + node.Column + 53), 1).FirstOrDefault();

        private static JokerDef[] PickJokers(RunState run, int seed, int count)
        {
            var rng = new GameRandom(seed);
            List<JokerDef> pool = Jokerler.ForSale.Where(j => !run.Jokers.Contains(j.Id)).ToList();
            var picks = new List<JokerDef>();
            while (picks.Count < count && pool.Count > 0)
            {
                JokerDef pick = pool[rng.Range(0, pool.Count)];
                picks.Add(pick);
                pool.Remove(pick);
            }
            return picks.ToArray();
        }

        public static BuyResult BuyJoker(RunState run, JokerDef joker)
        {
            if (run.Kut < joker.Price) return BuyResult.NotEnoughKut;
            if (!run.TryAddJoker(joker.Id)) return BuyResult.NoSlot;
            run.AddKut(-joker.Price);
            return BuyResult.Bought;
        }

        public enum BuyResult { Bought, NotEnoughKut, NoSlot }

        public static BuyResult Buy(RunState run, DieDef die, out int replacedIndex, out DieDef replaced)
        {
            replacedIndex = -1;
            replaced = null;
            if (run.Kut < die.Price) return BuyResult.NotEnoughKut;
            int slot = ReplaceSlotFor(run, die);
            if (slot < 0) return BuyResult.NoSlot;

            replaced = run.DiceSet()[slot];
            run.AddKut(-die.Price);
            run.ReplaceDie(slot, die.Id);
            replacedIndex = slot;
            return BuyResult.Bought;
        }
    }
}
