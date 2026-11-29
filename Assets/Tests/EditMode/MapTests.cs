using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Map;
using ErlikMasasi.Story;
using NUnit.Framework;

namespace ErlikMasasi.Tests
{
    public class MapTests
    {
        private static IEnumerable<FloorMap> ManyMaps(KarmaTier tier, int count = 200, int floor = 3)
        {
            for (int seed = 0; seed < count; seed++) yield return MapGenerator.Generate(seed, floor, tier);
        }

        [Test]
        public void SameSeedFloorTier_SameMap()
        {
            string a = MapGenerator.Generate(123, 4, KarmaTier.Denge).Signature();
            string b = MapGenerator.Generate(123, 4, KarmaTier.Denge).Signature();
            Assert.AreEqual(a, b);
            Assert.AreNotEqual(a, MapGenerator.Generate(124, 4, KarmaTier.Denge).Signature());
        }

        [Test]
        public void Structure_FollowsBriefRules()
        {
            foreach (KarmaTier tier in System.Enum.GetValues(typeof(KarmaTier)))
            {
                foreach (FloorMap map in ManyMaps(tier))
                {
                    int lastRow = map.Rows - 1;
                    Assert.IsTrue(map.StartNodes.Any());
                    Assert.IsTrue(map.Nodes.Where(n => n.Row == 0).All(n => n.Type == MapNodeType.Masa), "Giriş satırı hep Masa");

                    var restRow = map.Nodes.Where(n => n.Row == lastRow).ToList();
                    Assert.AreEqual(1, restRow.Count(n => n.Type == MapNodeType.Sunak), "Bossdan önceki satırda bir Sunak");
                    Assert.IsTrue(restRow.All(n => n.Type == MapNodeType.Ocak || n.Type == MapNodeType.Sunak));
                    Assert.IsTrue(restRow.All(n => n.Next.Single() == map.Boss));

                    Assert.IsFalse(map.Nodes.Any(n => n.Type == MapNodeType.ZorluMasa && n.Row < 2), "Zorlu Masa 3. satırdan önce çıkmaz");
                    Assert.GreaterOrEqual(map.CountOf(MapNodeType.TamgaTezgahi), 1, "Her katta en az bir Tamga Tezgâhı");

                    foreach (MapNode node in map.Nodes)
                    {
                        if (node.Row < lastRow) Assert.IsNotEmpty(node.Next, $"{node} çıkmaz sokak");
                        if (node.Row > 0) Assert.IsNotEmpty(node.Parents, $"{node} ulaşılamaz");

                        foreach (MapNode child in node.Next.Where(c => c != map.Boss))
                        {
                            Assert.AreEqual(node.Row + 1, child.Row);
                            Assert.LessOrEqual(System.Math.Abs(child.Column - node.Column), 1);
                        }

                        // Ocak/Sunak satırı brifte sabit; farklılık kuralı ara satırlar için.
                        if (node.Row < lastRow - 1)
                        {
                            var childTypes = node.Next.Select(c => c.Type).ToList();
                            Assert.AreEqual(childTypes.Count, childTypes.Distinct().Count(), $"{node} çıkışları aynı türde");
                        }
                    }

                    AssertNoCrossing(map);
                }
            }
        }

        private static void AssertNoCrossing(FloorMap map)
        {
            var edges = map.Nodes.SelectMany(n => n.Next.Where(c => c != map.Boss).Select(c => (row: n.Row, from: n.Column, to: c.Column))).ToList();
            foreach (var e in edges)
            {
                foreach (var f in edges)
                {
                    if (e.row != f.row) continue;
                    bool crosses = e.from < f.from && e.to > f.to;
                    Assert.IsFalse(crosses, $"Satır {e.row}: {e.from}->{e.to} ile {f.from}->{f.to} kesişiyor");
                }
            }
        }

        [Test]
        public void KaraPath_HasMoreTents_AkPathHasMoreHearths()
        {
            double KaraTents = ManyMaps(KarmaTier.Kara).Average(m => m.CountOf(MapNodeType.KizlarinCadiri));
            double AkTents = ManyMaps(KarmaTier.Ak).Average(m => m.CountOf(MapNodeType.KizlarinCadiri));
            double KaraHearths = ManyMaps(KarmaTier.Kara).Average(m => m.CountOf(MapNodeType.Ocak));
            double AkHearths = ManyMaps(KarmaTier.Ak).Average(m => m.CountOf(MapNodeType.Ocak));

            TestContext.WriteLine($"Çadır/harita Kara {KaraTents:F2} · Ak {AkTents:F2} | Ocak/harita Kara {KaraHearths:F2} · Ak {AkHearths:F2}");
            Assert.Greater(KaraTents, AkTents * 2);
            Assert.Greater(AkHearths, KaraHearths);
        }

        [Test]
        public void Navigator_OnlyAllowsConnectedNodes()
        {
            FloorMap map = MapGenerator.Generate(5, 1, KarmaTier.Denge);
            var nav = new MapNavigator(map);
            MapNode start = map.StartNodes.First();
            MapNode notConnected = map.Nodes.FirstOrDefault(n => n.Row == 2);

            Assert.Throws<System.InvalidOperationException>(() => nav.MoveTo(notConnected));
            nav.MoveTo(start);

            while (!nav.AtBoss) nav.MoveTo(nav.Available.First());
            Assert.AreEqual(map.Rows + 1, nav.Path.Count);
        }
    }
}
