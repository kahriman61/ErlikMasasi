using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Content;
using ErlikMasasi.Game.Pixel;
using ErlikMasasi.Game.UI;
using ErlikMasasi.Map;
using ErlikMasasi.Run;
using ErlikMasasi.Story;
using ErlikMasasi.Zar;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ErlikMasasi.Game.Run
{
    /// <summary>Kat haritası: solda Kam'ın durumu, sağda alttan yukarı dallanan yollar ve tepede kat beyi.</summary>
    public sealed class MapView
    {
        private const int AreaX = 132;
        private const int AreaW = PixelStage.ViewW - AreaX - 4;
        private const int NodeSize = 18;
        private const int BossSize = 34;
        private const int RowStep = 33;
        private const int BottomY = 246;

        private readonly RectTransform root;
        private readonly RectTransform mapLayer;
        private readonly PixelText floorTitle;
        private readonly PixelText floorTheme;
        private readonly PixelText lifeText;
        private readonly UnityEngine.UI.Image[] hearts = new UnityEngine.UI.Image[RunState.StartingLife];
        private readonly PixelText kutText;
        private readonly PixelText karmaText;
        private readonly UnityEngine.UI.Image[] diceIcons = new UnityEngine.UI.Image[DiceMatch.DiceCount];
        private readonly PixelText jokerText;
        private readonly PixelText hint;
        private readonly List<NodeWidget> widgets = new List<NodeWidget>();
        private readonly Action<MapNode> onNodeChosen;

        private RunState run;
        private string defaultHint = "";

        public MapView(Transform parent, Action<MapNode> onNodeChosen)
        {
            this.onNodeChosen = onNodeChosen;
            root = PixelUi.Node(parent, "MapView", 0, 0, PixelStage.ViewW, PixelStage.ViewH);

            PixelUi.Image(root, "Background", PixelArt.Whole("bg_erlik_salonu"), 0, 0, PixelStage.ViewW, PixelStage.ViewH, new Color(0.32f, 0.27f, 0.27f));
            PixelUi.Image(root, "MapShade", PixelArt.Pixel, AreaX - 2, 2, AreaW + 4, PixelStage.ViewH - 4, Theme.Night.WithAlpha(0.55f));

            // Sol panel: Kam
            PixelUi.Panel(root, "StatusPanel", 4, 4, 122, 262);
            floorTitle = PixelUi.Label(root, "FloorTitle", "", 10, 8, 112, 26, Theme.Gold, Align.Left, 2);
            floorTheme = PixelUi.Label(root, "FloorTheme", "", 10, 32, 112, 13, Theme.Muted);

            lifeText = PixelUi.Label(root, "LifeLabel", "CAN", 10, 52, 40, 13, Theme.Ink);
            for (int i = 0; i < hearts.Length; i++)
                hearts[i] = PixelUi.Image(root, "Life" + (i + 1), PixelArt.Pixel, 44 + i * 13, 54, 10, 9, Theme.Accent);
            kutText = PixelUi.Label(root, "Kut", "", 10, 66, 112, 13, Theme.Gold);
            karmaText = PixelUi.Label(root, "Karma", "", 10, 80, 112, 13, Theme.Ink);

            PixelUi.Label(root, "DiceTitle", "ZAR SETİ", 10, 100, 112, 13, Theme.Muted);
            for (int i = 0; i < diceIcons.Length; i++)
                diceIcons[i] = PixelUi.Image(root, "SetDie" + (i + 1), null, 10 + i % 3 * 37, 114 + i / 3 * 36, PixelArt.DieSize, PixelArt.DieSize);

            PixelUi.Label(root, "JokerTitle", "JOKERLER", 10, 184, 112, 13, Theme.Muted);
            jokerText = PixelUi.Label(root, "Jokers", "", 10, 195, 112, 22, Theme.Teal);
            PixelUi.Image(root, "LegendLine", PixelArt.Pixel, 10, 218, 110, 1, Theme.PanelLine);
            PixelUi.Label(root, "Legend", "M masa   Z zorlu\n? olay   O ocak\nT tezgâh S sunak\nÇ kızların çadırı", 10, 221, 112, 44, Theme.Muted);

            hint = PixelUi.Label(root, "Hint", "", AreaX, 4, AreaW, 13, Theme.Ink, Align.Center);
            mapLayer = PixelUi.Node(root, "Map", 0, 0, PixelStage.ViewW, PixelStage.ViewH);
        }

        public bool Visible
        {
            get => root.gameObject.activeSelf;
            set => root.gameObject.SetActive(value);
        }

        public void Show(RunState state)
        {
            run = state;
            Visible = true;
            RefreshStatus();
            BuildMap();
        }

        public void Tick(float time)
        {
            foreach (NodeWidget w in widgets)
            {
                if (!w.Available) continue;
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 6f);
                w.Frame.color = Color.Lerp(Theme.Teal, Theme.Ink, pulse);
            }
        }

        private void RefreshStatus()
        {
            floorTitle.Text = run.InPalace ? "SARAY" : $"KAT {run.Floor}/9";
            BossInfo boss = SampleContent.Bosses[Math.Min(run.Floor, 10) - 1];
            floorTheme.Text = boss.Name;
            for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < run.Life ? Theme.Accent : Theme.PanelLine;
            kutText.Text = $"KUT  {run.Kut}";
            karmaText.Text = $"KARMA  {TierName(run.Story.Tier)}";
            karmaText.color = run.Story.Karma <= -20 ? Theme.Accent : run.Story.Karma >= 20 ? Theme.Teal : Theme.Ink;

            DieDef[] set = run.DiceSet();
            for (int i = 0; i < diceIcons.Length; i++) diceIcons[i].sprite = PixelArt.Die(set[i], 5);
            jokerText.Text = run.Jokers.Count == 0 ? "-" : string.Join("\n", run.Jokers.Select(id => JokerName(id) + (run.JokerLevel(id) > 1 ? " II" : "")));
        }

        public static string TierName(KarmaTier tier)
        {
            switch (tier)
            {
                case KarmaTier.Kara: return "Kara";
                case KarmaTier.KaraEgilimli: return "Karaya yakın";
                case KarmaTier.AkEgilimli: return "Aka yakın";
                case KarmaTier.Ak: return "Ak";
                default: return "Ortada";
            }
        }

        public static string JokerName(string id) => Jokerler.Exists(id) ? Jokerler.ById(id).Name : id;

        // ---------------------------------------------------------------- Harita

        private static int NodeX(int column, int columns) => AreaX + AreaW / 2 + Mathf.RoundToInt((column - (columns - 1) / 2f) * 62);
        private static int NodeY(int row) => BottomY - row * RowStep;

        private Vector2Int Center(MapNode node, FloorMap map) =>
            node == map.Boss
                ? new Vector2Int(AreaX + AreaW / 2, 32)
                : new Vector2Int(NodeX(node.Column, map.Columns), NodeY(node.Row));

        private void BuildMap()
        {
            foreach (Transform child in mapLayer) UnityEngine.Object.Destroy(child.gameObject);
            widgets.Clear();

            FloorMap map = run.Map;
            if (map == null) return;
            MapNavigator nav = run.Navigator;
            var visited = new HashSet<MapNode>(nav.Path);
            var available = new HashSet<MapNode>(nav.Available);
            bool rematch = nav.AtBoss;

            // Çizgiler önce, düğümler üstte.
            foreach (MapNode node in map.Nodes)
            {
                foreach (MapNode next in node.Next)
                {
                    bool walked = visited.Contains(node) && visited.Contains(next);
                    DrawDots(Center(node, map), Center(next, map), walked ? Theme.Teal : Theme.Iron);
                }
            }

            foreach (MapNode node in map.Nodes.Concat(new[] { map.Boss }))
            {
                bool isBoss = node == map.Boss;
                bool canGo = available.Contains(node) || isBoss && rematch;
                widgets.Add(CreateNode(node, Center(node, map), isBoss, visited.Contains(node), nav.Current == node, canGo));
            }

            defaultHint = rematch ? "Kat beyinin masası seni bekliyor." : nav.Current == null ? "Köprüden indin. Bir yol seç." : "Bir sonraki durağını seç.";
            hint.Text = defaultHint;
        }

        private void DrawDots(Vector2Int a, Vector2Int b, Color color)
        {
            Vector2 delta = b - a;
            int steps = Mathf.Max(1, Mathf.RoundToInt(delta.magnitude / 5f));
            for (int s = 1; s < steps; s++)
            {
                Vector2 p = a + delta * (s / (float)steps);
                PixelUi.Image(mapLayer, "Dot", PixelArt.Pixel, Mathf.RoundToInt(p.x) - 1, Mathf.RoundToInt(p.y) - 1, 2, 2, color);
            }
        }

        private NodeWidget CreateNode(MapNode node, Vector2Int center, bool isBoss, bool visited, bool current, bool available)
        {
            int size = isBoss ? BossSize : NodeSize;
            int x = center.x - size / 2;
            int y = center.y - size / 2;

            Color frameColor = current ? Theme.Gold : visited ? Theme.Teal : Theme.Night;
            UnityEngine.UI.Image frame = PixelUi.Image(mapLayer, node.ToString(), PixelArt.Pixel, x, y, size, size, frameColor);
            if (isBoss)
            {
                UnityEngine.UI.Image portrait = PixelUi.Image(frame.transform, "Portrait", null, 1, 1, size - 2, size - 2);
                Portraits.Apply(portrait, Encounters.PortraitIds[run.Floor - 1]);
            }
            else
            {
                Color fill = TypeColor(node.Type);
                if (visited && !current) fill = Color.Lerp(fill, Theme.Night, 0.45f);
                PixelUi.Image(frame.transform, "Fill", PixelArt.Pixel, 2, 2, size - 4, size - 4, fill);
                PixelUi.Label(frame.transform, "Glyph", TypeGlyph(node.Type), 0, 3, size, 13, Theme.Ink, Align.Center);
            }

            if (available)
            {
                frame.raycastTarget = true;
                var button = frame.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.transition = UnityEngine.UI.Selectable.Transition.None;
                button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                button.onClick.AddListener(() => onNodeChosen(node));
            }

            frame.raycastTarget = true;
            var hover = frame.gameObject.AddComponent<HoverHint>();
            hover.Enter = () => hint.Text = Describe(node, isBoss);
            hover.Exit = () => hint.Text = defaultHint;

            return new NodeWidget { Node = node, Frame = frame, Available = available };
        }

        private string Describe(MapNode node, bool isBoss)
        {
            if (isBoss)
            {
                BossInfo boss = SampleContent.Bosses[run.Floor - 1];
                return $"{boss.Name}: {boss.Hack}";
            }
            switch (node.Type)
            {
                case MapNodeType.Masa: return "Masa: bir Kormosla zar düellosu. Kazanınca Kut.";
                case MapNodeType.ZorluMasa: return "Zorlu Masa: Kara Kam, kat beyinin zarlarıyla. Bol Kut.";
                case MapNodeType.Bilinmez: return "Bilinmez: karanlıkta ne olduğu belli değil.";
                case MapNodeType.Ocak: return "Ocak: iyenin ateşinde dinlen, bir can yenile.";
                case MapNodeType.TamgaTezgahi: return "Tamga Tezgâhı: Kut karşılığı zar al.";
                case MapNodeType.KizlarinCadiri: return "Kızların Çadırı: büyük güç, ağır bedel.";
                case MapNodeType.Sunak: return "Sunak: saçı sun, kat beyinin hilesini zayıflat.";
                default: return "";
            }
        }

        public static string TypeGlyph(MapNodeType type)
        {
            switch (type)
            {
                case MapNodeType.Masa: return "M";
                case MapNodeType.ZorluMasa: return "Z";
                case MapNodeType.Bilinmez: return "?";
                case MapNodeType.Ocak: return "O";
                case MapNodeType.TamgaTezgahi: return "T";
                case MapNodeType.KizlarinCadiri: return "Ç";
                case MapNodeType.Sunak: return "S";
                default: return "";
            }
        }

        public static Color TypeColor(MapNodeType type)
        {
            switch (type)
            {
                case MapNodeType.Masa: return Theme.Iron;
                case MapNodeType.ZorluMasa: return Theme.Blood;
                case MapNodeType.Bilinmez: return Theme.Hex(0x4a3f6b);
                case MapNodeType.Ocak: return Theme.Hex(0xb8641f);
                case MapNodeType.TamgaTezgahi: return Theme.TealDeep;
                case MapNodeType.KizlarinCadiri: return Theme.Hex(0x7a2f5c);
                case MapNodeType.Sunak: return Theme.Hex(0x8a7a4a);
                default: return Theme.Iron;
            }
        }

        private sealed class NodeWidget
        {
            public MapNode Node;
            public UnityEngine.UI.Image Frame;
            public bool Available;
        }
    }

    /// <summary>Fare üstüne gelince/çıkınca haber verir.</summary>
    public sealed class HoverHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action Enter;
        public Action Exit;

        public void OnPointerEnter(PointerEventData eventData) => Enter?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => Exit?.Invoke();
    }
}
