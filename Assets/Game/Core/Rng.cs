namespace BattleGame.Core
{
    /// <summary>
    /// SplitMix64. Used instead of System.Random so every platform and runtime
    /// (Mono, IL2CPP, .NET) produces the same sequence for the same seed.
    /// </summary>
    public sealed class Rng
    {
        ulong _state;

        public Rng(ulong seed) { _state = seed; }

        public ulong State => _state;

        public ulong NextULong()
        {
            ulong z = _state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>Uniform integer in [minInclusive, maxExclusive).</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            ulong span = (ulong)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextULong() % span);
        }
    }
}
