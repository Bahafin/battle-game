using System.IO;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using NUnit.Framework;
using UnityEngine;
using Terrain = BattleGame.Core.Rules.Terrain;

namespace BattleGame.UnityView.Tests
{
    /// <summary>Phase C art: wall autotiling, the breach tile, art names for the select screens, and the new strings.</summary>
    public class PhaseCArtTests
    {
        static BattleDefinition Constantinople()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Assets/Game/Resources/Battles/constantinople.json");
            return BattleLoader.FromJson(File.ReadAllText(path));
        }

        [Test]
        public void ArtNames_FollowTheFileNames()
        {
            Assert.AreEqual("era_medieval", EraCatalog.EraArtId("medieval"));
            Assert.AreEqual("era_ancient", EraCatalog.EraArtId(EraCatalog.EraOf("free")));
            Assert.AreEqual("thumb_cannae", EraCatalog.ThumbArtId("cannae"));
        }

        [Test]
        public void EraAndThumbnailArt_ExistForEveryEraAndBattleThatHasOne()
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Assets/Game/Resources/Art");
            foreach (var era in new[] { "ancient", "medieval", "earlymodern", "napoleonic" })
                Assert.IsTrue(File.Exists(Path.Combine(dir, EraCatalog.EraArtId(era) + ".png")), era);
            Assert.IsTrue(File.Exists(Path.Combine(dir, EraCatalog.ThumbArtId("cannae") + ".png")));
        }

        [Test]
        public void WallMask_JoinsWallGateAndBreach_AndIgnoresOpenGround()
        {
            var def = Constantinople();
            int wallRow = -1;
            for (int r = 0; r < def.Height && wallRow < 0; r++) if (def.TerrainAt(1, r) == Terrain.Wall) wallRow = r;
            Assert.GreaterOrEqual(wallRow, 0, "Constantinople has a wall");
            int mask = ArtKit.WallMask(def, 1, wallRow);
            Assert.AreNotEqual(0, mask, "a wall hex in a wall line has wall neighbours");
            // every set bit points at a wall-like hex, every clear bit at something else (or off the map)
            var h = Hex.FromOffset(1, wallRow);
            for (int d = 0; d < 6; d++)
            {
                var n = h.Neighbor(d);
                bool wall = n.Col >= 0 && n.Col < def.Width && n.Row >= 0 && n.Row < def.Height && ArtKit.IsWallTile(def.TerrainAt(n.Col, n.Row));
                Assert.AreEqual(wall, (mask & (1 << d)) != 0, "direction " + d);
            }
            Assert.IsTrue(ArtKit.IsWallTile(Terrain.Breach));
            Assert.IsFalse(ArtKit.IsWallTile(Terrain.Works), "a stockade is not a wall");
        }

        [Test]
        public void BreachTile_IsOpaqueInTheMiddle_AndClearOutsideTheHex()
        {
            var def = Constantinople();
            int row = -1;
            for (int r = 0; r < def.Height && row < 0; r++) if (def.TerrainAt(1, r) == Terrain.Wall) row = r;
            bool was = ArtKit.KeepReadable;
            ArtKit.KeepReadable = true;
            try
            {
                var tex = ArtKit.BuildHexTile(def, 1, row, Terrain.Breach, out var size);
                Assert.Greater(size.x, 1.9f); Assert.Greater(size.y, 1.7f);
                Assert.AreEqual(255, tex.GetPixel(tex.width / 2, tex.height / 2).a * 255f, 1f);
                Assert.AreEqual(0, tex.GetPixel(0, 0).a * 255f, 1f, "the corner of the quad is outside the hex");
                Object.DestroyImmediate(tex);
            }
            finally { ArtKit.KeepReadable = was; }
        }

        [Test]
        public void NewStrings_AreInTheTable()
        {
            Assert.IsTrue(S.Has("badge.holds"));
            Assert.IsTrue(S.Has("fx.breach"));
        }
    }
}
