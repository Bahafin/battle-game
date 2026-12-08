using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;

namespace BattleGame.Core.Sim
{
    /// <summary>A rectangle of flat-top hexes in odd-q offset layout.</summary>
    public sealed class BattleMap
    {
        public readonly int Width;
        public readonly int Height;
        readonly Terrain[] _terrain;
        /// <summary>Gun hits taken by each wall or gate hex (Phase C). Empty in every battle that has no walls under fire.</summary>
        readonly Dictionary<Hex, int> _wallHits = new Dictionary<Hex, int>();
        /// <summary>True once any hex has changed terrain, so the fingerprint only grows in battles where that happened.</summary>
        public bool Changed { get; private set; }

        public BattleMap(int width, int height, Terrain[] terrain)
        {
            Width = width;
            Height = height;
            // A copy: a breach edits the map, never the battle definition (BalanceRunner replays the same definition).
            _terrain = (Terrain[])terrain.Clone();
        }

        public bool Contains(Hex h)
        {
            int col = h.Col, row = h.Row;
            return col >= 0 && col < Width && row >= 0 && row < Height;
        }

        public Terrain TerrainAt(Hex h) => _terrain[h.Row * Width + h.Col];

        public void SetTerrain(Hex h, Terrain t)
        {
            _terrain[h.Row * Width + h.Col] = t;
            Changed = true;
        }

        /// <summary>Gun hits a wall or gate hex has taken so far.</summary>
        public int WallHits(Hex h) => _wallHits.TryGetValue(h, out int n) ? n : 0;

        /// <summary>Hits a wall hex takes before it opens as a breach, and a gate hex (gates are weaker).</summary>
        public const int WallBreachHits = 6, GateBreachHits = 4;

        /// <summary>One gun strike on a unit standing on a wall or gate hex. Returns true when this hit opens a breach.</summary>
        public bool HitWall(Hex h)
        {
            var t = TerrainAt(h);
            if (!TerrainRules.IsWallLine(t)) return false;
            int n = WallHits(h) + 1;
            _wallHits[h] = n;
            Changed = true;
            if (n < (t == Terrain.Gate ? GateBreachHits : WallBreachHits)) return false;
            SetTerrain(h, Terrain.Breach);
            return true;
        }

        /// <summary>The map's changes as text for the fingerprint (empty when nothing has changed).</summary>
        public string ChangeFingerprint()
        {
            if (!Changed) return "";
            var sb = new System.Text.StringBuilder("|M");
            foreach (var h in AllHexes())
            {
                int hits = WallHits(h);
                if (hits > 0 || TerrainAt(h) == Terrain.Breach) sb.Append(h.Col).Append(',').Append(h.Row).Append(':').Append((int)TerrainAt(h)).Append('/').Append(hits).Append(';');
            }
            return sb.ToString();
        }

        /// <summary>All hexes in a fixed order (row by row), so iteration is deterministic.</summary>
        public IEnumerable<Hex> AllHexes()
        {
            for (int row = 0; row < Height; row++)
                for (int col = 0; col < Width; col++)
                    yield return Hex.FromOffset(col, row);
        }
    }
}
