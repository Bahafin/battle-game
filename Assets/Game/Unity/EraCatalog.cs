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

        /// <summary>The section header above a run of battle cards.</summary>
        public static string Header(string era) => era == "ancient" ? S.T("era.header.ancient") : S.F("era.pack_header", char.ToUpperInvariant(era[0]) + era.Substring(1));

        /// <summary>The label on a battle card: the ancient era is free, anything else is a named pack.</summary>
        public static string PackLabel(string pack)
        {
            string era = EraOf(pack);
            if (era == "ancient") return S.T("era.label_free");
            return char.ToUpperInvariant(era[0]) + era.Substring(1) + " pack";
        }

        /// <summary>A taster or promotion badge for a pack ("First battle free", "-30% this week"), or null. The slot is drawn on the card; nothing fills it yet.</summary>
        public static string PromoBadge(string packId) => null;
    }
}
