using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ErlikMasasi.Common;
using ErlikMasasi.Content;
using ErlikMasasi.Map;
using ErlikMasasi.Story;
using ErlikMasasi.Zar;

namespace ErlikMasasi.Run
{
    /// <summary>
    /// Denge ölçümü: bot bir Kam gibi tüm run'ı oynar (yol seçer, alışveriş yapar, olaylara cevap verir, masalarda zar atar).
    /// Rakamlar oyuncunun deneyimine kaba bir yaklaşımdır; amaç katlar arasındaki zorluk eğrisini görmek.
    /// </summary>
    public static class RunSimulator
    {
        public sealed class RunResult
        {
            public bool Won;
            public int LastFloor;
            public int[] KutAtFloorStart = new int[RunState.PalaceFloor + 1];
            public int[] TableWins = new int[RunState.PalaceFloor + 1];
            public int[] TableLosses = new int[RunState.PalaceFloor + 1];
            public int[] EliteWins = new int[RunState.PalaceFloor + 1];
            public int[] EliteLosses = new int[RunState.PalaceFloor + 1];
            public int[] BossWins = new int[RunState.PalaceFloor + 1];
            public int[] BossLosses = new int[RunState.PalaceFloor + 1];
            public int[] DiceValueAtFloorStart = new int[RunState.PalaceFloor + 1];
            public int[] JokersAtFloorStart = new int[RunState.PalaceFloor + 1];
            public readonly Dictionary<string, int> JokersOwned = new Dictionary<string, int>();
        }

        public static RunResult Play(int seed)
        {
            var result = new RunResult();
            var rng = new GameRandom(GameRandom.Combine(seed, 4242));
            RunState run = RunState.Start(seed, new MetaState());
            var bot = new ZarBot();
            int matchSeed = seed * 1000;

            int guard = 0;
            while (!run.IsDead && !run.Won && guard++ < 500)
            {
                int floor = run.Floor;
                if (result.KutAtFloorStart[floor] == 0 && result.DiceValueAtFloorStart[floor] == 0)
                {
                    result.KutAtFloorStart[floor] = run.Kut;
                    result.DiceValueAtFloorStart[floor] = run.DiceSet().Sum(d => d.Price);
                    result.JokersAtFloorStart[floor] = run.Jokers.Count;
                }

                if (run.InPalace)
                {
                    PlayTable(run, Encounters.Table(run, MapNodeType.KatBeyi), bot, ++matchSeed, result, rng, null);
                    continue;
                }

                MapNavigator nav = run.Navigator;
                MapNode node = nav.AtBoss ? nav.Map.Boss : ChooseNode(run, nav.Available.ToList(), rng);
                if (!nav.AtBoss) nav.MoveTo(node);

                switch (node.Type)
                {
                    case MapNodeType.Masa:
                    case MapNodeType.ZorluMasa:
                    case MapNodeType.KatBeyi:
                        PlayTable(run, Encounters.Table(run, node.Type), bot, ++matchSeed, result, rng, node);
                        break;
                    case MapNodeType.Ocak:
                        if (!run.Rest())
                        {
                            string upgradable = run.Jokers.FirstOrDefault(j => run.JokerLevel(j) < Jokerler.MaxLevel);
                            if (upgradable != null) run.UpgradeJoker(upgradable);
                        }
                        break;
                    case MapNodeType.Sunak:
                        int cost = Encounters.SaciCost(run.Floor);
                        if (run.Kut >= cost) run.GiveSaci(cost);
                        break;
                    case MapNodeType.TamgaTezgahi:
                        Shop(run, node);
                        break;
                    case MapNodeType.KizlarinCadiri:
                        Choose(run, SampleContent.ErlikKizi, rng);
                        break;
                    case MapNodeType.Bilinmez:
                        StoryEvent e = EventPicker.Pick(SampleContent.Events, run.Context, rng);
                        if (e != null) Choose(run, e.Dialogue, rng);
                        else run.AddKut(8 + 2 * run.Floor);
                        break;
                }
                AcceptPendingJokers(run);
            }

            result.Won = run.Won;
            result.LastFloor = run.Won ? RunState.PalaceFloor + 1 : run.Floor;
            foreach (string j in run.Jokers) result.JokersOwned[j] = 1;
            return result;
        }

        private static MapNode ChooseNode(RunState run, List<MapNode> options, GameRandom rng)
        {
            double Score(MapNode n)
            {
                switch (n.Type)
                {
                    case MapNodeType.Ocak:
                        return run.Life < RunState.StartingLife ? 100 : run.Jokers.Any(j => run.JokerLevel(j) < Jokerler.MaxLevel) ? 35 : 5;
                    case MapNodeType.TamgaTezgahi: return run.Kut >= 60 ? 70 : 10;
                    case MapNodeType.ZorluMasa: return run.Life >= 2 ? 45 : 10;
                    case MapNodeType.Masa: return 40;
                    case MapNodeType.Bilinmez: return 35;
                    case MapNodeType.Sunak: return run.Kut >= Encounters.SaciCost(run.Floor) ? 50 : 15;
                    case MapNodeType.KizlarinCadiri: return 20;
                    default: return 30;
                }
            }

            return options.OrderByDescending(n => Score(n) + rng.NextDouble() * 10).First();
        }

        private static void PlayTable(RunState run, TableSetup table, ZarBot bot, int seed, RunResult result, GameRandom rng, MapNode node)
        {
            List<JokerModifier> jokers = run.JokerModifiersFor(table, out _);
            DiceMatch match = DiceMatch.Create(seed, table.Target, table.Modifiers.Concat(jokers), kamSet: run.DiceSet(), rakipSet: table.OpponentDice);
            int turns = 0;
            while (match.Winner == null && turns++ < 400) bot.PlayTurn(match);
            bool won = match.Winner == Side.Kam;

            int floor = run.Floor;
            if (table.IsBoss)
            {
                if (won) result.BossWins[floor]++;
                else result.BossLosses[floor]++;
            }
            else if (table.Kind == TableKind.Zorlu)
            {
                if (won) result.EliteWins[floor]++;
                else result.EliteLosses[floor]++;
            }
            else
            {
                if (won) result.TableWins[floor]++;
                else result.TableLosses[floor]++;
            }

            run.ResolveTable(table, won);
            if (won && table.Kind == TableKind.Zorlu && node != null)
            {
                JokerDef reward = Encounters.RewardJoker(run, node);
                if (reward != null && run.HasFreeJokerSlot) run.TryAddJoker(reward.Id);
            }
        }

        private static void Shop(RunState run, MapNode node)
        {
            if (run.HasFreeJokerSlot)
            {
                JokerDef joker = Encounters.ShopJokers(run, node).Where(j => j.Price <= run.Kut).OrderByDescending(j => j.Price).FirstOrDefault();
                if (joker != null) Encounters.BuyJoker(run, joker);
            }

            List<DieDef> dice = Encounters.ShopOffers(run, node).ToList();
            bool bought = true;
            while (bought)
            {
                bought = false;
                DieDef best = dice.Where(d => d.Price <= run.Kut && Encounters.ReplaceSlotFor(run, d) >= 0).OrderByDescending(d => d.Price).FirstOrDefault();
                if (best != null && Encounters.Buy(run, best, out _, out _) == Encounters.BuyResult.Bought)
                {
                    dice.Remove(best);
                    bought = true;
                }
            }
        }

        /// <summary>Olayda rastgele bir seçenek; son can varken can götüren seçenekten kaçınır.</summary>
        private static void Choose(RunState run, Dialogue dialogue, GameRandom rng)
        {
            List<ChoiceView> options = DialogueRunner.VisibleChoices(dialogue, run.Context).Where(v => v.Available).ToList();
            if (run.Life <= 1) options = options.Where(v => !v.Choice.Effects.Any(e => e.Describe().StartsWith("can -"))).ToList();
            if (options.Count == 0) return;
            DialogueRunner.Choose(dialogue, options[rng.Range(0, options.Count)].Choice.Id, run.Context);
        }

        private static void AcceptPendingJokers(RunState run)
        {
            while (run.TakePendingJoker() != null) { }
        }

        // ---------------------------------------------------------------- Rapor

        public static string Report(int runs, int firstSeed = 1)
        {
            List<RunResult> results = Enumerable.Range(firstSeed, runs).Select(Play).ToList();
            var sb = new StringBuilder();
            sb.AppendLine($"{runs} run · kazanma %{Pct(results.Count(r => r.Won), runs)}");

            sb.AppendLine("Kat | ulaşan | masa | zorlu | kat beyi (deneme) | Kut | zar değeri | Joker");
            for (int f = 1; f <= RunState.PalaceFloor; f++)
            {
                List<RunResult> reached = results.Where(r => r.LastFloor >= f).ToList();
                int tw = results.Sum(r => r.TableWins[f]), tl = results.Sum(r => r.TableLosses[f]);
                int bw = results.Sum(r => r.BossWins[f]), bl = results.Sum(r => r.BossLosses[f]);
                int ew = results.Sum(r => r.EliteWins[f]), el = results.Sum(r => r.EliteLosses[f]);
                string avgKut = reached.Count == 0 ? "-" : reached.Average(r => r.KutAtFloorStart[f]).ToString("0");
                string avgDice = reached.Count == 0 ? "-" : reached.Average(r => r.DiceValueAtFloorStart[f]).ToString("0");
                string avgJ = reached.Count == 0 ? "-" : reached.Average(r => r.JokersAtFloorStart[f]).ToString("0.0");
                sb.AppendLine($"K{f,-2} | %{Pct(reached.Count, runs),3} | %{Pct(tw, tw + tl),3} | %{Pct(ew, ew + el),3} | %{Pct(bw, bw + bl),3} ({bw + bl}) | {avgKut,4} | {avgDice,4} | {avgJ}");
            }
            return sb.ToString();
        }

        private static int Pct(int part, int whole) => whole == 0 ? 0 : (int)Math.Round(100.0 * part / whole);
    }
}
