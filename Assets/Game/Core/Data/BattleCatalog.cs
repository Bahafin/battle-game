using System.Collections.Generic;
using BattleGame.Core.Json;

namespace BattleGame.Core.Data
{
    public sealed class CatalogEntry
    {
        public string Id;
        /// <summary>"free" or the id of the pack that unlocks it (the store side decides what that costs).</summary>
        public string Pack;
        /// <summary>Battle era ("ancient", "medieval", "earlymodern", "napoleonic", "modern"), or null when the index does not say.</summary>
        public string Era;
        /// <summary>"simultaneous" (default) or "unit-turn": the turn mode of the battle file. A unit-turn entry is a mode of another battle (<see cref="BaseId"/>), not a battle of its own.</summary>
        public string Mode = TurnModes.Simultaneous;
        /// <summary>For a unit-turn variant, the id of the Classic battle it is a mode of (so the select screen shows one card with two modes); null for a Classic battle.</summary>
        public string BaseId;
        public bool IsUnitTurn => Mode == TurnModes.UnitTurn;
    }

    /// <summary>The ordered list of battles the game offers, read from Resources/Battles/index.json. Order is the order shown.</summary>
    public static class BattleCatalog
    {
        /// <param name="includeUnitTurn">false (the default) leaves out the unit-turn variants, so a screen that cannot play them yet never lists them; the unit-turn UI, tests and BalanceRunner pass true.</param>
        public static List<CatalogEntry> FromJson(string json, bool includeUnitTurn = false)
        {
            var list = new List<CatalogEntry>();
            object root;
            try { root = MiniJson.Parse(json); }
            catch (JsonException e) { throw new BattleDataException("Invalid catalog JSON: " + e.Message); }
            if (!(root is Dictionary<string, object> o) || !o.TryGetValue("battles", out var arr) || !(arr is List<object> items))
                throw new BattleDataException("Catalog needs a \"battles\" array");
            var seen = new HashSet<string>();
            foreach (var item in items)
            {
                if (!(item is Dictionary<string, object> e) || !e.TryGetValue("id", out var id) || !(id is string sid) || sid.Length == 0)
                    throw new BattleDataException("Every catalog entry needs an \"id\"");
                if (!seen.Add(sid)) throw new BattleDataException("Duplicate battle id in catalog: " + sid);
                string pack = e.TryGetValue("pack", out var p) && p is string ps && ps.Length > 0 ? ps : "free";
                string era = e.TryGetValue("era", out var er) && er is string es && es.Length > 0 ? es : null;
                if (era != null && !Generals.Eras.IsKnown(era)) throw new BattleDataException("Catalog entry " + sid + ": unknown era '" + era + "'");
                string mode = e.TryGetValue("mode", out var m) && m is string ms && ms.Length > 0 ? ms : TurnModes.Simultaneous;
                if (!TurnModes.IsKnown(mode)) throw new BattleDataException("Catalog entry " + sid + ": unknown mode '" + mode + "'");
                string baseId = e.TryGetValue("base", out var bv) && bv is string bs && bs.Length > 0 ? bs : null;
                if (baseId != null && mode != TurnModes.UnitTurn) throw new BattleDataException("Catalog entry " + sid + ": only a unit-turn entry has a \"base\"");
                if (mode == TurnModes.UnitTurn && !includeUnitTurn) continue;
                list.Add(new CatalogEntry { Id = sid, Pack = pack, Era = era, Mode = mode, BaseId = baseId });
            }
            return list;
        }
    }
}
