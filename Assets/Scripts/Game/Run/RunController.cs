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
            Sfx.Init(gameObject);
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

            stage = PixelStage.Create(transform);
            masa = GetComponent<MasaController>();
            masa.Attach(stage);
            map = new MapView(stage.Root, OnNodeChosen);
            modal = new ModalView(stage.Root);
        }

        private void Start() => NewRun(first: true);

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
                ? "Ölmüş birinin ruhunu geri getirmek için davulunla kıl köprüden indin. Dönüş yolunu kaybettin; canın artık Erlik Han'ın elinde.\n\n\"Dokuz katı in, her katta oğlumu zarda yen. Sarayımda beni de yenersen canın senin.\""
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
                case MapNodeType.KatBeyi:
                    PlayTable(Encounters.Table(run, node.Type));
                    break;
                case MapNodeType.Ocak:
                    ShowOcak();
                    break;
                case MapNodeType.Sunak:
                    ShowSunak();
                    break;
                case MapNodeType.TamgaTezgahi:
                    ShowShop(Encounters.ShopOffers(run, node).ToList(), null);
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
            modal.Show("Ocak İyesi", "Ocak", "Kayaların arasında söndürülmemiş bir ocak. İyesi ateşin başına oturmana izin veriyor.",
                new[]
                {
                    new ModalView.Option("Ateşin başında dinlen (+1 can)", () => { run.Rest(); ShowMap(); }, hurt, "canın dolu", Theme.Gold),
                    new ModalView.Option("Ateşi selamla ve yoluna devam et", ShowMap),
                });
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

        private void ShowShop(List<DieDef> offers, string news)
        {
            ShowMap();
            var options = new List<ModalView.Option>();
            foreach (DieDef die in offers)
            {
                int slot = Encounters.ReplaceSlotFor(run, die);
                bool affordable = run.Kut >= die.Price;
                string why = slot < 0 ? "setinde yeri yok" : "Kut yetmiyor";
                options.Add(new ModalView.Option($"{die.Name} - {die.Price} Kut", () => Buy(offers, die), affordable && slot >= 0, why, Theme.Ink));
            }
            options.Add(new ModalView.Option("Tezgâhtan ayrıl", ShowMap, color: Theme.Muted));

            string list = string.Join("\n", offers.Select(d => $"{d.Name}: {d.Desc}"));
            string body = (news != null ? news + "\n\n" : "") + (offers.Count > 0 ? list : "Tezgâhta zar kalmadı.") + $"\n\nKut: {run.Kut}";
            modal.Show("Tamga Tezgâhı", "Zar Tezgâhı", body, options);
        }

        private void Buy(List<DieDef> offers, DieDef die)
        {
            Encounters.BuyResult result = Encounters.Buy(run, die, out _, out DieDef replaced);
            if (result == Encounters.BuyResult.Bought)
            {
                Sfx.Play(Sfx.Coin);
                offers.Remove(die);
                ShowShop(offers, $"{die.Name} aldın, {replaced.Name} tezgâhta kaldı.");
            }
            else
            {
                ShowShop(offers, null);
            }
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
            modal.Show(dialogue.Speaker, null, dialogue.Text, options, PortraitFor(dialogue.Id), dialogue.Id == "kayip_ruh" ? Theme.TealDeep : Theme.Blood);
        }

        private void AfterChoice(Dialogue dialogue, string choiceId, Action then)
        {
            string next = DialogueRunner.Choose(dialogue, choiceId, run.Context);
            if (run.IsDead)
            {
                Die();
                return;
            }

            Dialogue nextDialogue = next != null ? SampleContent.DialogueById(next) : null;
            if (nextDialogue != null) ShowDialogue(nextDialogue, then);
            else then();
        }

        private static string PortraitFor(string dialogueId)
        {
            switch (dialogueId)
            {
                case "kayip_ruh": return "kayip_ruh";
                case "erlik_kizi": return "erlik_kizi";
                case "kerey_han": return "kerey";
                case "erlik_final": return "erlik";
                default: return null;
            }
        }

        // ---------------------------------------------------------------- Masalar

        private void PlayTable(TableSetup table)
        {
            map.Visible = false;
            masa.Play(table, run.DiceSet(), won => OnTableFinished(table, won), Status);
        }

        private void OnTableFinished(TableSetup table, bool won)
        {
            int floorBefore = run.Floor;
            TableResult result = run.ResolveTable(table, won);
            switch (result)
            {
                case TableResult.Won:
                    ShowMap();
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

        private void Descend(int floorBefore)
        {
            if (run.InPalace)
            {
                map.Visible = false;
                masa.Visible = false;
                modal.Show("Erlik Han", "Erlik'in Sarayı",
                    "Dokuz oğlunu da yendin. Kıl köprünün dibinde gümüş taht, kemik masa. Erlik zarlarını avucunda sallıyor.\n\n\"Son masa. Kazanırsan canın senin.\"",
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
                new[] { new ModalView.Option("Köprünün başında uyan", () => { dead.Meta.RecordDeath(); NewRun(); }, color: Theme.Accent) }, "erlik");
        }
    }
}
