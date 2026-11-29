using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Common;
using ErlikMasasi.Content;
using ErlikMasasi.Game.Pixel;
using ErlikMasasi.Game.UI;
using ErlikMasasi.Map;
using ErlikMasasi.Run;
using ErlikMasasi.Story;
using ErlikMasasi.Zar;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ErlikMasasi.Game.Run
{
    /// <summary>
    /// Bir run'ın akışı: kat haritası → düğüm (masa, olay, ocak, sunak, tezgâh, çadır) → harita …
    /// kat beyi → bir kat aşağı … Erlik'in sarayı → son. Ölünce Erlik ruhu geri alır, köprünün başından yeni run.
    /// </summary>
    [RequireComponent(typeof(MasaController))]
    public sealed class RunController : MonoBehaviour
    {
        [Tooltip("0 = her run rastgele")]
        [SerializeField] private int seed;

        private readonly MetaState meta = new MetaState();
        private PixelStage stage;
        private MasaController masa;
        private MapView map;
        private ModalView modal;
        private RunState run;
        private GameRandom eventRng;

        public RunState State => run;
        public MasaController Masa => masa;
        public ModalView Modal => modal;

        private void Awake()
        {
            SaveFile.Load(meta);
            Sfx.Init(gameObject);
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

            stage = PixelStage.Create(transform);
            masa = GetComponent<MasaController>();
            masa.Attach(stage);
            map = new MapView(stage.Root, OnNodeChosen);
            modal = new ModalView(stage.Root);
        }

        private void Start() => NewRun(first: meta.Deaths == 0);

        private void Update()
        {
            map.Tick(Time.time);

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !modal.IsOpen) return;
            Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
            for (int i = 0; i < digits.Length; i++)
            {
                if (keyboard[digits[i]].wasPressedThisFrame) modal.HandleKey(i + 1);
            }
        }

        // ---------------------------------------------------------------- Run

        public void NewRun(bool first = false)
        {
            int runSeed = seed != 0 ? seed + meta.Deaths : Environment.TickCount;
            run = RunState.Start(runSeed, meta);
            eventRng = new GameRandom(GameRandom.Combine(runSeed, 99));
            ShowMap();

            string body = first
                ? "Ustan Ulu Kam Kökçe'nin ruhunu geri getirmek için onun davuluyla kıl köprüden indin. Dönüş yolunu kaybettin; canın artık Erlik Han'ın elinde.\n\n\"Dokuz katı in, her katta oğlumu zarda yen. Sarayımda beni de yenersen canın senin.\""
                : $"Köprünün başında uyandın. Erlik güldü: \"Bir daha.\"\nBu {meta.Deaths}. ölümün.";
            modal.Show("Erlik Han", first ? "Kıl Köprü" : "Yine Köprü", body,
                new[] { new ModalView.Option("Davulu kuşan ve in", null, color: Theme.Gold) }, "erlik", Theme.Blood);
        }

        private void ShowMap()
        {
            masa.Visible = false;
            map.Show(run);
        }

        private string Status => $"CAN {run.Life}  KUT {run.Kut}";

        // ---------------------------------------------------------------- Düğümler

        private void OnNodeChosen(MapNode node)
        {
            if (modal.IsOpen) return;
            Sfx.Play(Sfx.Click);

            bool rematch = node == run.Map.Boss && run.Navigator.AtBoss;
            if (!rematch)
            {
                if (!run.Navigator.CanMoveTo(node)) return;
                run.Navigator.MoveTo(node);
            }

            switch (node.Type)
            {
                case MapNodeType.Masa:
                case MapNodeType.ZorluMasa:
                    PlayTable(Encounters.Table(run, node.Type));
                    break;
                case MapNodeType.KatBeyi:
                    TableSetup boss = Encounters.Table(run, node.Type);
                    if (rematch) PlayTable(boss);
                    else ShowBossIntro(boss);
                    break;
                case MapNodeType.Ocak:
                    ShowOcak();
                    break;
                case MapNodeType.Sunak:
                    ShowSunak();
                    break;
                case MapNodeType.TamgaTezgahi:
                    ShowShop(new Stall { Dice = Encounters.ShopOffers(run, node).ToList(), Jokers = Encounters.ShopJokers(run, node).ToList() }, null);
                    break;
                case MapNodeType.KizlarinCadiri:
                    ShowDialogue(SampleContent.ErlikKizi, ShowMap);
                    break;
                case MapNodeType.Bilinmez:
                    ShowUnknown();
                    break;
            }
        }

        private void ShowOcak()
        {
            ShowMap();
            bool hurt = run.Life < RunState.StartingLife;
            var options = new List<ModalView.Option>
            {
                new ModalView.Option("Ateşin başında dinlen (+1 can)", () => { run.Rest(); ShowMap(); }, hurt, "canın dolu", Theme.Gold),
            };
            string body = "Kayaların arasında söndürülmemiş bir ocak. İyesi ateşin başına oturmana izin veriyor; istersen yanındakileri de ateşte güçlendirir.";
            foreach (string id in run.Jokers.Where(Jokerler.Exists))
            {
                JokerDef joker = Jokerler.ById(id);
                bool canUpgrade = run.JokerLevel(id) < Jokerler.MaxLevel;
                options.Add(new ModalView.Option($"{joker.Name} güçlensin (II)", () => { run.UpgradeJoker(id); Sfx.Play(Sfx.Magic); ShowMap(); }, canUpgrade, "zaten güçlü", Theme.Teal));
                if (canUpgrade) body += $"\n{joker.Name} II: {joker.Describe(2)}";
            }
            options.Add(new ModalView.Option("Ateşi selamla ve yoluna devam et", ShowMap));
            modal.Show("Ocak İyesi", "Ocak", body, options);
        }

        private void ShowSunak()
        {
            ShowMap();
            int cost = Encounters.SaciCost(run.Floor);
            BossInfo boss = SampleContent.Bosses[run.Floor - 1];
            modal.Show("Sunak", "Saçı", $"Taş bir sunak. Buraya bırakılan Kut, {boss.Name}'ın hilesini bir masalığına zayıflatır.\n\n{boss.Hack}",
                new[]
                {
                    new ModalView.Option($"Saçı sun ({cost} Kut)", () => { run.GiveSaci(cost); ShowMap(); }, run.Kut >= cost, "Kut yetmiyor", Theme.Gold),
                    new ModalView.Option("Geç", ShowMap),
                });
        }

        /// <summary>Tamga Tezgâhı: bir düğümdeki teklifler (alınanlar listeden düşer).</summary>
        private sealed class Stall
        {
            public List<DieDef> Dice;
            public List<JokerDef> Jokers;
        }

        private void ShowShop(Stall stall, string news)
        {
            ShowMap();
            string body = (news != null ? news + "\n\n" : "") +
                          "Tezgâhtaki yaşlı kam kemik zarlarını ve tamgalarını sermiş. İyeler de burada, bir sahip arıyor." +
                          $"\n\nKut: {run.Kut}   Joker slotu: {run.Jokers.Count}/{RunState.JokerSlotCount}";
            modal.Show("Tamga Tezgâhı", "Tezgâh", body, new[]
            {
                new ModalView.Option($"Zarlara bak ({stall.Dice.Count})", () => ShowDiceStall(stall, null), stall.Dice.Count > 0, "kalmadı", Theme.Ink),
                new ModalView.Option($"İyelere ve tamgalara bak ({stall.Jokers.Count})", () => ShowJokerStall(stall, null), stall.Jokers.Count > 0, "kalmadı", Theme.Teal),
                new ModalView.Option("Tezgâhtan ayrıl", ShowMap, color: Theme.Muted),
            });
        }

        private void ShowDiceStall(Stall stall, string news)
        {
            var options = new List<ModalView.Option>();
            foreach (DieDef die in stall.Dice)
            {
                int slot = Encounters.ReplaceSlotFor(run, die);
                bool affordable = run.Kut >= die.Price;
                string why = slot < 0 ? "setinde yeri yok" : "Kut yetmiyor";
                options.Add(new ModalView.Option($"{die.Name} - {die.Price} Kut", () => BuyDie(stall, die), affordable && slot >= 0, why, Theme.Ink));
            }
            options.Add(new ModalView.Option("Geri", () => ShowShop(stall, null), color: Theme.Muted));

            string list = string.Join("\n", stall.Dice.Select(d => $"{d.Name}: {d.Desc}"));
            string body = (news != null ? news + "\n\n" : "") + (stall.Dice.Count > 0 ? list : "Tezgâhta zar kalmadı.") +
                          $"\n\nAldığın zar setindeki en ucuz zarın yerine geçer. Kut: {run.Kut}";
            modal.Show("Tamga Tezgâhı", "Zarlar", body, options);
        }

        private void BuyDie(Stall stall, DieDef die)
        {
            if (Encounters.Buy(run, die, out _, out DieDef replaced) == Encounters.BuyResult.Bought)
            {
                Sfx.Play(Sfx.Coin);
                stall.Dice.Remove(die);
                ShowDiceStall(stall, $"{die.Name} aldın, {replaced.Name} tezgâhta kaldı.");
            }
            else
            {
                ShowDiceStall(stall, null);
            }
        }

        private void ShowJokerStall(Stall stall, string news)
        {
            var options = new List<ModalView.Option>();
            foreach (JokerDef joker in stall.Jokers)
            {
                string why = !run.HasFreeJokerSlot ? "slot dolu" : "Kut yetmiyor";
                bool ok = run.HasFreeJokerSlot && run.Kut >= joker.Price;
                options.Add(new ModalView.Option($"{joker.Name} - {joker.Price} Kut", () => BuyJoker(stall, joker), ok, why, Theme.Teal));
            }
            options.Add(new ModalView.Option("Geri", () => ShowShop(stall, null), color: Theme.Muted));

            string list = string.Join("\n", stall.Jokers.Select(j => $"{j.Name}: {j.Describe(1)}"));
            string body = (news != null ? news + "\n\n" : "") + (stall.Jokers.Count > 0 ? list : "Tezgâhta iye kalmadı.") +
                          $"\n\nKut: {run.Kut}   Joker slotu: {run.Jokers.Count}/{RunState.JokerSlotCount}";
            modal.Show("Tamga Tezgâhı", "İyeler ve Tamgalar", body, options);
        }

        private void BuyJoker(Stall stall, JokerDef joker)
        {
            if (Encounters.BuyJoker(run, joker) == Encounters.BuyResult.Bought)
            {
                Sfx.Play(Sfx.Magic);
                stall.Jokers.Remove(joker);
                ShowJokerStall(stall, $"{joker.Name} artık yanında.");
            }
            else
            {
                ShowJokerStall(stall, null);
            }
        }

        /// <summary>Bir Joker kazanıldı: slot boşsa eklenir, doluysa Kam hangisini bırakacağını seçer.</summary>
        private void OfferJoker(JokerDef joker, string title, string intro, Action then)
        {
            if (joker == null)
            {
                then();
                return;
            }

            string body = $"{intro}\n\n{joker.Name}: {joker.Describe(1)}";
            if (run.HasFreeJokerSlot)
            {
                modal.Show(null, title, body, new[]
                {
                    new ModalView.Option($"{joker.Name} yanına gelsin", () => { run.TryAddJoker(joker.Id); Sfx.Play(Sfx.Magic); then(); }, color: Theme.Teal),
                    new ModalView.Option("Bırak", then, color: Theme.Muted),
                });
                return;
            }

            var options = run.Jokers.Where(Jokerler.Exists).Select(id => new ModalView.Option(
                $"{Jokerler.ById(id).Name} yerine al", () => { run.ReplaceJoker(id, joker.Id); Sfx.Play(Sfx.Magic); then(); }, color: Theme.Teal)).ToList();
            options.Add(new ModalView.Option("Bırak", then, color: Theme.Muted));
            modal.Show(null, title, body + "\n\nİki slotun da dolu; biri gitmeli.", options);
        }
        private void ShowUnknown()
        {
            StoryEvent storyEvent = EventPicker.Pick(SampleContent.Events, run.Context, eventRng);
            if (storyEvent != null)
            {
                ShowDialogue(storyEvent.Dialogue, ShowMap);
                return;
            }

            ShowMap();
            int found = 8 + 2 * run.Floor;
            modal.Show(null, "Karanlık", $"Karanlıkta kimse yok. Taşların arasında unutulmuş {found} Kut buldun.",
                new[] { new ModalView.Option("Al ve devam et", () => { run.AddKut(found); ShowMap(); }, color: Theme.Gold) });
        }

        private void ShowDialogue(Dialogue dialogue, Action then)
        {
            if (!masa.Visible) map.Show(run);
            var options = new List<ModalView.Option>();
            foreach (ChoiceView view in DialogueRunner.VisibleChoices(dialogue, run.Context))
            {
                DialogueChoice choice = view.Choice;
                options.Add(new ModalView.Option(choice.Text, () => AfterChoice(dialogue, choice.Id, then), view.Available, view.LockHint));
            }
            modal.Show(null, dialogue.Speaker ?? TitleFor(dialogue.Id), dialogue.Text, options, PortraitFor(dialogue.Id), dialogue.Id == "kayip_ruh" ? Theme.TealDeep : Theme.Blood);
        }

        private void AfterChoice(Dialogue dialogue, string choiceId, Action then)
        {
            string next = DialogueRunner.Choose(dialogue, choiceId, run.Context);
            SaveFile.Save(meta);
            if (run.IsDead)
            {
                Die();
                return;
            }

            Dialogue nextDialogue = next != null ? SampleContent.DialogueById(next) : null;
            Action continueStory = () =>
            {
                if (nextDialogue != null) ShowDialogue(nextDialogue, then);
                else then();
            };
            OfferPendingJokers(continueStory);
        }

        /// <summary>Seçimden gelip slota sığmayan Jokerler için sırayla "hangisini bırakayım" sorar.</summary>
        private void OfferPendingJokers(Action then)
        {
            string pending = run.TakePendingJoker();
            if (pending == null || !Jokerler.Exists(pending))
            {
                then();
                return;
            }

            JokerDef joker = Jokerler.ById(pending);
            if (!masa.Visible) map.Show(run);
            OfferJoker(joker, "Bir Armağan", $"{joker.Name} yanına gelmek istiyor.", () => OfferPendingJokers(then));
        }

        private static string TitleFor(string dialogueId)
        {
            switch (dialogueId)
            {
                case "kirik_kopru": return "Kırık Köprü";
                case "ruhun_izi": return "Bir Tamga";
                default: return "Bilinmez";
            }
        }

        private static string PortraitFor(string dialogueId)
        {
            switch (dialogueId)
            {
                case "kayip_ruh": return "kayip_ruh";
                case "erlik_kizi": return "erlik_kizi";
                case "kerey_han": return "kerey";
                case "erlik_final": return "erlik";
                case "zar_hirsizi": return "kormos";
                case "golge_pazari": return "kara_kam";
                default: return null;
            }
        }

        // ---------------------------------------------------------------- Masalar

        private void PlayTable(TableSetup table)
        {
            map.Visible = false;
            List<JokerModifier> jokerMods = run.JokerModifiersFor(table, out List<string> sealedJokers);
            masa.Play(table, run.DiceSet(), won => OnTableFinished(table, won), Status, jokerMods, sealedJokers);
        }

        private void OnTableFinished(TableSetup table, bool won)
        {
            int floorBefore = run.Floor;
            TableResult result = run.ResolveTable(table, won);
            switch (result)
            {
                case TableResult.Won:
                    ShowMap();
                    if (table.Kind == TableKind.Zorlu)
                        OfferJoker(Encounters.RewardJoker(run, run.Navigator.Current), "Kara Kam'ın Armağanı",
                            "Kara Kam yenilgiyi kabul etti. Yanındaki iyelerden biri artık sana bakıyor.", ShowMap);
                    break;

                case TableResult.LostLife:
                    ShowMap();
                    modal.Show("Erlik Han", "Bir can gitti", table.IsBoss
                            ? $"Erlik canlarından birini aldı. Kalan can: {run.Life}.\n{table.Opponent} masada seni bekliyor."
                            : $"Erlik canlarından birini aldı. Kalan can: {run.Life}.",
                        new[] { new ModalView.Option("Devam", null) }, "erlik");
                    break;

                case TableResult.Died:
                    Die();
                    break;

                case TableResult.Descended:
                    if (floorBefore == RunState.LastFloor) ShowDialogue(SampleContent.KereyHan, () => Descend(floorBefore));
                    else Descend(floorBefore);
                    break;

                case TableResult.RunWon:
                    ShowDialogue(SampleContent.ErlikFinal, ShowEnding);
                    break;
            }
        }

        /// <summary>Kat beyinin masasına oturmadan önce sözü.</summary>
        private void ShowBossIntro(TableSetup boss)
        {
            ShowMap();
            modal.Show(boss.Theme, boss.Opponent, boss.Lines.Intro + $"\n\nHilesi: {boss.Hack}",
                new[] { new ModalView.Option("Masaya otur", () => PlayTable(boss), color: Theme.Accent) },
                boss.PortraitId);
        }

        private void Descend(int floorBefore)
        {
            if (run.InPalace)
            {
                map.Visible = false;
                masa.Visible = false;
                modal.Show("Erlik Han", "Erlik'in Sarayı",
                    "Dokuz oğlunu da yendin. Kıl köprü burada bitiyor; önünde kemik bir masa.\n" + KatBeyiSozleri.ForFloor(RunState.PalaceFloor).Intro,
                    new[] { new ModalView.Option("Masaya otur", () => PlayTable(Encounters.Table(run, MapNodeType.KatBeyi)), color: Theme.Accent) },
                    "erlik");
                return;
            }

            ShowMap();
            BossInfo next = SampleContent.Bosses[run.Floor - 1];
            modal.Show(null, $"{run.Floor}. Kat", $"{SampleContent.Bosses[floorBefore - 1].Name} yenildi. Kıl köprüden bir kat daha indin.\n\nBu katın beyi {next.Name}: {next.Theme}.",
                new[] { new ModalView.Option("İn", null, color: Theme.Gold) });
        }

        private void ShowEnding()
        {
            Ending ending = EndingSelector.Select(SampleContent.Endings, run.Context);
            SaveFile.Save(meta);
            masa.Visible = false;
            map.Visible = false;
            Sfx.Play(Sfx.Win);
            modal.Show("Son", ending.Title, ending.Text + $"\n\nÖlüm: {meta.Deaths}   Karma: {run.Story.Karma}",
                new[] { new ModalView.Option("Yeniden in", () => NewRun()) }, null);
        }

        private void Die()
        {
            Sfx.Play(Sfx.Lose);
            masa.Visible = false;
            map.Visible = false;
            RunState dead = run;
            modal.Show("Erlik Han", "Ruhun Erlik'in", $"Son canını da masada bıraktın. {dead.Floor}. katta, {dead.Kut} Kut ile.\nErlik ruhunu geri aldı.",
                new[] { new ModalView.Option("Köprünün başında uyan", () => { dead.Meta.RecordDeath(); SaveFile.Save(dead.Meta); NewRun(); }, color: Theme.Accent) }, "erlik");
        }
    }
}
