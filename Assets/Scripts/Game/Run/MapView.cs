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
    /// <summary>
    /// Kat haritası (brifteki "Yol Haritası" taslağı): ortada alttan yukarı okunan dallanan yol, eşkenar dörtgen düğümler,
    /// kesik çizgiler (gri yol, kırmızı seçilebilir, krem gelinen), en altta Kıl Köprü, tepede kat beyi.
    /// Solda kat başlığı, ilerleme ve zar seti; sağda can, Kut, karma ve Joker slotları.
    /// </summary>
    public sealed class MapView
    {
        // Brifin paleti
        private static readonly Color Ground = Theme.Hex(0x141110);
        private static readonly Color Ring = Theme.Hex(0x5b544c);
        private static readonly Color Inner = Theme.Hex(0x1f1b19);
        private static readonly Color IconIdle = Theme.Hex(0xb9b0a3);
        private static readonly Color IconPast = Theme.Hex(0x7d756b);
        private static readonly Color Red = Theme.Hex(0xd3202f);
        private static readonly Color BossRing = Theme.Hex(0xa3192a);
        private static readonly Color BossInner = Theme.Hex(0x1c0e10);
        private static readonly Color BossIcon = Theme.Hex(0xe0505c);
        private static readonly Color HereInner = Theme.Hex(0x14201d);
        private static readonly Color PathIdle = Theme.Hex(0x4d4640);
        private static readonly Color PathWalked = Theme.Hex(0xe9e1d3);
        private static readonly Color Dim = Theme.Muted;
        private static readonly Color Pip = Theme.Hex(0x4a443e);

        private const int MapCenterX = 240;
        private const int ColumnStep = 44;
        private const int RowZeroY = 216;
        private const int RowStep = 28;
        private const int BossY = 30;
        private const int BridgeY = 248;
        private const int NodeSize = 24;
        private const int BossSize = 36;
        private const int BridgeSize = 20;

        private readonly RectTransform root;
        private readonly RectTransform mapLayer;
        private readonly Action<MapNode> onNodeChosen;
        private readonly List<NodeWidget> widgets = new List<NodeWidget>();

        private readonly PixelText floorLabel;
        private readonly PixelText floorTitle;
        private readonly UnityEngine.UI.Image[] floorPips = new UnityEngine.UI.Image[RunState.LastFloor + 1];
        private readonly UnityEngine.UI.Image[] diceIcons = new UnityEngine.UI.Image[DiceMatch.DiceCount];
        private readonly PixelText infoTitle;
        private readonly PixelText infoText;

        private readonly UnityEngine.UI.Image[] hearts = new UnityEngine.UI.Image[RunState.StartingLife];
        private readonly PixelText lifeText;
        private readonly PixelText kutText;
        private readonly RectTransform karmaMarker;
        private readonly PixelText karmaText;
        private readonly PixelText jokerTitle;
        private readonly JokerSlot[] jokerSlots = new JokerSlot[RunState.JokerSlotCount];

        private RunState run;
        private string defaultTitle = "";
        private string defaultInfo = "";

        public MapView(Transform parent, Action<MapNode> onNodeChosen)
        {
            this.onNodeChosen = onNodeChosen;
            root = PixelUi.Node(parent, "MapView", 0, 0, PixelStage.ViewW, PixelStage.ViewH);

            // Zemin: koyu taş, salonun silik dokusu, tepeden süzülen iki ışık huzmesi ve dağınık kızıl runlar.
            PixelUi.Image(root, "Ground", PixelArt.Pixel, 0, 0, PixelStage.ViewW, PixelStage.ViewH, Ground);
            PixelUi.Image(root, "Texture", PixelArt.Whole("bg_erlik_salonu"), 0, 0, PixelStage.ViewW, PixelStage.ViewH, new Color(1f, 1f, 1f, 0.07f));
            PixelUi.Image(root, "ShaftA", PixelArt.Glow(32), 150, -60, 40, 200, PathWalked.WithAlpha(0.06f));
            PixelUi.Image(root, "ShaftB", PixelArt.Glow(32), 300, -50, 46, 220, PathWalked.WithAlpha(0.05f));
            PixelUi.Image(root, "Shadow", PixelArt.Glow(32), 110, 170, 260, 160, Color.black.WithAlpha(0.5f));
            int[,] runes = { { 140, 70 }, { 336, 120 }, { 136, 158 }, { 340, 196 }, { 142, 236 }, { 334, 44 } };
            for (int i = 0; i < runes.GetLength(0); i++)
                PixelUi.Image(root, "Rune" + i, MapIcons.Rune(i), runes[i, 0], runes[i, 1], 5, 5, Red.WithAlpha(0.55f));

            BuildLeftPanel(out floorLabel, out floorTitle, out infoTitle, out infoText);
            BuildRightPanel(out lifeText, out kutText, out karmaMarker, out karmaText, out jokerTitle);

            mapLayer = PixelUi.Node(root, "Map", 0, 0, PixelStage.ViewW, PixelStage.ViewH);
        }

        // ---------------------------------------------------------------- Kurulum

        private void BuildLeftPanel(out PixelText label, out PixelText title, out PixelText infoHead, out PixelText infoBody)
        {
            PixelUi.Image(root, "LeftShade", PixelArt.Pixel, 0, 0, 124, PixelStage.ViewH, Ground.WithAlpha(0.75f));
            PixelUi.Image(root, "LeftEdge", PixelArt.Pixel, 124, 6, 1, PixelStage.ViewH - 12, Theme.PanelLine);

            label = PixelUi.Label(root, "FloorLabel", "", 8, 5, 112, 13, Dim);
            title = PixelUi.Label(root, "FloorTitle", "", 8, 19, 114, 22, PathWalked, Align.Left, 2);
            for (int i = 0; i < floorPips.Length; i++)
                floorPips[i] = PixelUi.Image(root, "FloorPip" + (i + 1), PixelArt.Diamond(7), 8 + i * 11, 44, 7, 7, Pip);

            PixelUi.Label(root, "DiceTitle", "ZAR SETİ", 8, 58, 112, 13, Dim);
            for (int i = 0; i < diceIcons.Length; i++)
                diceIcons[i] = PixelUi.Image(root, "SetDie" + (i + 1), null, 8 + i % 3 * 37, 70 + i / 3 * 35, PixelArt.DieSize, PixelArt.DieSize);

            PixelUi.Image(root, "InfoLine", PixelArt.Pixel, 8, 144, 108, 1, Theme.PanelLine);
            infoHead = PixelUi.Label(root, "InfoTitle", "", 8, 149, 114, 15, PathWalked, Align.Left, PixelUi.Large);
            infoBody = PixelUi.Label(root, "InfoText", "", 8, 167, 114, 99, IconIdle);
        }

        private void BuildRightPanel(out PixelText life, out PixelText kut, out RectTransform marker, out PixelText karma, out PixelText jokers)
        {
            const int x = 360;
            PixelUi.Image(root, "RightShade", PixelArt.Pixel, 356, 0, 124, PixelStage.ViewH, Ground.WithAlpha(0.75f));
            PixelUi.Image(root, "RightEdge", PixelArt.Pixel, 355, 6, 1, PixelStage.ViewH - 12, Theme.PanelLine);

            PixelUi.Label(root, "LifeTitle", "CAN", x, 6, 60, 13, Dim);
            for (int i = 0; i < hearts.Length; i++)
                hearts[i] = PixelUi.Image(root, "Heart" + (i + 1), MapIcons.Heart, x + i * 13, 20, 9, 8, Red);
            life = PixelUi.Label(root, "LifeText", "", x + 44, 16, 60, 16, PathWalked, Align.Left, PixelUi.Body, TextShadow.Drop, vCenter: true);

            PixelUi.Label(root, "KutTitle", "KUT", x, 34, 60, 13, Dim);
            PixelUi.Image(root, "Coin", MapIcons.Coin, x, 48, 9, 9, Theme.Hex(0xd9b45a));
            kut = PixelUi.Label(root, "KutText", "", x + 14, 44, 90, 17, Theme.Hex(0xd9b45a), Align.Left, PixelUi.Body, TextShadow.Drop, vCenter: true);

            PixelUi.Label(root, "KarmaTitle", "KARMA", x, 62, 60, 13, Dim);
            PixelUi.Label(root, "KaraLabel", "KARA", x, 74, 40, 13, Red);
            PixelUi.Label(root, "AkLabel", "AK", x + 72, 74, 40, 13, Theme.Teal, Align.Right);
            // Kara → Ak ekseni: beş kademe
            Color[] tiers = { Red, Red.WithAlpha(0.55f), Pip, Theme.Teal.WithAlpha(0.55f), Theme.Teal };
            for (int i = 0; i < tiers.Length; i++)
                PixelUi.Image(root, "KarmaBar" + i, PixelArt.Pixel, x + i * 22, 90, 21, 4, tiers[i]);
            marker = PixelUi.Image(root, "KarmaMarker", PixelArt.Diamond(7), x, 88, 7, 7, PathWalked).rectTransform;
            karma = PixelUi.Label(root, "KarmaText", "", x, 98, 112, 13, PathWalked);

            jokers = PixelUi.Label(root, "JokerTitle", "", x, 118, 112, 13, Dim);
            for (int i = 0; i < jokerSlots.Length; i++) jokerSlots[i] = new JokerSlot(root, x, 132 + i * 36);

            PixelUi.Label(root, "Help", PixelStage.IsTouchDevice ? "Düğüme dokun: bilgi.\nTekrar dokun: git." : "Bilgi için bir\ndüğümün üstüne gel.", x, 240, 116, 27, Dim);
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

        /// <summary>Seçilebilir düğümlerin kızıl, bulunduğun düğümün turkuaz parıltısı nabız gibi atar.</summary>
        public void Tick(float time)
        {
            float pulse = 0.55f + 0.45f * Mathf.Sin(time * 4f);
            foreach (NodeWidget w in widgets)
            {
                if (w.Glow == null) continue;
                Color c = w.Glow.color;
                c.a = w.GlowAlpha * pulse;
                w.Glow.color = c;
            }
        }

        // ---------------------------------------------------------------- Durum

        private void RefreshStatus()
        {
            BossInfo boss = SampleContent.Bosses[Math.Min(run.Floor, 10) - 1];
            floorLabel.Text = run.InPalace ? "SARAY" : $"KAT {run.Floor} / 9";
            string theme = Upper(boss.Theme);
            floorTitle.Text = theme;
            for (int i = 0; i < floorPips.Length; i++)
            {
                int f = i + 1;
                floorPips[i].color = f == run.Floor ? Red : f < run.Floor ? PathWalked.WithAlpha(0.7f) : Pip;
                floorPips[i].gameObject.SetActive(f <= RunState.LastFloor);
            }

            DieDef[] set = run.DiceSet();
            for (int i = 0; i < diceIcons.Length; i++) diceIcons[i].sprite = PixelArt.Die(set[i], 5);

            for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < run.Life ? Red : Pip;
            lifeText.Text = $"{run.Life} / {RunState.StartingLife}";
            kutText.Text = run.Kut.ToString();

            float t = (run.Story.Karma - StoryState.MinKarma) / (float)(StoryState.MaxKarma - StoryState.MinKarma);
            PixelUi.Place(karmaMarker, 360 + Mathf.RoundToInt(t * 103), 88, 7, 7);
            karmaText.Text = $"{TierName(run.Story.Tier)} ({run.Story.Karma})";
            karmaText.color = run.Story.Karma <= -20 ? Theme.Accent : run.Story.Karma >= 20 ? Theme.Teal : PathWalked;

            jokerTitle.Text = $"JOKER {run.Jokers.Count}/{RunState.JokerSlotCount}";
            for (int i = 0; i < jokerSlots.Length; i++)
            {
                string id = i < run.Jokers.Count ? run.Jokers[i] : null;
                jokerSlots[i].Set(id != null && Jokerler.Exists(id) ? Jokerler.ById(id) : null, id != null ? run.JokerLevel(id) : 0);
            }
        }

        public static string TierName(KarmaTier tier)
        {
            switch (tier)
            {
                case KarmaTier.Kara: return "Kara";
                case KarmaTier.KaraEgilimli: return "Karaya yakın";
                case KarmaTier.AkEgilimli: return "Aka yakın";
                case KarmaTier.Ak: return "Ak";
                default: return "Denge";
            }
        }

        public static string JokerName(string id) => Jokerler.Exists(id) ? Jokerler.ById(id).Name : id;

        private static readonly System.Globalization.CultureInfo Turkish = new System.Globalization.CultureInfo("tr-TR");
        private static string Upper(string text) => text.ToUpper(Turkish);

        // ---------------------------------------------------------------- Harita

        private static Vector2Int Center(MapNode node, FloorMap map) =>
            node == map.Boss
                ? new Vector2Int(MapCenterX, BossY)
                : new Vector2Int(MapCenterX + Mathf.RoundToInt((node.Column - (map.Columns - 1) / 2f) * ColumnStep), RowZeroY - node.Row * RowStep);

        private static readonly Vector2Int BridgeCenter = new Vector2Int(MapCenterX, BridgeY);

        private void BuildMap()
        {
            foreach (Transform child in mapLayer) UnityEngine.Object.Destroy(child.gameObject);
            widgets.Clear();
            tappedNode = null;

            FloorMap map = run.Map;
            if (map == null) return;
            MapNavigator nav = run.Navigator;
            var visited = new HashSet<MapNode>(nav.Path);
            var available = new HashSet<MapNode>(nav.Available);
            bool atBridge = nav.Current == null;
            bool rematch = nav.AtBoss;

            // Yollar: önce gri, sonra seçilebilir (kırmızı) ve gelinen (krem) üstte kalsın.
            var segments = new List<(Vector2Int a, Vector2Int b, int layer)>();
            foreach (MapNode start in map.StartNodes)
            {
                bool walked = visited.Contains(start) && nav.Path.Count > 0 && nav.Path[0] == start;
                segments.Add((BridgeCenter, Center(start, map), walked ? 2 : atBridge ? 1 : 0));
            }
            foreach (MapNode node in map.Nodes)
            {
                foreach (MapNode next in node.Next)
                {
                    int index = nav.Path.ToList().IndexOf(node);
                    bool walked = index >= 0 && index + 1 < nav.Path.Count && nav.Path[index + 1] == next;
                    bool open = nav.Current == node && available.Contains(next);
                    segments.Add((Center(node, map), Center(next, map), walked ? 2 : open ? 1 : 0));
                }
            }
            foreach (var s in segments.OrderBy(s => s.layer))
                DrawDashes(s.a, s.b, s.layer == 2 ? PathWalked.WithAlpha(0.9f) : s.layer == 1 ? Red : PathIdle);

            // Kıl Köprü: katın girişi.
            widgets.Add(CreateNode(null, BridgeCenter, BridgeSize, atBridge ? NodeState.Here : NodeState.Past, MapIcons.Bridge, false));

            foreach (MapNode node in map.Nodes)
            {
                NodeState state = nav.Current == node ? NodeState.Here
                    : available.Contains(node) ? NodeState.Open
                    : visited.Contains(node) ? NodeState.Past
                    : NodeState.Idle;
                Sprite icon = state == NodeState.Here ? MapIcons.Drum : MapIcons.ForType(node.Type);
                widgets.Add(CreateNode(node, Center(node, map), NodeSize, state, icon, false));
            }

            NodeState bossState = rematch || available.Contains(map.Boss) ? NodeState.Open : NodeState.Idle;
            widgets.Add(CreateNode(map.Boss, Center(map.Boss, map), BossSize, bossState, MapIcons.Boss, true));

            BossInfo boss = SampleContent.Bosses[run.Floor - 1];
            PixelUi.Label(mapLayer, "BossName", Upper(boss.Name), MapCenterX - 70, BossY + BossSize / 2 + 1, 140, 14, BossIcon, Align.Center, PixelUi.Body, TextShadow.Outline);

            defaultTitle = rematch ? "Kat beyi bekliyor" : atBridge ? "Kıl Köprü" : "Yol seç";
            defaultInfo = rematch
                ? $"{boss.Name} masada seni bekliyor. Kırmızı düğüme tıkla."
                : atBridge
                    ? "Köprüden indin. Kırmızı düğümlerden birine git; sadece çizgiyle bağlı yere gidilir."
                    : "Turkuaz: buradasın. Kırmızı: gidebileceğin yer. Krem çizgi: geldiğin yol.";
            ShowInfo(defaultTitle, defaultInfo, PathWalked);
        }

        /// <summary>Kesik çizgi: 2x2 piksel, 4 piksel dolu, 3 piksel boş.</summary>
        private void DrawDashes(Vector2Int a, Vector2Int b, Color color)
        {
            Vector2 delta = b - a;
            float length = delta.magnitude;
            Vector2 dir = delta / Mathf.Max(1f, length);
            for (float d = 6f; d < length - 6f; d += 1f)
            {
                if ((int)d % 7 >= 4) continue;
                Vector2 p = a + dir * d;
                PixelUi.Image(mapLayer, "Dash", PixelArt.Pixel, Mathf.RoundToInt(p.x) - 1, Mathf.RoundToInt(p.y) - 1, 2, 2, color);
            }
        }

        private enum NodeState { Idle, Open, Here, Past }

        private NodeWidget CreateNode(MapNode node, Vector2Int center, int size, NodeState state, Sprite icon, bool isBoss)
        {
            int x = center.x - size / 2;
            int y = center.y - size / 2;

            UnityEngine.UI.Image glow = null;
            float glowAlpha = 0f;
            if (state == NodeState.Open || state == NodeState.Here)
            {
                int g = size * 2 + 8;
                glowAlpha = state == NodeState.Open ? 0.45f : 0.35f;
                Color gc = state == NodeState.Open ? Red : Theme.Teal;
                glow = PixelUi.Image(mapLayer, "Glow", PixelArt.Glow(32), center.x - g / 2, center.y - g / 2, g, g, gc.WithAlpha(glowAlpha));
            }

            Color ring = isBoss ? (state == NodeState.Open ? Red : BossRing)
                : state == NodeState.Open ? Red
                : state == NodeState.Here ? Theme.Teal
                : Ring;
            Color inner = isBoss ? BossInner : state == NodeState.Here ? HereInner : Inner;
            Color iconColor = isBoss ? BossIcon
                : state == NodeState.Open ? PathWalked
                : state == NodeState.Here ? Theme.Teal
                : state == NodeState.Past ? IconPast
                : IconIdle;

            int pad = size >= 30 ? 3 : 2;
            UnityEngine.UI.Image outer = PixelUi.Image(mapLayer, node?.ToString() ?? "Kopru", PixelArt.Diamond(size), x, y, size, size, ring);
            PixelUi.Image(outer.transform, "Inner", PixelArt.Diamond(size - pad * 2), pad, pad, size - pad * 2, size - pad * 2, inner);
            int iw = Mathf.RoundToInt(icon.rect.width), ih = Mathf.RoundToInt(icon.rect.height);
            PixelUi.Image(outer.transform, "Icon", icon, (size - iw) / 2, (size - ih) / 2, iw, ih, iconColor);

            outer.raycastTarget = true;
            if (state == NodeState.Open && node != null)
            {
                var button = outer.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.transition = UnityEngine.UI.Selectable.Transition.None;
                button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                button.onClick.AddListener(() => OnNodeTapped(node, isBoss, state));
            }

            var hover = outer.gameObject.AddComponent<HoverHint>();
            hover.Enter = () =>
            {
                (string title, string text) = Describe(node, isBoss);
                string where = state == NodeState.Open ? "Gidebilirsin." : state == NodeState.Here ? "Buradasın." : state == NodeState.Past ? "Geçtin." : "Henüz uzak.";
                ShowInfo(title, text + "\n\n" + where, isBoss ? BossIcon : state == NodeState.Open ? Theme.Accent : PathWalked);
            };
            // Dokunmatikte parmak kalkınca "çıkış" gelir; bilgi kutusu açık kalsın.
            if (!PixelStage.IsTouchDevice) hover.Exit = () => ShowInfo(defaultTitle, defaultInfo, PathWalked);

            return new NodeWidget { Glow = glow, GlowAlpha = glowAlpha };
        }

        private MapNode tappedNode;

        /// <summary>
        /// Fareyle tek tık gider. Dokunmatikte üstüne gelme olmadığından ilk dokunuş düğümün bilgisini gösterir,
        /// aynı düğüme ikinci dokunuş oraya gider.
        /// </summary>
        private void OnNodeTapped(MapNode node, bool isBoss, NodeState state)
        {
            if (!PixelStage.IsTouchDevice || tappedNode == node)
            {
                tappedNode = null;
                onNodeChosen(node);
                return;
            }

            tappedNode = node;
            (string title, string text) = Describe(node, isBoss);
            ShowInfo(title, text + "\n\nGitmek için bir daha dokun.", isBoss ? BossIcon : Theme.Accent);
        }

        private void ShowInfo(string title, string text, Color titleColor)
        {
            infoTitle.Text = title;
            infoTitle.color = titleColor;
            infoText.Text = text;
        }

        private (string, string) Describe(MapNode node, bool isBoss)
        {
            if (node == null) return ("Kıl Köprü", "Katın girişi. Buradan aşağı tek yol yok; seçtiğin çizgi neyle karşılaşacağını belirler.");
            if (isBoss)
            {
                BossInfo boss = SampleContent.Bosses[run.Floor - 1];
                return (boss.Name, boss.Hack);
            }
            switch (node.Type)
            {
                case MapNodeType.Masa: return ("Masa", "Bir Kormosla zar düellosu. Kazanınca Kut.");
                case MapNodeType.ZorluMasa: return ("Zorlu Masa", "Kara Kam, kat beyinin zarlarıyla oynar. Ödülü bir Joker.");
                case MapNodeType.Bilinmez: return ("Bilinmez", "Karanlıkta ne var belli değil: kayıp ruh, tuzak ya da armağan.");
                case MapNodeType.Ocak: return ("Ocak", "İyenin ateşinde dinlen ya da bir Jokerini güçlendir.");
                case MapNodeType.TamgaTezgahi: return ("Tamga Tezgâhı", "Kut karşılığında zar, iye ve tamga.");
                case MapNodeType.KizlarinCadiri: return ("Kızların Çadırı", "Erlik'in kızlarıyla pazarlık: büyük güç, ağır bedel.");
                case MapNodeType.Sunak: return ("Sunak", "Saçı sun, kat beyinin hilesini bir masalığına zayıflat.");
                default: return ("", "");
            }
        }

        private sealed class NodeWidget
        {
            public UnityEngine.UI.Image Glow;
            public float GlowAlpha;
        }

        /// <summary>Sağ paneldeki Joker yuvası: dolu (turkuaz çerçeve, ikon, ad) ya da boş (kesik çerçeve).</summary>
        private sealed class JokerSlot
        {
            private readonly UnityEngine.UI.Image[] edges = new UnityEngine.UI.Image[4];
            private readonly UnityEngine.UI.Image icon;
            private readonly PixelText name;
            private readonly PixelText level;

            public JokerSlot(Transform parent, int x, int y)
            {
                const int w = 112, h = 32;
                edges[0] = PixelUi.Image(parent, "SlotTop", PixelArt.Pixel, x, y, w, 1, Ring);
                edges[1] = PixelUi.Image(parent, "SlotBottom", PixelArt.Pixel, x, y + h - 1, w, 1, Ring);
                edges[2] = PixelUi.Image(parent, "SlotLeft", PixelArt.Pixel, x, y, 1, h, Ring);
                edges[3] = PixelUi.Image(parent, "SlotRight", PixelArt.Pixel, x + w - 1, y, 1, h, Ring);
                icon = PixelUi.Image(parent, "SlotIcon", MapIcons.Tamgacik, x + 4, y + 10, 12, 12, Theme.Teal);
                name = PixelUi.Label(parent, "SlotName", "", x + 19, y + 3, w - 21, 13, PathWalked);
                level = PixelUi.Label(parent, "SlotLevel", "", x + 19, y + 17, w - 21, 13, Dim);
            }

            public void Set(JokerDef joker, int lvl)
            {
                bool filled = joker != null;
                foreach (UnityEngine.UI.Image e in edges) e.color = filled ? Theme.Teal : Ring.WithAlpha(0.6f);
                icon.gameObject.SetActive(filled);
                if (filled) icon.sprite = joker.Kind == JokerKind.Iye ? MapIcons.Flame : MapIcons.Tamgacik;
                name.Text = filled ? joker.Name : "boş yuva";
                name.color = filled ? PathWalked : Dim;
                level.Text = filled ? (joker.Kind == JokerKind.Iye ? "iye" : "tamga") + (lvl > 1 ? ", II" : "") : "";
            }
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
