using System;

namespace BattleGame.Core.Hexes
{
    /// <summary>
    /// Flat-top hex in axial coordinates. Directions run clockwise from north:
    /// 0 N, 1 NE, 2 SE, 3 S, 4 SW, 5 NW. Opposite direction is (d + 3) % 6.
    /// Battle files use "odd-q" offset coordinates (col, row), where odd columns sit half a hex lower.
    /// </summary>
    public readonly struct Hex : IEquatable<Hex>
    {
        public readonly int Q;
        public readonly int R;

        public Hex(int q, int r) { Q = q; R = r; }

        public int S => -Q - R;

        static readonly Hex[] Directions =
        {
            new Hex(0, -1), new Hex(1, -1), new Hex(1, 0),
            new Hex(0, 1), new Hex(-1, 1), new Hex(-1, 0),
        };

        public static Hex Direction(int d) => Directions[HexDir.Normalize(d)];

        public Hex Neighbor(int direction) => this + Direction(direction);

        public static Hex operator +(Hex a, Hex b) => new Hex(a.Q + b.Q, a.R + b.R);
        public static Hex operator -(Hex a, Hex b) => new Hex(a.Q - b.Q, a.R - b.R);
        public static bool operator ==(Hex a, Hex b) => a.Q == b.Q && a.R == b.R;
        public static bool operator !=(Hex a, Hex b) => !(a == b);

        public int DistanceTo(Hex other)
        {
            var d = this - other;
            return (Math.Abs(d.Q) + Math.Abs(d.R) + Math.Abs(d.S)) / 2;
        }

        /// <summary>Direction from this hex to an adjacent hex, or -1 when not adjacent.</summary>
        public int DirectionToNeighbor(Hex neighbor)
        {
            for (int d = 0; d < 6; d++)
                if (Neighbor(d) == neighbor) return d;
            return -1;
        }

        /// <summary>The direction whose step gets closest to the target. Ties go to the lowest index.</summary>
        public int RoughDirectionTo(Hex target)
        {
            int best = 0, bestDist = int.MaxValue;
            for (int d = 0; d < 6; d++)
            {
                int dist = Neighbor(d).DistanceTo(target);
                if (dist < bestDist) { bestDist = dist; best = d; }
            }
            return best;
        }

        public static Hex FromOffset(int col, int row) => new Hex(col, row - (col - (col & 1)) / 2);

        public int Col => Q;
        public int Row => R + (Q - (Q & 1)) / 2;

        public bool Equals(Hex other) => this == other;
        public override bool Equals(object obj) => obj is Hex h && this == h;
        public override int GetHashCode() => (Q * 397) ^ R;
        public override string ToString() => "(" + Col + "," + Row + ")";
    }

    public static class HexDir
    {
        public const int N = 0, NE = 1, SE = 2, S = 3, SW = 4, NW = 5;

        public static int Normalize(int d) => ((d % 6) + 6) % 6;
        public static int Opposite(int d) => Normalize(d + 3);

        static readonly string[] Names = { "N", "NE", "SE", "S", "SW", "NW" };
        public static string Name(int d) => Names[Normalize(d)];

        public static int Parse(string name)
        {
            for (int i = 0; i < 6; i++)
                if (string.Equals(Names[i], name, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }
    }
}
