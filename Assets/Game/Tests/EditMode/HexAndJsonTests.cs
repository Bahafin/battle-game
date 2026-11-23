using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Json;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    public class HexTests
    {
        [Test]
        public void OffsetCoordinatesRoundTrip()
        {
            for (int col = 0; col < 15; col++)
                for (int row = 0; row < 15; row++)
                {
                    var h = Hex.FromOffset(col, row);
                    Assert.AreEqual(col, h.Col);
                    Assert.AreEqual(row, h.Row);
                }
        }

        [Test]
        public void NeighborsAreAtDistanceOneAndOppositesCancel()
        {
            var c = Hex.FromOffset(4, 4);
            for (int d = 0; d < 6; d++)
            {
                var n = c.Neighbor(d);
                Assert.AreEqual(1, c.DistanceTo(n));
                Assert.AreEqual(d, c.DirectionToNeighbor(n));
                Assert.AreEqual(c, n.Neighbor(HexDir.Opposite(d)));
            }
        }

        [Test]
        public void NorthAndSouthAreSameColumn()
        {
            var c = Hex.FromOffset(3, 4);
            Assert.AreEqual(Hex.FromOffset(3, 3), c.Neighbor(HexDir.N));
            Assert.AreEqual(Hex.FromOffset(3, 5), c.Neighbor(HexDir.S));
        }

        [Test]
        public void DistanceAlongAColumn()
        {
            Assert.AreEqual(5, Hex.FromOffset(2, 0).DistanceTo(Hex.FromOffset(2, 5)));
            Assert.AreEqual(4, Hex.FromOffset(0, 0).DistanceTo(Hex.FromOffset(4, 0)));
        }
    }

    public class JsonTests
    {
        [Test]
        public void ParsesNestedValues()
        {
            var o = (Dictionary<string, object>)MiniJson.Parse("{\"a\": [1, 2.5, \"x\\n\"], \"b\": {\"c\": true, \"d\": null}}");
            var a = (List<object>)o["a"];
            Assert.AreEqual(1L, a[0]);
            Assert.AreEqual(2.5, a[1]);
            Assert.AreEqual("x\n", a[2]);
            var b = (Dictionary<string, object>)o["b"];
            Assert.AreEqual(true, b["c"]);
            Assert.IsNull(b["d"]);
        }

        [Test]
        public void WriteThenParseRoundTrips()
        {
            var original = new Dictionary<string, object> { { "n", 42L }, { "s", "quote \" and \\ slash" }, { "l", new List<object> { 1L, false } } };
            string json = MiniJson.Write(original, pretty: true);
            Assert.AreEqual(MiniJson.Write(original), MiniJson.Write(MiniJson.Parse(json)));
        }

        [Test]
        public void ErrorsReportTheLine()
        {
            var ex = Assert.Throws<JsonException>(() => MiniJson.Parse("{\n\"a\": 1,\n\"b\" 2}"));
            StringAssert.Contains("line 3", ex.Message);
        }
    }
}
