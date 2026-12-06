using System;
using System.Collections.Generic;
using System.Text;
using BattleGame.Core.Data;

namespace BattleGame.Core.Generals
{
    /// <summary>
    /// Chooses the AI side's general (generals.md 3.3). A pure function of the battle, the sides, the player's pick and the
    /// roster: no Rng, no string.GetHashCode, so it gives the same answer in every process and on every platform.
    /// Rule 0 (Classic stays Classic) is the caller's: ask only when the player has picked a general.
    /// </summary>
    public static class GeneralPicker
    {
        /// <summary>FNV-1a, 32 bit, over the UTF-8 bytes.</summary>
        public static uint Fnv1a32(string text)
        {
            uint h = 2166136261;
            foreach (byte b in Encoding.UTF8.GetBytes(text))
            {
                h ^= b;
                h *= 16777619;
            }
            return h;
        }

        /// <summary>The general for <paramref name="aiSide"/>, or null when the roster leaves nobody.</summary>
        public static General PickAi(BattleDefinition def, int aiSide, General player, GeneralCatalog cat)
        {
            // 1. The battle file names this side's historical general, and it is not the player's pick.
            string named = def.Sides[aiSide].General;
            if (named != null)
            {
                var g = cat.Find(named);
                if (g != null && g != player) return g;
            }

            // 2. The pool: everyone but the player's pick and but anyone whose home is this battle on the opposite side.
            var pool = new List<General>();
            foreach (var g in cat.Generals)
            {
                if (g == player || (player != null && g.Id == player.Id)) continue;
                if (g.IsHome(def.Id, 1 - aiSide)) continue;
                pool.Add(g);
            }
            if (pool.Count == 0) return null;

            // 3. Prefer the battle's era.
            if (def.Era != null)
            {
                var sameEra = pool.FindAll(g => g.Era == def.Era);
                if (sameEra.Count > 0) pool = sameEra;
            }

            // 4. Sorted by id, indexed by a stable hash.
            pool.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            uint h = Fnv1a32(def.Id + ":" + aiSide + ":" + cat.Rev);
            return pool[(int)(h % (uint)pool.Count)];
        }
    }
}
