namespace BattleGame.UnityView
{
    /// <summary>
    /// How battles are grouped into era packs on the battle-select screen (docs/design/era-packs-ui.md). The data keeps one
    /// "pack" id per battle (free, ancient, ...); this maps it to an era section, and lists the paid eras that are announced but
    /// not built. UI structure only: nothing here sells or unlocks anything.
    /// </summary>
    public static class EraCatalog
    {
        public sealed class Coming
        {
            public readonly string Id, NameKey, YearsKey, BlurbKey;
            public Coming(string id, string nameKey, string yearsKey, string blurbKey) { Id = id; NameKey = nameKey; YearsKey = yearsKey; BlurbKey = blurbKey; }
        }

        /// <summary>Paid eras shown as locked "coming soon" cards after the playable ones.</summary>
        public static readonly Coming[] ComingSoon =
        {
            new Coming("medieval", "era.medieval.name", "era.medieval.years", "era.medieval.blurb"),
            new Coming("napoleonic", "era.napoleonic.name", "era.napoleonic.years", "era.napoleonic.blurb"),
        };

        /// <summary>The ancient era is free (cannae is "free", the other three "ancient"); every other pack is its own era.</summary>
        public static string EraOf(string pack) => string.IsNullOrEmpty(pack) || pack == "free" || pack == "ancient" ? "ancient" : pack;

        /// <summary>Resources/Art name of an era's card picture (era_ancient, era_medieval, ...). The view loads it if it exists and falls back to text if not.</summary>
        public static string EraArtId(string era) => "era_" + era;

        /// <summary>Resources/Art name of a battle's select-screen thumbnail (thumb_cannae, ...).</summary>
        public static string ThumbArtId(string battleId) => "thumb_" + battleId;

        /// <summary>The section header above a run of battle cards.</summary>
        public static string Header(string era)
        {
            if (era == "ancient") return S.T("era.header.ancient");
            foreach (var c in ComingSoon) if (c.Id == era) return S.T(c.NameKey);
            return S.F("era.pack_header", char.ToUpperInvariant(era[0]) + era.Substring(1));
        }

        /// <summary>Battles that have no online leaderboard yet; the leaderboard screen says so instead of asking the service.</summary>
        public static bool HasOnlineBoards(string battleId) => battleId != "mohacs" && battleId != "waterloo" && battleId != "austerlitz" && battleId != "vienna" && battleId != "constantinople" && !battleId.EndsWith("_unit");

        /// <summary>Shows the "army sizes are scaled for play" line on a briefing. Pending the owner's confirmation; set false to hide it.</summary>
        public const bool ShowScenarioNote = true;

        /// <summary>The label on a battle card: the ancient era is free, anything else is a named pack.</summary>
        public static string PackLabel(string pack)
        {
            string era = EraOf(pack);
            if (era == "ancient") return S.T("era.label_free");
            foreach (var c in ComingSoon) if (c.Id == era) return S.F("era.pack_label", S.T(c.NameKey));
            return char.ToUpperInvariant(era[0]) + era.Substring(1) + " pack";
        }

        /// <summary>A taster or promotion badge for a pack ("First battle free", "-30% this week"), or null. The slot is drawn on the card; nothing fills it yet.</summary>
        public static string PromoBadge(string packId) => null;
    }
}
