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

        public BattleMap(int width, int height, Terrain[] terrain)
        {
            Width = width;
            Height = height;
            _terrain = terrain;
        }

        public bool Contains(Hex h)
        {
            int col = h.Col, row = h.Row;
            return col >= 0 && col < Width && row >= 0 && row < Height;
        }

        public Terrain TerrainAt(Hex h) => _terrain[h.Row * Width + h.Col];

        /// <summary>All hexes in a fixed order (row by row), so iteration is deterministic.</summary>
        public IEnumerable<Hex> AllHexes()
        {
            for (int row = 0; row < Height; row++)
                for (int col = 0; col < Width; col++)
                    yield return Hex.FromOffset(col, row);
        }
    }
}
