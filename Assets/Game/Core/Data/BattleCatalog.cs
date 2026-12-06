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
    }

    /// <summary>The ordered list of battles the game offers, read from Resources/Battles/index.json. Order is the order shown.</summary>
    public static class BattleCatalog
    {
        public static List<CatalogEntry> FromJson(string json)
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
                list.Add(new CatalogEntry { Id = sid, Pack = pack, Era = era });
            }
            return list;
        }
    }
}
