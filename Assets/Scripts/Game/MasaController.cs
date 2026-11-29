using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Content;
using ErlikMasasi.Game.UI;
using ErlikMasasi.Zar;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ErlikMasasi.Game
{
    /// <summary>
    /// Tek bir bas-kalk masası: Kam (oyuncu) kat beyine karşı. Arayüzü çalışma anında kurar.
    /// Klavye: Boşluk = at, Enter = bas, 1-6 = zar seç, R = (maç bitince) yeni masa.
    /// </summary>
    public sealed class MasaController : MonoBehaviour
    {
        private const int MaxKeptShown = 18;
        private const float DieSize = 150f;
        private const float DieGap = 40f;

        [SerializeField, Range(1, 10)] private int floor = 1;
        [Tooltip("0 = her masada rastgele")]
        [SerializeField] private int seed;
        [SerializeField] private float botStepDelay = 0.75f;
        [SerializeField] private float rollDuration = 0.45f;

        private readonly List<int> selection = new List<int>();
        private readonly DieView[] dice = new DieView[DiceMatch.DiceCount];
        private readonly DieView[] keptDice = new DieView[MaxKeptShown];

        private DiceMatch match;
        private ZarBot bot;
        private BossInfo boss;
        private bool busy;

        private ScoreBar bossBar;
        private ScoreBar kamBar;
        private TextMeshProUGUI floorLabel;
        private TextMeshProUGUI bossName;
        private TextMeshProUGUI bossHack;
        private TextMeshProUGUI message;
        private TextMeshProUGUI turnInfo;
        private TextMeshProUGUI burnedInfo;
        private TextMeshProUGUI keptCaption;
        private UnityEngine.UI.Button rollButton;
        private UnityEngine.UI.Button bankButton;
        private TextMeshProUGUI rollLabel;
        private GameObject overlay;
        private TextMeshProUGUI overlayTitle;
        private TextMeshProUGUI overlayText;

        public DiceMatch Match => match;
        public bool Busy => busy;

        private bool PlayerCanAct => !busy && match != null && match.Winner == null && match.Current == Side.Kam;

        private void Awake()
        {
            BuildUi();
        }

        private void Start()
        {
            NewMatch();
        }

        public void NewMatch()
        {
            StopAllCoroutines();
            busy = false;
            selection.Clear();

            int matchSeed = seed != 0 ? seed : Environment.TickCount;
            boss = SampleContent.Bosses[floor - 1];
            int target = KatBeyiHileleri.TargetForFloor(Mathf.Min(floor, 9), boss: true);
            match = DiceMatch.Create(matchSeed, target, new[] { KatBeyiHileleri.ForFloor(floor) });
            bot = new ZarBot();

            floorLabel.text = floor <= 9 ? $"KAT {floor} / 9  ·  {boss.Theme.ToUpperInvariant()}" : "ERLİK'İN SARAYI";
            bossName.text = boss.Name.ToUpperInvariant();
            bossHack.text = boss.Hack ?? "";
            overlay.SetActive(false);

            foreach (DieView die in dice) die.Hide();
            SetMessage("Sıra sende. Zar at.", Theme.Ink);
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
            StartCoroutine(dice[index].Pop(1.08f, 0.1f));
            RefreshAll();
        }

        public void OnRollPressed()
        {
            if (!PlayerCanAct) return;

            if (match.Phase == MatchPhase.NeedKeep)
            {
                if (SelectionScore() <= 0) return;
                match.Keep(selection.ToArray());
                selection.Clear();
            }
            else if (match.Phase != MatchPhase.NeedRoll)
            {
                return;
            }

            StartCoroutine(PlayerRoll());
        }

        public void OnBankPressed()
        {
            if (!PlayerCanAct || match.Phase != MatchPhase.NeedKeep || SelectionScore() <= 0) return;

            match.Keep(selection.ToArray());
            selection.Clear();
            int points = match.TurnPoints;
            match.Bank();

            foreach (DieView die in dice) die.Hide();
            SetMessage($"{points} puan kasada.", Theme.Teal);
            RefreshAll();
            StartCoroutine(AfterTurn(0.8f));
        }

        // ---------------------------------------------------------------- Akış

        private IEnumerator PlayerRoll()
        {
            busy = true;
            RefreshAll();

            int atRisk = match.TurnPoints;
            bool bust = match.Roll();
            yield return AnimateRoll(match.LastRollValues, bust ? -1 : match.DarkDieIndex, bust ? new HashSet<int>() : match.BurnedFaces());

            if (bust)
            {
                SetMessage(atRisk > 0 ? $"Battın! {atRisk} puan gitti." : "Battın! Puanlı zar yok.", Theme.Accent);
                yield return Shake(message.rectTransform);
                busy = false;
                RefreshAll();
                yield return AfterTurn(1.4f);
                yield break;
            }

            SetMessage(match.DarkDieIndex >= 0 ? "Puanlı zarları seç. Karanlıktaki zarı göremiyorsun." : "Puanlı zarları seç.", Theme.Ink);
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
            foreach (DieView die in dice) die.Hide();
            SetMessage($"{boss.Name} oynuyor…", Theme.Muted);
            RefreshAll();
            yield return new WaitForSeconds(0.5f);

            int guard = 0;
            while (match.Current == Side.Rakip && match.Winner == null && guard++ < 60)
            {
                if (match.Phase == MatchPhase.NeedKeep)
                {
                    int[] keep = bot.ChooseKeep(match);
                    foreach (int i in keep) dice[i].SetSelected(true);
                    yield return new WaitForSeconds(botStepDelay);
                    match.Keep(keep);
                    RefreshAll();
                    yield return new WaitForSeconds(0.35f);
                    continue;
                }

                if (match.Phase == MatchPhase.RollOrBank && bot.ShouldBank(match))
                {
                    int points = match.TurnPoints;
                    match.Bank();
                    foreach (DieView die in dice) die.Hide();
                    SetMessage($"{boss.Name} {points} puanı bastı.", Theme.Gold);
                    RefreshAll();
                    yield return new WaitForSeconds(1.1f);
                    break;
                }

                int atRisk = match.TurnPoints;
                int historyBefore = match.History.Count;
                bool bust = match.Roll();
                yield return AnimateRoll(match.LastRollValues, -1, new HashSet<int>());

                if (bust)
                {
                    TurnRecord record = match.History.Count > historyBefore ? match.History[match.History.Count - 1] : null;
                    if (record != null && record.Outcome == TurnOutcome.BustSaved)
                        SetMessage($"{boss.Name} battı ama demir zırhı {atRisk} puanı korudu!", Theme.Gold);
                    else
                        SetMessage(atRisk > 0 ? $"{boss.Name} battı! {atRisk} puan gitti." : $"{boss.Name} battı!", Theme.Teal);
                    RefreshAll();
                    yield return new WaitForSeconds(1.4f);
                    break;
                }

                RefreshAll();
                yield return new WaitForSeconds(0.3f);
            }

            busy = false;
            foreach (DieView die in dice) die.Hide();

            if (match.Winner != null)
            {
                ShowGameOver();
                yield break;
            }

            SetMessage("Sıra sende. Zar at.", Theme.Ink);
            RefreshAll();
        }

        private IEnumerator AnimateRoll(int[] values, int darkIndex, ICollection<int> burned)
        {
            for (int i = 0; i < dice.Length; i++)
            {
                if (i >= values.Length) dice[i].Hide();
            }

            float stagger = 0.05f;
            for (int i = 0; i < values.Length; i++)
            {
                StartCoroutine(dice[i].RollTo(values[i], i == darkIndex, burned.Contains(values[i]), rollDuration, i * stagger));
            }
            yield return new WaitForSeconds(rollDuration + stagger * values.Length + 0.2f);
        }

        private IEnumerator Shake(RectTransform target)
        {
            Vector2 origin = target.anchoredPosition;
            float t = 0;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                target.anchoredPosition = origin + new Vector2(Mathf.Sin(t * 70f) * 14f * (1 - t / 0.35f), 0);
                yield return null;
            }
            target.anchoredPosition = origin;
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

            bossBar.Set(match.Score(Side.Rakip), match.Target, match.Current == Side.Rakip && match.Winner == null);
            kamBar.Set(match.Score(Side.Kam), match.Target, match.Current == Side.Kam && match.Winner == null);

            bool showRoll = match.CurrentRoll.Length > 0 && !busy || match.Current == Side.Rakip && match.CurrentRoll.Length > 0;
            if (showRoll && match.Winner == null)
            {
                HashSet<int> burned = match.BurnedFaces();
                for (int i = 0; i < dice.Length; i++)
                {
                    if (i < match.CurrentRoll.Length)
                    {
                        bool isDark = match.Current == Side.Kam && i == match.DarkDieIndex;
                        dice[i].Show(match.CurrentRoll[i], isDark, burned.Contains(match.CurrentRoll[i]));
                        dice[i].SetSelected(match.Current == Side.Kam && selection.Contains(i));
                    }
                    else
                    {
                        dice[i].Hide();
                    }
                }
            }

            bool playerKeeping = PlayerCanAct && match.Phase == MatchPhase.NeedKeep;
            foreach (DieView die in dice) die.SetInteractable(playerKeeping);

            IReadOnlyList<int> kept = match.KeptThisTurn;
            for (int i = 0; i < keptDice.Length; i++)
            {
                if (i < kept.Count) keptDice[i].Show(kept[i]);
                else keptDice[i].Hide();
            }
            keptCaption.gameObject.SetActive(kept.Count > 0);

            int preview = playerKeeping ? SelectionScore() : FarkleScoring.Invalid;
            string who = match.Current == Side.Kam ? "Tur puanın" : $"{boss.Name} tur puanı";
            string selectionText = !playerKeeping || selection.Count == 0 ? ""
                : preview > 0 ? $"   <color=#3fb8a0>+{preview} seçili</color>"
                : "   <color=#e85a66>seçim puan yapmıyor</color>";
            turnInfo.text = $"{who}: <b>{match.TurnPoints}</b>{selectionText}";

            HashSet<int> burnedNow = match.BurnedFaces();
            burnedInfo.text = burnedNow.Count > 0 && match.Current == Side.Kam ? $"Yanan yüz: {string.Join(", ", burnedNow)} (puan yazmaz)" : "";

            bool canRoll = PlayerCanAct && (match.Phase == MatchPhase.NeedRoll || match.Phase == MatchPhase.NeedKeep && preview > 0);
            bool canBank = PlayerCanAct && match.Phase == MatchPhase.NeedKeep && preview > 0;
            rollButton.interactable = canRoll;
            bankButton.interactable = canBank;

            int diceAfter = match.DiceLeft - selection.Count;
            rollLabel.text = match.Phase == MatchPhase.NeedKeep && PlayerCanAct
                ? (diceAfter <= 0 ? "AYIR · 6 ZAR AT" : $"AYIR · {diceAfter} ZAR AT")
                : $"AT ({match.DiceLeft} ZAR)";
        }

        private void SetMessage(string text, Color color)
        {
            message.text = text;
            message.color = color;
        }

        private void ShowGameOver()
        {
            bool won = match.Winner == Side.Kam;
            overlay.SetActive(true);
            overlayTitle.text = won ? $"{boss.Name} yenildi!" : $"{boss.Name} kazandı";
            overlayTitle.color = won ? Theme.Teal : Theme.Accent;
            overlayText.text = won
                ? $"{match.Score(Side.Kam)} - {match.Score(Side.Rakip)}\nKıl köprüden bir kat aşağı inebilirsin."
                : $"{match.Score(Side.Kam)} - {match.Score(Side.Rakip)}\nErlik bir canını aldı.";
            foreach (DieView die in dice) die.Hide();
            RefreshAll();
        }

        // ---------------------------------------------------------------- Kurulum

        private void BuildUi()
        {
            UiFactory.EnsureEventSystem();
            Canvas canvas = UiFactory.CreateCanvas("MasaCanvas");
            canvas.transform.SetParent(transform, false);
            Transform root = canvas.transform;

            UnityEngine.UI.Image background = UiFactory.Rect("Background", root).gameObject.AddComponent<UnityEngine.UI.Image>();
            background.color = Theme.Background;
            background.raycastTarget = false;
            background.rectTransform.Stretch();

            UnityEngine.UI.Image table = UiFactory.Panel("Table", root, Theme.PanelLine);
            table.rectTransform.Stretch(160, 160, 260, 250);
            UnityEngine.UI.Image tableFelt = UiFactory.Panel("TableFelt", table.transform, Theme.Felt);
            tableFelt.rectTransform.Stretch(4, 4, 4, 4);

            floorLabel = UiFactory.Label("FloorLabel", root, "", 22, Theme.Muted, TextAlignmentOptions.TopLeft);
            floorLabel.characterSpacing = 8;
            floorLabel.rectTransform.Place(new Vector2(0, 1), new Vector2(48, -36), new Vector2(700, 40));

            TextMeshProUGUI hint = UiFactory.Label("Hint", root, "Boşluk: at   ·   Enter: bas   ·   1-6: zar seç", 20, Theme.Muted, TextAlignmentOptions.BottomRight);
            hint.rectTransform.Place(new Vector2(1, 0), new Vector2(-48, 28), new Vector2(800, 36));

            // Kat beyi (üst)
            bossName = UiFactory.Label("BossName", root, "", 58, Theme.Accent, TextAlignmentOptions.Top, FontStyles.Bold);
            bossName.characterSpacing = 6;
            bossName.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(1000, 70));
            bossHack = UiFactory.Label("BossHack", root, "", 24, Theme.Muted, TextAlignmentOptions.Top);
            bossHack.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(1100, 64));
            bossBar = ScoreBar.Create(root, "BossScore", new Vector2(0.5f, 1), new Vector2(0, -170), Theme.Accent);

            // Zarlar (orta)
            RectTransform diceRow = UiFactory.Rect("DiceRow", root);
            float rowWidth = DiceMatch.DiceCount * DieSize + (DiceMatch.DiceCount - 1) * DieGap;
            diceRow.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(rowWidth, DieSize));
            for (int i = 0; i < dice.Length; i++)
            {
                dice[i] = DieView.Create(diceRow, i, DieSize, OnDieClicked);
                ((RectTransform)dice[i].transform).Place(new Vector2(0, 0.5f), new Vector2(i * (DieSize + DieGap), 0), new Vector2(DieSize, DieSize));
                dice[i].Hide();
            }

            message = UiFactory.Label("Message", root, "", 34, Theme.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            message.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 215), new Vector2(1400, 50));

            turnInfo = UiFactory.Label("TurnInfo", root, "", 30, Theme.Ink, TextAlignmentOptions.Center);
            turnInfo.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1400, 44));
            burnedInfo = UiFactory.Label("BurnedInfo", root, "", 24, Theme.Accent, TextAlignmentOptions.Center);
            burnedInfo.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -108), new Vector2(1400, 36));

            // Bu tur kenara ayrılanlar
            keptCaption = UiFactory.Label("KeptCaption", root, "AYRILANLAR", 18, Theme.Muted, TextAlignmentOptions.Center);
            keptCaption.characterSpacing = 8;
            keptCaption.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -148), new Vector2(400, 28));
            RectTransform keptRow = UiFactory.Rect("KeptRow", root);
            keptRow.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(MaxKeptShown * 56, 52));
            var keptLayout = keptRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            keptLayout.childAlignment = TextAnchor.MiddleCenter;
            keptLayout.spacing = 10;
            keptLayout.childControlWidth = false;
            keptLayout.childControlHeight = false;
            keptLayout.childForceExpandWidth = false;
            keptLayout.childForceExpandHeight = false;
            for (int i = 0; i < keptDice.Length; i++)
            {
                keptDice[i] = DieView.Create(keptRow, i, 46, null);
                keptDice[i].Hide();
            }

            // Kam (alt)
            kamBar = ScoreBar.Create(root, "KamScore", new Vector2(0.5f, 0), new Vector2(0, 150), Theme.Teal);
            TextMeshProUGUI kamName = UiFactory.Label("KamName", root, "KAM", 40, Theme.Teal, TextAlignmentOptions.Bottom, FontStyles.Bold);
            kamName.characterSpacing = 10;
            kamName.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 196), new Vector2(400, 50));

            rollButton = UiFactory.Button("RollButton", root, "AT", Theme.Accent, Theme.Background, out rollLabel);
            ((RectTransform)rollButton.transform).Place(new Vector2(0.5f, 0), new Vector2(-180, 40), new Vector2(330, 84));
            rollButton.onClick.AddListener(OnRollPressed);

            bankButton = UiFactory.Button("BankButton", root, "BAS", Theme.Teal, Theme.Background, out _);
            ((RectTransform)bankButton.transform).Place(new Vector2(0.5f, 0), new Vector2(180, 40), new Vector2(330, 84));
            bankButton.onClick.AddListener(OnBankPressed);

            BuildOverlay(root);
        }

        private void BuildOverlay(Transform root)
        {
            UnityEngine.UI.Image shade = UiFactory.Rect("GameOver", root).gameObject.AddComponent<UnityEngine.UI.Image>();
            shade.color = Theme.Background.WithAlpha(0.95f);
            shade.rectTransform.Stretch();
            overlay = shade.gameObject;

            overlayTitle = UiFactory.Label("Title", shade.transform, "", 80, Theme.Teal, TextAlignmentOptions.Center, FontStyles.Bold);
            overlayTitle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1400, 110));
            overlayText = UiFactory.Label("Text", shade.transform, "", 32, Theme.Ink, TextAlignmentOptions.Center);
            overlayText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1200, 110));

            UnityEngine.UI.Button again = UiFactory.Button("AgainButton", shade.transform, "YENİ MASA", Theme.Ink, Theme.Background, out _);
            ((RectTransform)again.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(360, 84));
            again.onClick.AddListener(NewMatch);
            overlay.SetActive(false);
        }

        /// <summary>İsim yok; puan / hedef ve ilerleme çubuğu.</summary>
        private sealed class ScoreBar
        {
            private TextMeshProUGUI label;
            private RectTransform fill;
            private UnityEngine.UI.Image frame;
            private Color color;

            public static ScoreBar Create(Transform parent, string name, Vector2 anchor, Vector2 position, Color color)
            {
                var bar = new ScoreBar { color = color };
                bar.frame = UiFactory.Panel(name, parent, Theme.PanelLine);
                bar.frame.rectTransform.Place(anchor, position, new Vector2(760, 40));

                UnityEngine.UI.Image fillImage = UiFactory.Panel("Fill", bar.frame.transform, color.WithAlpha(0.85f));
                bar.fill = fillImage.rectTransform;
                bar.fill.anchorMin = Vector2.zero;
                bar.fill.anchorMax = new Vector2(0, 1);
                bar.fill.offsetMin = new Vector2(4, 4);
                bar.fill.offsetMax = new Vector2(-4, -4);

                bar.label = UiFactory.Label("Score", bar.frame.transform, "", 24, Theme.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
                bar.label.rectTransform.Stretch();
                return bar;
            }

            public void Set(int score, int target, bool active)
            {
                float ratio = Mathf.Clamp01(score / (float)target);
                fill.anchorMax = new Vector2(ratio, 1);
                fill.gameObject.SetActive(ratio * 760f >= 24f);
                label.text = $"{score} / {target}";
                frame.color = active ? Color.Lerp(Theme.PanelLine, color, 0.35f) : Theme.PanelLine;
            }
        }
    }
}
