using System;
using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Common;
using ErlikMasasi.Story;

namespace ErlikMasasi.Map
{
    public enum MapNodeType
    {
        Masa,
        ZorluMasa,
        Bilinmez,
        Ocak,
        TamgaTezgahi,
        KizlarinCadiri,
        Sunak,
        KatBeyi,
    }

    public sealed class MapNode
    {
        private readonly List<MapNode> next = new List<MapNode>();
        private readonly List<MapNode> parents = new List<MapNode>();

        public MapNode(int row, int column)
        {
            Row = row;
            Column = column;
        }

        public int Row { get; }
        public int Column { get; }
        public MapNodeType Type { get; internal set; }
        public IReadOnlyList<MapNode> Next => next;
        public IReadOnlyList<MapNode> Parents => parents;
        public bool IsAssigned { get; internal set; }

        internal void Link(MapNode child)
        {
            if (next.Contains(child)) return;
            next.Add(child);
            child.parents.Add(this);
            next.Sort((a, b) => a.Column.CompareTo(b.Column));
        }

        public override string ToString() => $"{Type}@{Row},{Column}";
    }

    public sealed class FloorMap
    {
        public FloorMap(int floor, int rows, int columns, List<MapNode> nodes, MapNode boss)
        {
            Floor = floor;
            Rows = rows;
            Columns = columns;
            Nodes = nodes;
            Boss = boss;
        }

        public int Floor { get; }
        public int Rows { get; }
        public int Columns { get; }

        /// <summary>Boss hariç tüm düğümler (satır, sonra sütun sıralı).</summary>
        public IReadOnlyList<MapNode> Nodes { get; }

        public MapNode Boss { get; }
        public IEnumerable<MapNode> StartNodes => Nodes.Where(n => n.Row == 0);
        public int CountOf(MapNodeType type) => Nodes.Count(n => n.Type == type);

        /// <summary>Haritanın kararlı metin özeti (aynı seed = aynı imza).</summary>
        public string Signature()
        {
            return string.Join(";", Nodes.Select(n => $"{n.Row},{n.Column},{(int)n.Type}>{string.Join("/", n.Next.Select(c => c.Column))}"));
        }
    }

    public sealed class MapConfig
    {
        public int Rows = 6;
        public int Columns = 5;
        public int Paths = 4;

        /// <summary>Zorlu Masa bu satırdan (0 tabanlı) önce çıkmaz: 2 = 3. satır.</summary>
        public int FirstEliteRow = 2;

        public static MapConfig Default => new MapConfig();
    }

    /// <summary>
    /// Slay the Spire tarzı dallanan kat haritası. Alttan yukarı 4 yol çizilir, yollar kesişmez.
    /// Aynı run seed'i + kat + karma kademesi her zaman aynı haritayı verir.
    /// </summary>
    public static class MapGenerator
    {
        private static readonly MapNodeType[] MiddleTypes =
        {
            MapNodeType.Masa, MapNodeType.Bilinmez, MapNodeType.ZorluMasa,
            MapNodeType.TamgaTezgahi, MapNodeType.Ocak, MapNodeType.KizlarinCadiri,
        };

        public static double BaseWeight(MapNodeType type)
        {
            switch (type)
            {
                case MapNodeType.Masa: return 45;
                case MapNodeType.Bilinmez: return 22;
                case MapNodeType.ZorluMasa: return 12;
                case MapNodeType.TamgaTezgahi: return 7;
                case MapNodeType.Ocak: return 7;
                case MapNodeType.KizlarinCadiri: return 7;
                default: return 0;
            }
        }

        /// <summary>Brifteki karma tablosu: Kara yolda Kızların Çadırı, Ak yolda Ocak sıklaşır.</summary>
        public static double KarmaMultiplier(MapNodeType type, KarmaTier tier)
        {
            switch (tier)
            {
                case KarmaTier.Kara:
                    return type == MapNodeType.KizlarinCadiri ? 2.5 : type == MapNodeType.Ocak ? 0.6 : 1;
                case KarmaTier.KaraEgilimli:
                    return type == MapNodeType.KizlarinCadiri ? 1.6 : type == MapNodeType.Ocak ? 0.8 : 1;
                case KarmaTier.AkEgilimli:
                    return type == MapNodeType.Ocak ? 1.4 : type == MapNodeType.KizlarinCadiri ? 0.7 : 1;
                case KarmaTier.Ak:
                    return type == MapNodeType.Ocak ? 1.8 : type == MapNodeType.KizlarinCadiri ? 0.4 : type == MapNodeType.Bilinmez ? 1.2 : 1;
                default:
                    return 1;
            }
        }

        public static FloorMap Generate(int runSeed, int floor, KarmaTier tier, MapConfig config = null)
        {
            config ??= MapConfig.Default;
            if (config.Rows < 3) throw new ArgumentException("Harita en az 3 satır olmalı", nameof(config));
            var rng = new GameRandom(GameRandom.Combine(runSeed, floor, (int)tier));

            var grid = new MapNode[config.Rows, config.Columns];
            MapNode NodeAt(int r, int c) => grid[r, c] ??= new MapNode(r, c);

            DrawPaths(config, rng, NodeAt, grid);

            var nodes = new List<MapNode>();
            for (int r = 0; r < config.Rows; r++)
                for (int c = 0; c < config.Columns; c++)
                    if (grid[r, c] != null) nodes.Add(grid[r, c]);

            var boss = new MapNode(config.Rows, config.Columns / 2) { Type = MapNodeType.KatBeyi, IsAssigned = true };
            foreach (MapNode node in nodes.Where(n => n.Row == config.Rows - 1)) node.Link(boss);

            AssignTypes(nodes, config, tier, rng);
            return new FloorMap(floor, config.Rows, config.Columns, nodes, boss);
        }

        private static void DrawPaths(MapConfig config, GameRandom rng, Func<int, int, MapNode> nodeAt, MapNode[,] grid)
        {
            int firstStart = -1;
            for (int path = 0; path < config.Paths; path++)
            {
                int column = rng.Range(0, config.Columns);
                if (path == 1 && config.Columns > 1)
                {
                    while (column == firstStart) column = rng.Range(0, config.Columns);
                }
                if (path == 0) firstStart = column;

                MapNode current = nodeAt(0, column);
                for (int row = 0; row < config.Rows - 1; row++)
                {
                    var options = new List<int>();
                    foreach (int dx in new[] { -1, 0, 1 })
                    {
                        int target = column + dx;
                        if (target < 0 || target >= config.Columns) continue;
                        if (dx != 0 && Crosses(grid, row, column, dx)) continue;
                        options.Add(target);
                    }

                    column = options[rng.Range(0, options.Count)];
                    MapNode child = nodeAt(row + 1, column);
                    current.Link(child);
                    current = child;
                }
            }
        }

        /// <summary>(row, column) → (row+1, column+dx) çizgisi var olan bir çapraz çizgiyi keser mi?</summary>
        private static bool Crosses(MapNode[,] grid, int row, int column, int dx)
        {
            MapNode neighbour = grid[row, column + dx];
            return neighbour != null && neighbour.Next.Any(n => n.Column == column);
        }

        private static void AssignTypes(List<MapNode> nodes, MapConfig config, KarmaTier tier, GameRandom rng)
        {
            int lastRow = config.Rows - 1;

            foreach (MapNode node in nodes.Where(n => n.Row == 0)) Assign(node, MapNodeType.Masa);

            List<MapNode> restRow = nodes.Where(n => n.Row == lastRow).ToList();
            foreach (MapNode node in restRow) Assign(node, MapNodeType.Ocak);
            Assign(restRow[rng.Range(0, restRow.Count)], MapNodeType.Sunak);

            List<MapNode> middle = nodes.Where(n => n.Row > 0 && n.Row < lastRow).ToList();
            foreach (MapNode node in middle)
            {
                var candidates = MiddleTypes.Where(t => IsAllowed(node, t, config)).ToList();
                Assign(node, candidates.Count == 0 ? MapNodeType.Masa : PickWeighted(candidates, tier, rng));
            }

            EnsureTamga(middle, config, rng);
        }

        private static void Assign(MapNode node, MapNodeType type)
        {
            node.Type = type;
            node.IsAssigned = true;
        }

        private static bool IsAllowed(MapNode node, MapNodeType type, MapConfig config)
        {
            if (type == MapNodeType.ZorluMasa && node.Row < config.FirstEliteRow) return false;

            // Özel bir düğüm, bir önceki düğümle aynı türde olmaz.
            if (type != MapNodeType.Masa && node.Parents.Any(p => p.IsAssigned && p.Type == type)) return false;

            // Aynı yerden çıkan seçenekler birbirinin aynısı olmaz.
            foreach (MapNode parent in node.Parents)
            {
                if (parent.Next.Any(sibling => sibling != node && sibling.IsAssigned && sibling.Type == type)) return false;
            }
            return true;
        }

        private static MapNodeType PickWeighted(List<MapNodeType> candidates, KarmaTier tier, GameRandom rng)
        {
            double total = candidates.Sum(t => BaseWeight(t) * KarmaMultiplier(t, tier));
            double roll = rng.NextDouble() * total;
            foreach (MapNodeType type in candidates)
            {
                roll -= BaseWeight(type) * KarmaMultiplier(type, tier);
                if (roll < 0) return type;
            }
            return candidates[candidates.Count - 1];
        }

        /// <summary>Her katta en az bir Tamga Tezgâhı.</summary>
        private static void EnsureTamga(List<MapNode> middle, MapConfig config, GameRandom rng)
        {
            if (middle.Count == 0 || middle.Any(n => n.Type == MapNodeType.TamgaTezgahi)) return;

            var allowed = new List<MapNode>();
            foreach (MapNode node in middle)
            {
                MapNodeType previous = node.Type;
                node.IsAssigned = false;
                if (IsAllowed(node, MapNodeType.TamgaTezgahi, config)) allowed.Add(node);
                node.IsAssigned = true;
                node.Type = previous;
            }

            List<MapNode> pool = allowed.Count > 0 ? allowed : middle;
            Assign(pool[rng.Range(0, pool.Count)], MapNodeType.TamgaTezgahi);
        }
    }

    /// <summary>Oyuncunun harita üzerindeki konumu: yalnızca çizgiyle bağlı düğüme gidilebilir.</summary>
    public sealed class MapNavigator
    {
        private readonly List<MapNode> path = new List<MapNode>();

        public MapNavigator(FloorMap map) => Map = map;

        public FloorMap Map { get; }
        public MapNode Current => path.Count == 0 ? null : path[path.Count - 1];
        public IReadOnlyList<MapNode> Path => path;
        public bool AtBoss => Current == Map.Boss;

        public IEnumerable<MapNode> Available => Current == null ? Map.StartNodes : Current.Next;

        public bool CanMoveTo(MapNode node) => Available.Contains(node);

        public void MoveTo(MapNode node)
        {
            if (!CanMoveTo(node)) throw new InvalidOperationException($"{node} düğümüne buradan gidilemez");
            path.Add(node);
        }
    }
}
