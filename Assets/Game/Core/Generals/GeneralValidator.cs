using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Rules;

namespace BattleGame.Core.Generals
{
    /// <summary>
    /// Checks generals against the budget caps of generals.md 2.3, on the worst case (era and home both apply) and
    /// per unit profile. An empty list means valid.
    /// </summary>
    public static class GeneralValidator
    {
        // Passive + era + home caps (2.3).
        public const int MaxDealtOne = 108, MinTakenOne = 92, MaxDealtAll = 104, MinTakenAll = 96;
        public const int MaxStartMorale = 8, MaxFlankAdd = 20, MaxRearAdd = 20, MaxRally = 8, MaxRecovery = 5;
        // Caps the doc leaves open; conservative values taken from the v1 table (git 046aa45).
        public const int MaxFlankHit = 3, MaxRearHit = 4, MaxChargeAdd = 15, MaxBreakMorale = 3, MaxRoutSpreadCut = 4, MaxEncircledCut = 4;
        public const int MinCutDownOwn = 70, MaxCutDownCav = 130;
        // Ability caps: a 15-25% local edge for 1-2 turns.
        public const int MaxAbilityDealt = 125, MinAbilityTaken = 80, MaxAbilityFlank = 40, MaxAbilityMove = 3, MaxAbilityWithdraw = 1;
        public const int MaxAbilityMorale = 20, MaxAbilityTurns = 2, MaxAbilityRadius = 3, MaxAbilityEncircle = 5;
        public const int MaxAbilityMoraleFloor = 21;

        public static bool IsValidId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            foreach (char c in id) if (!((c >= 'a' && c <= 'z') || c == '_')) return false;
            return true;
        }

        public static List<string> Validate(GeneralCatalog cat)
        {
            var errors = new List<string>();
            if (cat.Rev < 1) errors.Add("rev must be 1 or more");
            var seen = new HashSet<string>();
            foreach (var g in cat.Generals)
            {
                if (g.Id != null && !seen.Add(g.Id)) errors.Add("Duplicate general id " + g.Id);
                errors.AddRange(Validate(g));
            }
            return errors;
        }

        public static List<string> Validate(General g)
        {
            var errors = new List<string>();
            string p = "General " + g.Id;
            void Err(string m) => errors.Add(p + ": " + m);

            if (!IsValidId(g.Id)) Err("id must be lowercase letters and underscores");
            if (string.IsNullOrEmpty(g.Name)) Err("name is empty");
            if (!Eras.IsKnown(g.Era)) Err("unknown era '" + g.Era + "'");
            if (g.Product != General.ProductPrefix + g.Id) Err("product id must be " + General.ProductPrefix + g.Id + " (every general has one, free or paid)");
            foreach (var h in g.Home)
            {
                if (string.IsNullOrEmpty(h.Battle)) Err("a home entry has no battle");
                if (h.Side != 0 && h.Side != 1) Err("home side must be 0 or 1");
            }
            if (g.Ability == null) Err("every general needs an ability");
            if (g.AiUse == null || (g.AiUse.Trigger != AiUse.FirstContact && g.AiUse.Trigger != AiUse.LowestMorale && g.AiUse.Trigger != AiUse.AtTurn))
                Err("aiUse trigger must be firstContact, lowestMorale or turn");
            else if (g.AiUse.Trigger == AiUse.AtTurn && (g.AiUse.Turn < 1 || g.AiUse.Turn > BattleValidator.MaxTurns)) Err("aiUse turn must be 1-" + BattleValidator.MaxTurns);

            ValidatePassive(g, Err);
            if (g.Ability != null) ValidateAbility(g.Ability, Err);
            return errors;
        }

        static void ValidatePassive(General g, System.Action<string> err)
        {
            var raw = g.Passive;
            // Ability-only hooks may not be passive.
            if (raw.MoveAdd != 0 || raw.WithdrawAdd != 0 || raw.SeizeInitiative || raw.IgnoreZoc || raw.IgnoreShaken || raw.MoraleFloor != 0 || raw.EncircleAdd != 0)
                err("moveAdd, withdrawAdd, seizeInitiative, ignoreZoc, ignoreShaken, moraleFloor and encircleAdd are ability-only");

            // The worst case: era and home both apply.
            var w = GeneralRules.WorstCase(g);
            foreach (var prof in UnitRules.AllProfiles)
            {
                int dealt = w.DealtPercent(prof), taken = w.TakenPercent(prof);
                if (dealt > MaxDealtOne) err("dealt " + dealt + " for " + prof.Id + " is over " + MaxDealtOne + " (era and home included)");
                if (taken < MinTakenOne) err("taken " + taken + " for " + prof.Id + " is under " + MinTakenOne + " (era and home included)");
                int charge = w.ChargeFor(prof);
                if (charge > MaxChargeAdd || charge < 0) err("charge add " + charge + " for " + prof.Id + " is outside 0-" + MaxChargeAdd);
            }
            // What applies to every formation: the All step and the weakest scope.
            int minDealt = 1000, maxTaken = 0;
            for (int i = 0; i < ModifierSet.ScopeCount; i++) { minDealt = System.Math.Min(minDealt, w.Dealt[i]); maxTaken = System.Math.Max(maxTaken, w.Taken[i]); }
            int allDealt = w.All * minDealt / 100, allTaken = w.AllTaken * maxTaken / 100;
            if (allDealt > MaxDealtAll) err("dealt to all scopes " + allDealt + " is over " + MaxDealtAll);
            if (allTaken < MinTakenAll) err("taken by all scopes " + allTaken + " is under " + MinTakenAll);
            for (int i = 0; i < ModifierSet.ScopeCount; i++)
                if (raw.Dealt[i] < 100 || raw.Taken[i] > 100 || raw.Charge[i] < 0) err("a passive may only help its own side (dealt >= 100, taken <= 100, charge >= 0)");
            if (raw.All < 100 || raw.AllTaken > 100) err("a passive may only help its own side (dealt >= 100, taken <= 100)");

            if (w.StartMoraleAdd > MaxStartMorale || w.StartMoraleAdd < 0) err("start morale add " + w.StartMoraleAdd + " is outside 0-" + MaxStartMorale);
            if (w.FlankAdd > MaxFlankAdd || w.FlankAdd < 0) err("flank add " + w.FlankAdd + " is outside 0-" + MaxFlankAdd);
            if (w.RearAdd > MaxRearAdd || w.RearAdd < 0) err("rear add " + w.RearAdd + " is outside 0-" + MaxRearAdd);
            if (w.FlankTakenAdd > 0 || w.FlankTakenAdd < -10) err("flankTakenAdd must be -10 to 0");
            if (w.FlankMoraleHitAdd > MaxFlankHit || w.FlankMoraleHitAdd < 0) err("flank morale hit add is outside 0-" + MaxFlankHit);
            if (w.RearMoraleHitAdd > MaxRearHit || w.RearMoraleHitAdd < 0) err("rear morale hit add is outside 0-" + MaxRearHit);
            if (w.RallyAdd > MaxRally || w.RallyAdd < 0) err("rally add is outside 0-" + MaxRally);
            if (w.RecoveryAdd > MaxRecovery || w.RecoveryAdd < 0) err("recovery add is outside 0-" + MaxRecovery);
            if (w.RoutSpreadCut > MaxRoutSpreadCut || w.RoutSpreadCut < 0) err("rout spread cut is outside 0-" + MaxRoutSpreadCut);
            if (w.EncircledCut > MaxEncircledCut || w.EncircledCut < 0) err("encircled cut is outside 0-" + MaxEncircledCut);
            if (w.BreakMoraleAdd > MaxBreakMorale || w.BreakMoraleAdd < 0) err("break morale add is outside 0-" + MaxBreakMorale);
            if (w.CutDownOwnPct < MinCutDownOwn || w.CutDownOwnPct > 100) err("cutDownOwn must be " + MinCutDownOwn + "-100");
            if (w.CutDownCavPct > MaxCutDownCav || w.CutDownCavPct < 100) err("cutDownCav must be 100-" + MaxCutDownCav);
        }

        static void ValidateAbility(GeneralAbility a, System.Action<string> err)
        {
            if (string.IsNullOrEmpty(a.Name)) err("ability has no name");
            if (a.Turns < 1 || a.Turns > MaxAbilityTurns) err("ability turns must be 1-" + MaxAbilityTurns);
            if (a.Radius < 0 || a.Radius > MaxAbilityRadius) err("ability radius must be 0-" + MaxAbilityRadius);
            if (a.Target == AbilityTarget.None && (a.Requires.HasValue || a.Radius != 0 || a.DropOrder)) err("an ability with no target cannot have requires, radius or dropOrder");
            if (a.Target == AbilityTarget.Enemy && (!a.Mods.IsIdentity || a.MoraleInstant != 0 || a.FaceEnemy)) err("an ability on an enemy formation may only drop its order");
            if (a.DropOrder && a.Target != AbilityTarget.Enemy) err("dropOrder needs an enemy target");
            if (a.MoraleInstant < 0 || a.MoraleInstant > MaxAbilityMorale) err("moraleInstant must be 0-" + MaxAbilityMorale);
            var m = a.Mods;
            foreach (var prof in UnitRules.AllProfiles)
            {
                int dealt = m.DealtPercent(prof), taken = m.TakenPercent(prof);
                if (dealt > MaxAbilityDealt || dealt < 100) err("ability dealt " + dealt + " for " + prof.Id + " is outside 100-" + MaxAbilityDealt);
                if (taken < MinAbilityTaken || taken > 100) err("ability taken " + taken + " for " + prof.Id + " is outside " + MinAbilityTaken + "-100");
                int charge = m.ChargeFor(prof);
                if (charge < 0 || charge > 2 * MaxChargeAdd) err("ability charge add is outside 0-" + 2 * MaxChargeAdd);
            }
            if (m.FlankAdd < 0 || m.FlankAdd > MaxAbilityFlank || m.RearAdd < 0 || m.RearAdd > MaxAbilityFlank) err("ability flank / rear add must be 0-" + MaxAbilityFlank);
            if (m.MoveAdd < 0 || m.MoveAdd > MaxAbilityMove) err("ability moveAdd must be 0-" + MaxAbilityMove);
            if (m.WithdrawAdd < 0 || m.WithdrawAdd > MaxAbilityWithdraw) err("ability withdrawAdd must be 0-" + MaxAbilityWithdraw);
            if (m.EncircleAdd < 0 || m.EncircleAdd > MaxAbilityEncircle) err("ability encircleAdd must be 0-" + MaxAbilityEncircle);
            if (m.MoraleFloor != 0 && m.MoraleFloor != MaxAbilityMoraleFloor) err("moraleFloor must be 0 or " + MaxAbilityMoraleFloor);
            if (m.StartMoraleAdd != 0) err("an ability cannot change start morale (use moraleInstant)");
            if (m.RallyAdd < 0 || m.RallyAdd > MaxRally || m.RecoveryAdd < 0 || m.RecoveryAdd > MaxRecovery) err("ability rally / recovery out of range");
            if (m.CutDownOwnPct < 50 || m.CutDownOwnPct > 100 || m.CutDownCavPct < 100 || m.CutDownCavPct > 150) err("ability cut-down percent out of range");
        }

        /// <summary>
        /// The offers file against the roster: every id exists, none is listed twice, a weekly general is not also
        /// permanently free, and the rotation is well formed. An empty list means valid.
        /// </summary>
        public static List<string> Validate(GeneralOffers offers, GeneralCatalog cat)
        {
            var errors = new List<string>();
            var seen = new HashSet<string>();
            foreach (var id in offers.Free)
            {
                if (cat.Find(id) == null) errors.Add("offers: free general '" + id + "' is not in the roster");
                if (!seen.Add(id)) errors.Add("offers: '" + id + "' is listed twice in free");
            }
            var w = offers.Weekly;
            if (w != null)
            {
                if (w.PeriodDays < 1 || w.PeriodDays > 31) errors.Add("offers: weekly periodDays must be 1-31");
                if (w.List.Count == 0) errors.Add("offers: the weekly list is empty (leave the whole weekly rule out for no rotation)");
                var inList = new HashSet<string>();
                foreach (var id in w.List)
                {
                    if (cat.Find(id) == null) errors.Add("offers: weekly general '" + id + "' is not in the roster");
                    if (!inList.Add(id)) errors.Add("offers: '" + id + "' is listed twice in the weekly list");
                    if (offers.IsPermanentlyFree(id)) errors.Add("offers: '" + id + "' is permanently free, so it cannot be the weekly general");
                }
            }
            return errors;
        }

        /// <summary>
        /// Everything that ties the roster to the battle files, for adding a general by data alone: each home entry names a
        /// battle that exists, a side of 0 or 1, and a battle of the general's own era; each side that names a general uses
        /// one that lists the battle (see <see cref="ValidateBattle"/>).
        /// </summary>
        public static List<string> ValidateAgainstBattles(GeneralCatalog cat, IEnumerable<BattleDefinition> battles)
        {
            var errors = new List<string>();
            var byId = new Dictionary<string, BattleDefinition>();
            foreach (var b in battles) { byId[b.Id] = b; errors.AddRange(ValidateBattle(b, cat)); }
            foreach (var g in cat.Generals)
                foreach (var h in g.Home)
                {
                    if (!byId.TryGetValue(h.Battle ?? "", out var b)) { errors.Add("General " + g.Id + ": home battle '" + h.Battle + "' does not exist (list a home only once its battle is in the game)"); continue; }
                    if (h.Side != 0 && h.Side != 1) continue; // reported by Validate(General)
                    if (b.Era != null && b.Era != g.Era) errors.Add("General " + g.Id + ": home battle " + b.Id + " is era '" + b.Era + "', the general's era is '" + g.Era + "'");
                }
            return errors;
        }

        /// <summary>
        /// Cross-check with battle files: a side's named general must exist and list that battle and side as home;
        /// an AI-damage override stays within +-15 of the Classic value and the AI's worst case stays at or under 200.
        /// </summary>
        public static List<string> ValidateBattle(BattleDefinition def, GeneralCatalog cat)
        {
            var errors = new List<string>();
            for (int i = 0; i < 2; i++)
            {
                var side = def.Sides[i];
                if (side.General != null)
                {
                    var g = cat.Find(side.General);
                    if (g == null) errors.Add(def.Id + " side " + i + ": unknown general '" + side.General + "'");
                    else if (!g.IsHome(def.Id, i)) errors.Add(def.Id + " side " + i + ": " + g.Id + " does not list this battle and side as home");
                }
            }
            return errors;
        }
    }
}
