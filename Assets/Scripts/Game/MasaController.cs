using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Content;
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
        private const int DiceY = 142;
        private const int DieStep = 36;

        private static readonly string[] PortraitIds = { "karas", "matir", "singay", "komur", "badis", "yabas", "temir", "ucar", "kerey", "erlik" };

        [SerializeField, Range(1, 10)] private int floor = 1;
        [Tooltip("0 = her masada rastgele")]
        [SerializeField] private int seed;
        [SerializeField] private float botStepDelay = 0.7f;
        [SerializeField] private float rollDuration = 0.5f;

        private readonly List<int> selection = new List<int>();
        private readonly PixelDie[] dice = new PixelDie[DiceMatch.DiceCount];

        private DiceMatch match;
        private ZarBot bot;
        private BossInfo boss;
        private bool busy;

        private PixelStage stage;
        private PixelUi.ScoreBar bossBar;
        private PixelUi.ScoreBar kamBar;
        private UnityEngine.UI.Image bossPortrait;
        private PixelText floorLabel;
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

        public DiceMatch Match => match;
        public bool Busy => busy;

        private bool PlayerCanAct => !busy && match != null && match.Winner == null && match.Current == Side.Kam;

        private void Awake()
        {
            Sfx.Init(gameObject);
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            BuildUi();
        }

        private void Start() => NewMatch();

        public void NewMatch()
        {
            StopAllCoroutines();
            busy = false;
            selection.Clear();

            int matchSeed = seed != 0 ? seed : Environment.TickCount;
            boss = SampleContent.Bosses[floor - 1];
            int target = KatBeyiHileleri.TargetForFloor(Mathf.Min(floor, 9), boss: true);
            match = DiceMatch.Create(matchSeed, target, new[] { KatBeyiHileleri.ForFloor(floor) },
                rakipSet: ZarKatalogu.Set(boss.DiceIds.ToArray()));
            bot = new ZarBot();

            floorLabel.Text = floor <= 9 ? $"KAT {floor}/9 - {Upper(boss.Theme)}" : "ERLİK'İN SARAYI";
            bossName.Text = Upper(boss.Name);
            bossHack.Text = boss.Hack ?? "";
            SetPortrait(bossPortrait, PortraitIds[floor - 1]);
            kamSet.Text = "Zar setin: " + DescribeSet(match.Set(Side.Kam));
            overlay.SetActive(false);

            foreach (PixelDie die in dice) die.Hide();
            SetMessage("Sıra sende. Zar at!", Theme.Ink);
            RefreshAll();
        }

        // ---------------------------------------------------------------- Girdi

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || match == null) return;

            if (match.Winner != null)
            {
                if (keyboard.rKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame) NewMatch();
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
                hot = selection.Count >= match.DiceLeft;
                match.Keep(selection.ToArray());
                selection.Clear();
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
            int points = match.TurnPoints;
            match.Bank();

            Sfx.Play(Sfx.Coin);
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
                SetMessage("Sıcak zar! 6 zar yeniden.", Theme.Gold);
                yield return new WaitForSeconds(0.5f);
            }

            int atRisk = match.TurnPoints;
            bool bust = match.Roll();
            yield return AnimateRoll(bust ? -1 : match.DarkDieIndex, bust ? new HashSet<int>() : match.BurnedFaces());

            if (bust)
            {
                Sfx.Play(Sfx.Bust);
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
            SetMessage($"{boss.Name} zarlarını sallıyor…", Theme.Muted);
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
                        SetMessage($"{boss.Name} sıcak zar yakaladı!", Theme.Gold);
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
                    foreach (PixelDie die in dice) die.Hide();
                    SetMessage($"{boss.Name} {points} puanı bastı.", Theme.Gold);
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
                        SetMessage($"{boss.Name} battı ama zırhı {atRisk} puanı korudu!", Theme.Gold);
                    }
                    else
                    {
                        Sfx.Play(Sfx.Bust, 0.8f);
                        SetMessage(atRisk > 0 ? $"{boss.Name} battı! {atRisk} puan gitti." : $"{boss.Name} battı!", Theme.Teal);
                    }
                    RefreshAll();
                    yield return new WaitForSeconds(1.4f);
                    break;
                }

                SetMessage($"{boss.Name} düşünüyor…", Theme.Muted);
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
            RectTransform root = stage.Root;
            int[] offsets = { 3, -3, 2, -2, 1, -1, 0 };
            foreach (int dx in offsets)
            {
                root.anchoredPosition = new Vector2(dx, 0);
                yield return new WaitForSeconds(0.035f);
            }
            root.anchoredPosition = Vector2.zero;
        }

        // ---------------------------------------------------------------- Görünüm

        private int SelectionScore()
        {
            if (selection.Count == 0) return FarkleScoring.Invalid;
            return FarkleScoring.Score(FarkleScoring.Values(match.CurrentRoll, selection), match.BurnedFaces());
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
            string who = match.Current == Side.Kam ? "Tur puanın" : $"{boss.Name}";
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
            overlay.SetActive(true);
            overlayTitle.Text = won ? $"{boss.Name} yenildi!" : $"{boss.Name} kazandı";
            overlayTitle.color = won ? Theme.Teal : Theme.Accent;
            overlayText.Text = won
                ? $"{match.Score(Side.Kam)} - {match.Score(Side.Rakip)}\nKıl köprüden bir kat aşağı inebilirsin."
                : $"{match.Score(Side.Kam)} - {match.Score(Side.Rakip)}\nErlik bir canını aldı.";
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

        private static void SetPortrait(UnityEngine.UI.Image target, string id)
        {
            Texture2D tex = Resources.Load<Texture2D>("Art/portre_" + id);
            bool found = tex != null;
            target.sprite = PixelArt.Whole(found ? "portre_" + id : "portre_karas");
            target.color = found ? Color.white : new Color(0.12f, 0.1f, 0.1f);
        }

        // ---------------------------------------------------------------- Kurulum

        private void BuildUi()
        {
            stage = PixelStage.Create(transform);
            Transform root = stage.Root;

            PixelUi.Image(root, "Background", PixelArt.Whole("bg_erlik_salonu"), 0, 0, PixelStage.ViewW, PixelStage.ViewH);

            // Kat beyi (sol üst)
            PixelUi.Panel(root, "BossPanel", 4, 4, 204, 84);
            PixelUi.Image(root, "BossFrame", PixelArt.Pixel, 8, 8, 66, 66, Theme.Blood);
            bossPortrait = PixelUi.Image(root, "BossPortrait", null, 9, 9, 64, 64);
            bossName = PixelUi.Label(root, "BossName", "", 78, 8, 128, 26, Theme.Accent, Align.Left, 2);
            bossHack = PixelUi.Label(root, "BossHack", "", 78, 32, 126, 36, Theme.Muted);
            bossBar = PixelUi.Bar(root, "BossScore", 78, 70, 126, Theme.Blood);

            floorLabel = PixelUi.Label(root, "FloorLabel", "", 260, 6, 216, 13, Theme.Gold, Align.Right);
            PixelUi.Label(root, "Hint", "1-6: seç   Boşluk: at   Enter: bas", 260, 18, 216, 13, Theme.Muted, Align.Right);

            // Kam (sol alt)
            PixelUi.Panel(root, "KamPanel", 4, 182, 204, 84);
            PixelUi.Image(root, "KamFrame", PixelArt.Pixel, 8, 186, 66, 66, Theme.TealDeep);
            UnityEngine.UI.Image kamPortrait = PixelUi.Image(root, "KamPortrait", null, 9, 187, 64, 64);
            SetPortrait(kamPortrait, "kam");
            PixelUi.Label(root, "KamName", "KAM", 78, 186, 128, 26, Theme.Teal, Align.Left, 2);
            kamSet = PixelUi.Label(root, "KamSet", "", 78, 212, 126, 26, Theme.Muted);
            kamBar = PixelUi.Bar(root, "KamScore", 78, 248, 126, Theme.Teal);

            // Masa ortası
            PixelUi.Image(root, "MessageStrip", PixelArt.Pixel, 120, 120, 240, 15, Theme.Night.WithAlpha(0.7f));
            message = PixelUi.Label(root, "Message", "", 120, 121, 240, 13, Theme.Ink, Align.Center);
            for (int i = 0; i < dice.Length; i++) dice[i] = PixelDie.Create(root, i, DiceStartX(6) + i * DieStep, DiceY, OnDieClicked);
            turnInfo = PixelUi.Label(root, "TurnInfo", "", 212, 184, 142, 24, Theme.Ink, Align.Center);
            burnedInfo = PixelUi.Label(root, "BurnedInfo", "", 212, 208, 142, 13, Theme.Accent, Align.Center);

            // Düğmeler (sağ alt)
            PixelUi.Panel(root, "ButtonPanel", 356, 206, 120, 60);
            rollButton = PixelUi.Button(root, "RollButton", "AT", 360, 210, 112, 24, Theme.Accent, Theme.Night, OnRollPressed, out rollLabel);
            bankButton = PixelUi.Button(root, "BankButton", "BAS", 360, 238, 112, 24, Theme.Teal, Theme.Night, OnBankPressed, out _);

            BuildOverlay(root);
        }

        private void BuildOverlay(Transform root)
        {
            overlay = PixelUi.Image(root, "GameOver", PixelArt.Pixel, 0, 0, PixelStage.ViewW, PixelStage.ViewH, Theme.Night.WithAlpha(0.97f)).gameObject;
            overlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            overlayTitle = PixelUi.Label(overlay.transform, "Title", "", 0, 80, PixelStage.ViewW, 40, Theme.Teal, Align.Center, 3);
            overlayText = PixelUi.Label(overlay.transform, "Text", "", 60, 126, 360, 30, Theme.Ink, Align.Center);
            PixelUi.Button(overlay.transform, "AgainButton", "YENİ MASA", 180, 172, 120, 24, Theme.Ink, Theme.Night, NewMatch, out _);
            overlay.SetActive(false);
        }
    }
}
