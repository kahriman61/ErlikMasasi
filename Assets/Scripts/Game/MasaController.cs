using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Content;
using ErlikMasasi.Game.Run;
using ErlikMasasi.Run;
using ErlikMasasi.Game.Pixel;
using ErlikMasasi.Game.UI;
using ErlikMasasi.Zar;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ErlikMasasi.Game
{
    /// <summary>
    /// Tek bir bas-kalk masası: Kam (oyuncu) kat beyine karşı, 480x270 piksel sahnede.
    /// Klavye: 1-6 = zar seç, Boşluk = at, Enter = bas, R = (maç bitince) yeni masa.
    /// </summary>
    public sealed class MasaController : MonoBehaviour
    {
        private const int DiceY = 160;

        // Sahne noktaları (patlama ve parıltı merkezleri).
        private static readonly Vector2 DiceCenter = new Vector2(PixelStage.ViewW / 2f, DiceY + 18);
        private static readonly Vector2 BossBarCenter = new Vector2(349, 72);
        private static readonly Vector2 KamBarCenter = new Vector2(138, 254);
        private static readonly Vector2 BossCenter = new Vector2(240, 78);
        private const int DieStep = 36;



        [SerializeField, Range(1, 10)] private int floor = 1;
        [Tooltip("0 = her masada rastgele")]
        [SerializeField] private int seed;
        [SerializeField] private float botStepDelay = 0.7f;
        [SerializeField] private float rollDuration = 0.5f;

        private readonly List<int> selection = new List<int>();
        private readonly PixelDie[] dice = new PixelDie[DiceMatch.DiceCount];

        private DiceMatch match;
        private ZarBot bot;
        private TableSetup setup;
        private Action<bool> onFinished;
        private RectTransform panel;
        private bool busy;

        private PixelStage stage;
        private PixelUi.ScoreBar bossBar;
        private PixelUi.ScoreBar kamBar;
        private UnityEngine.UI.Image bossPortrait;
        private PixelText floorLabel;
        private PixelText statusLabel;
        private PixelText bossName;
        private PixelText bossHack;
        private PixelText kamSet;
        private PixelText message;
        private PixelText turnInfo;
        private PixelText burnedInfo;
        private UnityEngine.UI.Button rollButton;
        private UnityEngine.UI.Button bankButton;
        private PixelText rollLabel;
        private GameObject overlay;
        private PixelText overlayTitle;
        private PixelText overlayText;
        private PixelText overlayButtonLabel;
        private PixelText jokerStrip;
        private PixelText jokerNote;
        private float jokerNoteUntil;
        private List<JokerModifier> jokers = new List<JokerModifier>();
        private MasaFx fx;
        private PixelText bossSet;
        private UnityEngine.UI.Image bossGlow;
        private UnityEngine.UI.Image kamGlow;

        public DiceMatch Match => match;
        public bool Busy => busy;

        private bool PlayerCanAct => !busy && match != null && match.Winner == null && match.Current == Side.Kam;

        public bool Visible
        {
            get => panel != null && panel.gameObject.activeSelf;
            set { if (panel != null) panel.gameObject.SetActive(value); }
        }

        /// <summary>Masayı verilen sahneye kurar. RunController çağırır; tek başına açılırsa Start kendisi kurar.</summary>
        public void Attach(PixelStage targetStage)
        {
            stage = targetStage;
            BuildUi();
        }

        private void Start()
        {
            if (stage != null) return;

            // Tek başına masa (hata ayıklama): inspector'daki kat beyine karşı.
            Sfx.Init(gameObject);
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            Attach(PixelStage.Create(transform));
            NewMatch();
        }

        /// <summary>Tek başına mod: inspector'daki katın kat beyiyle yeni masa.</summary>
        public void NewMatch()
        {
            RunState practice = RunState.Start(seed != 0 ? seed : Environment.TickCount, null);
            if (floor > 1) practice.EnterFloor(floor);
            Play(Encounters.Table(practice, ErlikMasasi.Map.MapNodeType.KatBeyi), ZarKatalogu.Plain(), null, "");
        }

        /// <summary>Bir masaya oturur. Maç bitince Kam "Devam"a basınca onFinished(kazandı mı) çağrılır.</summary>
        public void Play(TableSetup table, DieDef[] kamDice, Action<bool> finished, string status,
            IReadOnlyList<JokerModifier> jokerMods = null, IReadOnlyList<string> sealedJokers = null)
        {
            StopAllCoroutines();
            busy = false;
            selection.Clear();
            Visible = true;
            setup = table;
            onFinished = finished;

            int matchSeed = seed != 0 ? seed : Environment.TickCount;
            jokers = jokerMods?.ToList() ?? new List<JokerModifier>();
            match = DiceMatch.Create(matchSeed, table.Target, table.Modifiers.Concat(jokers), kamSet: kamDice, rakipSet: table.OpponentDice);
            bot = new ZarBot();

            string where = table.Kind == TableKind.Erlik ? "ERLİK'İN SARAYI" : $"KAT {table.Floor}/9 - {Upper(table.Theme)}";
            floorLabel.Text = where;
            statusLabel.Text = status ?? "";
            bossName.Text = Upper(table.Opponent);
            bossHack.Text = table.Hack ?? "";
            Portraits.Apply(bossPortrait, table.PortraitId);
            kamSet.Text = "Zar setin: " + DescribeSet(match.Set(Side.Kam));
            bossSet.Text = "Zarları: " + DescribeSet(match.Set(Side.Rakip));
            overlay.SetActive(false);
            overlayButtonLabel.Text = finished != null ? "DEVAM" : "YENİ MASA";

            foreach (PixelDie die in dice) die.Hide();
            jokerStrip.Text = DescribeJokers(jokers, sealedJokers);
            jokerNote.Text = "";
            SetMessage("Sıra sende. Zar at!", Theme.Ink);
            RefreshAll();
            FlashJokers();
        }

        // ---------------------------------------------------------------- Girdi

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (jokerNote.Text.Length > 0 && Time.time > jokerNoteUntil) jokerNote.Text = "";
            PulseTurnGlow();
            if (keyboard == null || match == null || !Visible) return;

            if (match.Winner != null)
            {
                if (overlay.activeSelf && (keyboard.rKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) OnOverlayContinue();
                return;
            }

            if (keyboard.spaceKey.wasPressedThisFrame) OnRollPressed();
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) OnBankPressed();

            Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
            for (int i = 0; i < digits.Length; i++)
            {
                if (keyboard[digits[i]].wasPressedThisFrame) OnDieClicked(i);
            }
        }

        public void OnDieClicked(int index)
        {
            if (!PlayerCanAct || match.Phase != MatchPhase.NeedKeep || index >= match.CurrentRoll.Length) return;

            if (selection.Contains(index)) selection.Remove(index);
            else selection.Add(index);
            Sfx.Play(Sfx.Click);
            RefreshAll();
        }

        public void OnRollPressed()
        {
            if (!PlayerCanAct) return;

            bool hot = false;
            if (match.Phase == MatchPhase.NeedKeep)
            {
                if (SelectionScore() <= 0) return;
                int leftAfter = match.DiceLeft - selection.Count;
                match.Keep(selection.ToArray());
                hot = match.DiceLeft == DiceMatch.DiceCount && leftAfter < DiceMatch.DiceCount;
                selection.Clear();
                FlashJokers();
            }
            else if (match.Phase != MatchPhase.NeedRoll)
            {
                return;
            }

            StartCoroutine(PlayerRoll(hot));
        }

        public void OnBankPressed()
        {
            if (!PlayerCanAct || match.Phase != MatchPhase.NeedKeep || SelectionScore() <= 0) return;

            match.Keep(selection.ToArray());
            selection.Clear();
            match.Bank();
            int points = match.History[match.History.Count - 1].Points;
            FlashJokers();

            Sfx.Play(Sfx.Coin);
            fx.Burst(KamBarCenter, Theme.Teal, 16, 55f);
            foreach (PixelDie die in dice) die.Hide();
            SetMessage($"{points} puan kasada.", Theme.Teal);
            RefreshAll();
            StartCoroutine(AfterTurn(0.8f));
        }

        // ---------------------------------------------------------------- Akış

        private IEnumerator PlayerRoll(bool hotDice)
        {
            busy = true;
            RefreshAll();

            if (hotDice)
            {
                Sfx.Play(Sfx.Hot);
                fx.Burst(DiceCenter, Theme.Gold, 30, 90f);
                SetMessage("Sıcak zar! 6 zar yeniden.", Theme.Gold);
                yield return new WaitForSeconds(0.5f);
            }

            int atRisk = match.TurnPoints;
            bool bust = match.Roll();
            yield return AnimateRoll(bust ? -1 : match.DarkDieIndex, bust ? new HashSet<int>() : match.BurnedFaces());
            FlashJokers();

            if (match.DarkDieIndex >= 0 && !bust) fx.Flash(Theme.Blood, 0.3f);

            if (bust)
            {
                Sfx.Play(Sfx.Bust);
                fx.Flash(Theme.Blood, 0.5f);
                SetMessage(atRisk > 0 ? $"Battın! {atRisk} puan gitti." : "Battın! Puanlı zar yok.", Theme.Accent);
                yield return Shake();
                busy = false;
                RefreshAll();
                yield return AfterTurn(1.3f);
                yield break;
            }

            SetMessage(match.DarkDieIndex >= 0 ? "Puanlı zarları seç. Biri karanlıkta!" : "Puanlı zarları seç.", Theme.Ink);
            busy = false;
            RefreshAll();
        }

        private IEnumerator AfterTurn(float delay)
        {
            busy = true;
            RefreshAll();
            yield return new WaitForSeconds(delay);
            busy = false;

            if (match.Winner != null)
            {
                ShowGameOver();
                yield break;
            }

            if (match.Current == Side.Rakip) yield return BotTurn();
        }

        private IEnumerator BotTurn()
        {
            busy = true;
            foreach (PixelDie die in dice) die.Hide();
            Sfx.Play(Sfx.Drum, 0.9f);
            SetMessage($"{setup.Opponent} zarlarını sallıyor...", Theme.Muted);
            RefreshAll();
            yield return new WaitForSeconds(0.55f);

            int guard = 0;
            while (match.Current == Side.Rakip && match.Winner == null && guard++ < 60)
            {
                if (match.Phase == MatchPhase.NeedKeep)
                {
                    int[] keep = bot.ChooseKeep(match);
                    foreach (int i in keep) dice[i].SetSelected(true);
                    Sfx.Play(Sfx.Click, 0.7f);
                    yield return new WaitForSeconds(botStepDelay);

                    bool hot = keep.Length >= match.DiceLeft;
                    match.Keep(keep);
                    if (hot || match.DiceLeft == DiceMatch.DiceCount && keep.Length > 0 && match.CurrentRoll.Length > 0)
                    {
                        Sfx.Play(Sfx.Hot, 0.8f);
                        fx.Burst(DiceCenter, Theme.Accent, 24, 80f);
                        SetMessage($"{setup.Opponent} sıcak zar yakaladı!", Theme.Gold);
                    }
                    ShowRemainingDice();
                    RefreshAll();
                    yield return new WaitForSeconds(0.3f);
                    continue;
                }

                if (match.Phase == MatchPhase.RollOrBank && bot.ShouldBank(match))
                {
                    int points = match.TurnPoints;
                    match.Bank();
                    Sfx.Play(Sfx.Coin);
                    fx.Burst(BossBarCenter, Theme.Accent, 16, 55f);
                    foreach (PixelDie die in dice) die.Hide();
                    SetMessage($"{setup.Opponent} {points} puanı bastı.", Theme.Gold);
                    RefreshAll();
                    yield return new WaitForSeconds(1.1f);
                    break;
                }

                int atRisk = match.TurnPoints;
                int historyBefore = match.History.Count;
                bool bust = match.Roll();
                yield return AnimateRoll(-1, new HashSet<int>());

                if (bust)
                {
                    TurnRecord record = match.History.Count > historyBefore ? match.History[match.History.Count - 1] : null;
                    if (record != null && record.Outcome == TurnOutcome.BustSaved)
                    {
                        Sfx.Play(Sfx.Magic);
                        fx.Burst(BossCenter, Theme.Gold, 20, 60f);
                        SetMessage($"{setup.Opponent} battı ama zırhı {atRisk} puanı korudu!", Theme.Gold);
                    }
                    else
                    {
                        Sfx.Play(Sfx.Bust, 0.8f);
                        fx.Flash(Theme.TealDeep, 0.25f);
                        SetMessage(atRisk > 0 ? $"{setup.Opponent} battı! {atRisk} puan gitti." : $"{setup.Opponent} battı!", Theme.Teal);
                    }
                    RefreshAll();
                    yield return new WaitForSeconds(1.4f);
                    break;
                }

                SetMessage($"{setup.Opponent} düşünüyor...", Theme.Muted);
                RefreshAll();
                yield return new WaitForSeconds(0.25f);
            }

            busy = false;
            foreach (PixelDie die in dice) die.Hide();

            if (match.Winner != null)
            {
                ShowGameOver();
                yield break;
            }

            SetMessage("Sıra sende. Zar at!", Theme.Ink);
            RefreshAll();
        }

        private IEnumerator AnimateRoll(int darkIndex, ICollection<int> burned)
        {
            int[] values = match.LastRollValues;
            DieDef[] defs = match.LastRollDice;
            int x0 = DiceStartX(values.Length);

            for (int i = 0; i < dice.Length; i++)
            {
                if (i >= values.Length) dice[i].Hide();
            }

            Sfx.Play(Sfx.Rattle);
            const float stagger = 0.05f;
            for (int i = 0; i < values.Length; i++)
            {
                PixelUi.Place((RectTransform)dice[i].transform, x0 + i * DieStep, DiceY, PixelArt.DieSize, PixelArt.DieSize + 5);
                DieDef def = i < defs.Length ? defs[i] : ZarKatalogu.Kemik;
                StartCoroutine(dice[i].Tumble(def, values[i], i == darkIndex, burned.Contains(values[i]), rollDuration, i * stagger));
            }
            yield return new WaitForSeconds(rollDuration + stagger * values.Length + 0.15f);

            // Zarlar keçeye oturunca küçük toz bulutu.
            for (int i = 0; i < values.Length; i++)
            {
                fx.Burst(new Vector2(x0 + i * DieStep + PixelArt.DieSize / 2f, DiceY + PixelArt.DieSize + 2), Theme.Muted, 3, 25f);
            }
        }

        private void ShowRemainingDice()
        {
            int x0 = DiceStartX(match.CurrentRoll.Length);
            for (int i = 0; i < dice.Length; i++)
            {
                if (i < match.CurrentRoll.Length)
                {
                    PixelUi.Place((RectTransform)dice[i].transform, x0 + i * DieStep, DiceY, PixelArt.DieSize, PixelArt.DieSize + 5);
                    dice[i].Show(match.CurrentDice[i], match.CurrentRoll[i]);
                }
                else
                {
                    dice[i].Hide();
                }
            }
        }

        private static int DiceStartX(int count) => PixelStage.ViewW / 2 - (count * DieStep - (DieStep - PixelArt.DieSize)) / 2;

        private IEnumerator Shake()
        {
            RectTransform root = panel;
            Vector2Int[] offsets = { new Vector2Int(4, 2), new Vector2Int(-4, -1), new Vector2Int(3, -2), new Vector2Int(-3, 2), new Vector2Int(2, 1), new Vector2Int(-1, -1), new Vector2Int(1, 0), Vector2Int.zero };
            foreach (Vector2Int d in offsets)
            {
                root.anchoredPosition = d;
                yield return new WaitForSeconds(0.035f);
            }
            root.anchoredPosition = Vector2.zero;
        }

        /// <summary>Sıra kimdeyse onun portre nişindeki ışık nefes alır; diğerininki söner.</summary>
        private void PulseTurnGlow()
        {
            if (bossGlow == null || match == null) return;
            bool kamTurn = match.Current == Side.Kam && match.Winner == null;
            bool bossTurn = match.Current == Side.Rakip && match.Winner == null;
            float breath = 0.5f + Mathf.Sin(Time.time * 2.4f) * 0.15f;
            bossGlow.color = bossGlow.color.WithAlpha(Mathf.Round((bossTurn ? breath : 0.22f) * 20f) / 20f);
            kamGlow.color = kamGlow.color.WithAlpha(Mathf.Round((kamTurn ? breath : 0.22f) * 20f) / 20f);
        }

        // ---------------------------------------------------------------- Görünüm

        private int SelectionScore()
        {
            if (selection.Count == 0) return FarkleScoring.Invalid;
            return match.PreviewKeep(selection);
        }

        private void RefreshAll()
        {
            if (match == null) return;

            bool kamTurn = match.Current == Side.Kam && match.Winner == null;
            bossBar.Set(match.Score(Side.Rakip), match.Target, !kamTurn && match.Winner == null);
            kamBar.Set(match.Score(Side.Kam), match.Target, kamTurn);

            bool playerKeeping = PlayerCanAct && match.Phase == MatchPhase.NeedKeep;
            if (playerKeeping)
            {
                HashSet<int> burned = match.BurnedFaces();
                for (int i = 0; i < match.CurrentRoll.Length; i++)
                {
                    dice[i].Show(match.CurrentDice[i], match.CurrentRoll[i], i == match.DarkDieIndex, burned.Contains(match.CurrentRoll[i]), selection.Contains(i));
                }
            }
            foreach (PixelDie die in dice) die.SetInteractable(playerKeeping);

            int preview = playerKeeping ? SelectionScore() : FarkleScoring.Invalid;
            string who = match.Current == Side.Kam ? "Tur puanın" : $"{setup.Opponent}";
            string kept = match.KeptThisTurn.Count > 0 ? "\nAyrılan: " + string.Join(" ", match.KeptThisTurn.Select(v => v == 0 ? "J" : v.ToString())) : "";
            string pick = !playerKeeping || selection.Count == 0 ? "" : preview > 0 ? $"   +{preview}" : "   (puan yok)";
            turnInfo.Text = $"{who}: {match.TurnPoints}{pick}{kept}";
            turnInfo.color = playerKeeping && selection.Count > 0 && preview <= 0 ? Theme.Accent : Theme.Ink;

            HashSet<int> burnedNow = match.BurnedFaces();
            burnedInfo.Text = burnedNow.Count > 0 && match.Current == Side.Kam ? $"Yanan yüz: {string.Join(", ", burnedNow)}" : "";

            bool canRoll = PlayerCanAct && (match.Phase == MatchPhase.NeedRoll || match.Phase == MatchPhase.NeedKeep && preview > 0);
            bool canBank = PlayerCanAct && match.Phase == MatchPhase.NeedKeep && preview > 0;
            rollButton.interactable = canRoll;
            bankButton.interactable = canBank;

            int diceAfter = match.DiceLeft - selection.Count;
            rollLabel.Text = match.Phase == MatchPhase.NeedKeep && PlayerCanAct
                ? (diceAfter <= 0 ? "AYIR, 6 ZAR AT" : $"AYIR, {diceAfter} ZAR AT")
                : $"AT ({match.DiceLeft} ZAR)";
        }

        private void SetMessage(string text, Color color)
        {
            message.Text = text;
            message.color = color;
        }

        private void ShowGameOver()
        {
            bool won = match.Winner == Side.Kam;
            Sfx.Play(won ? Sfx.Win : Sfx.Lose);
            if (won)
            {
                fx.Burst(BossCenter, Theme.Gold, 30, 100f);
                fx.Burst(BossCenter, Theme.Teal, 18, 70f);
            }
            else
            {
                fx.Flash(Theme.Blood, 0.7f);
            }
            overlay.SetActive(true);
            overlayTitle.Text = won ? $"{setup.Opponent} yenildi!" : $"{setup.Opponent} kazandı";
            overlayTitle.color = won ? Theme.Teal : Theme.Accent;
            string after = !won ? setup.Lines?.Taunt ?? "Erlik bir canını aldı."
                : setup.Lines != null ? setup.Lines.Defeated
                : $"+{setup.RewardKut} Kut";
            overlayText.Text = $"{match.Score(Side.Kam)} - {match.Score(Side.Rakip)}\n{after}";
            foreach (PixelDie die in dice) die.Hide();
            RefreshAll();
            message.Text = "";
            turnInfo.Text = "";
            burnedInfo.Text = "";
        }

        private static readonly System.Globalization.CultureInfo Turkish = new System.Globalization.CultureInfo("tr-TR");

        private static string Upper(string text) => text.ToUpper(Turkish);

        private static string DescribeSet(IReadOnlyList<DieDef> set) =>
            string.Join(", ", set.GroupBy(d => d.Name).Select(g => g.Count() + " " + g.Key));

        /// <summary>Jokerlerin bıraktığı notları altın renkli satırda gösterir.</summary>
        private void FlashJokers()
        {
            List<string> notes = jokers.SelectMany(j => j.TakeNotices()).ToList();
            if (notes.Count == 0) return;
            Sfx.Play(Sfx.Magic, 0.8f);
            jokerNote.Text = string.Join("   ", notes);
            jokerNoteUntil = Time.time + 2.5f;
        }

        private static string DescribeJokers(IReadOnlyList<JokerModifier> active, IReadOnlyList<string> sealedIds)
        {
            var parts = active.Select(j => j.Def.Name + (j.Level > 1 ? " II" : "")).ToList();
            if (sealedIds != null) parts.AddRange(sealedIds.Where(Jokerler.Exists).Select(id => Jokerler.ById(id).Name + " (mühürlü)"));
            return parts.Count == 0 ? "" : "JOKER: " + string.Join(", ", parts);
        }

        private void OnOverlayContinue()
        {
            if (match == null || match.Winner == null) return;
            if (onFinished == null)
            {
                NewMatch();
                return;
            }

            Action<bool> callback = onFinished;
            onFinished = null;
            overlay.SetActive(false);
            callback(match.Winner == Side.Kam);
        }

        // ---------------------------------------------------------------- Kurulum

        private void BuildUi()
        {
            panel = PixelUi.Node(stage.Root, "MasaView", 0, 0, PixelStage.ViewW, PixelStage.ViewH);
            Transform root = panel;

            PixelUi.Image(root, "Background", PixelArt.Whole("bg_erlik_salonu"), 0, 0, PixelStage.ViewW, PixelStage.ViewH);
            fx = MasaFx.CreateBack(root);

            // Üst şerit: can/kut (sol), kat adı (orta).
            Plaque(root, "StatusPlaque", 4, 2, 108, 20, Theme.PanelLine);
            statusLabel = PixelUi.Label(root, "Status", "", 8, 4, 100, 16, Theme.Gold, Align.Center, PixelUi.Body, TextShadow.Drop, vCenter: true);
            Plaque(root, "FloorPlaque", 116, 2, 248, 20, Theme.PanelLine);
            floorLabel = PixelUi.Label(root, "FloorLabel", "", 120, 4, 240, 16, Theme.Gold, Align.Center, PixelUi.Body, TextShadow.Drop, vCenter: true);

            // Kat beyi: masanın karşısında, tahtın önünde; kızıl güneş başının üstünde kalır.
            Plaque(root, "BossInfo", 56, 48, 150, 66, Theme.Blood);
            bossName = PixelUi.Label(root, "BossName", "", 60, 52, 140, 26, Theme.Accent, Align.Right, 2);
            bossHack = PixelUi.Label(root, "BossHack", "", 60, 71, 141, 40, Theme.Ink, Align.Right);
            Plaque(root, "BossScorePlaque", 274, 48, 150, 66, Theme.Blood);
            PixelUi.Label(root, "BossScoreTitle", "PUANI", 280, 51, 138, 13, Theme.Muted);
            bossBar = PixelUi.Bar(root, "BossScore", 280, 66, 138, Theme.Blood);
            bossSet = PixelUi.Label(root, "BossSet", "", 280, 82, 140, 28, Theme.Muted);
            bossGlow = PortraitNiche(root, "Boss", 204, 42, Theme.Blood, out bossPortrait);

            // Masa ortası: mesaj, zarlar, tur puanı.
            // Resimli zeminin üstündeki yazılar konturlu: keçe ve oymaların üstünde de okunsun.
            jokerNote = PixelUi.Label(root, "JokerNote", "", 110, 118, 260, 15, Theme.Gold, Align.Center, PixelUi.Body, TextShadow.Outline);
            PixelUi.Image(root, "MessageStrip", PixelArt.Pixel, 120, 136, 240, 20, Theme.Night.WithAlpha(0.72f));
            message = PixelUi.Label(root, "Message", "", 124, 137, 232, 18, Theme.Ink, Align.Center, PixelUi.Large, TextShadow.Outline, vCenter: true);
            for (int i = 0; i < dice.Length; i++) dice[i] = PixelDie.Create(root, i, DiceStartX(6) + i * DieStep, DiceY, OnDieClicked);
            turnInfo = PixelUi.Label(root, "TurnInfo", "", 208, 200, 142, 26, Theme.Gold, Align.Center, PixelUi.Large, TextShadow.Outline);
            burnedInfo = PixelUi.Label(root, "BurnedInfo", "", 208, 226, 142, 14, Theme.Accent, Align.Center, PixelUi.Body, TextShadow.Outline);
            string hint = PixelStage.IsTouchDevice ? "Zarlara dokunarak seç" : "1-6 seç   Boşluk at\nEnter bas";
            PixelUi.Label(root, "Hint", hint, 208, 242, 142, 26, Theme.DieFace, Align.Center, PixelUi.Body, TextShadow.Outline);

            // Kam (sol alt) ve jokerleri.
            jokerStrip = PixelUi.Label(root, "Jokers", "", 6, 180, 340, 14, Theme.Teal, Align.Left, PixelUi.Body, TextShadow.Outline);
            Plaque(root, "KamPlaque", 4, 195, 200, 72, Theme.TealDeep);
            kamGlow = PortraitNiche(root, "Kam", 4, 195, Theme.Teal, out UnityEngine.UI.Image kamPortrait, framed: false);
            Portraits.Apply(kamPortrait, "kam");
            PixelUi.Label(root, "KamName", "KAM", 78, 199, 122, 26, Theme.Teal, Align.Left, 2);
            kamSet = PixelUi.Label(root, "KamSet", "", 78, 221, 124, 26, Theme.Muted);
            kamBar = PixelUi.Bar(root, "KamScore", 78, 248, 120, Theme.Teal);

            // Düğmeler (sağ alt): parmak boyunda.
            Plaque(root, "ButtonPlaque", 352, 199, 124, 68, Theme.PanelLine);
            rollButton = PixelUi.Button(root, "RollButton", "AT", 357, 203, 114, 30, Theme.Accent, Theme.Night, OnRollPressed, out rollLabel);
            bankButton = PixelUi.Button(root, "BankButton", "BAS", 357, 236, 114, 28, Theme.Teal, Theme.Night, OnBankPressed, out PixelText bankLabel);
            rollLabel.Configure(2f, Align.Center, TextShadow.None, 1f, vCenter: true);
            bankLabel.Configure(2f, Align.Center, TextShadow.None, 1f, vCenter: true);

            fx.BuildFront(root);
            BuildOverlay(root);
        }

        private static UnityEngine.UI.Image Plaque(Transform root, string name, int x, int y, int w, int h, Color line) =>
            PixelUi.Image(root, name, PixelArt.BoneFrame(line), x, y, w, h, sliced: true);

        /// <summary>
        /// 72x72 portre nişi: koyu zemin, karakter renginde nefes alan ışık, üstte portre.
        /// framed=false ise çerçeveyi zaten bir plakanın içinde olduğu için çizmez. Işık görselini döndürür.
        /// </summary>
        private static UnityEngine.UI.Image PortraitNiche(Transform root, string name, int x, int y, Color glow,
            out UnityEngine.UI.Image portrait, bool framed = true)
        {
            if (framed) Plaque(root, name + "Frame", x, y, 72, 72, glow);
            PixelUi.Image(root, name + "Niche", PixelArt.Pixel, x + 4, y + 4, 64, 64, Theme.Night.WithAlpha(0.9f));
            UnityEngine.UI.Image light = PixelUi.Image(root, name + "Glow", PixelArt.Glow(64), x + 4, y + 8, 64, 64, glow.WithAlpha(0.3f));
            portrait = PixelUi.Image(root, name + "Portrait", null, x + 4, y + 4, 64, 64);
            return light;
        }

        private void BuildOverlay(Transform root)
        {
            overlay = PixelUi.Image(root, "GameOver", PixelArt.Pixel, 0, 0, PixelStage.ViewW, PixelStage.ViewH, Theme.Night.WithAlpha(0.97f)).gameObject;
            overlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            overlayTitle = PixelUi.Label(overlay.transform, "Title", "", 0, 80, PixelStage.ViewW, 40, Theme.Teal, Align.Center, 3);
            overlayText = PixelUi.Label(overlay.transform, "Text", "", 40, 124, 400, 40, Theme.Ink, Align.Center, PixelUi.Large);
            PixelUi.Button(overlay.transform, "ContinueButton", "YENİ MASA", 160, 176, 160, 28, Theme.Ink, Theme.Night, OnOverlayContinue, out overlayButtonLabel);
            overlay.SetActive(false);
        }
    }
}
