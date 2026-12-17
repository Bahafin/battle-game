using System;
using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;

namespace BattleGame.Core.Data
{
    /// <summary>Checks a battle file against the content rules. An empty list means the battle is valid.</summary>
    public static class BattleValidator
    {
        public const int MinTurns = 8, MaxTurns = 12;
        public const int MinUnitsPerSide = 6, MaxUnitsPerSide = 12;
        public const int MinQuality = 80, MaxQuality = 125;
        /// <summary>Guns are slow, dull to move and dominate the counter proxy: a fun cap.</summary>
        public const int MaxGunsPerSide = 3;
        /// <summary>aiDamagePercentWithGeneral may differ from aiDamagePercent by this much; the AI side's worst case stays at or under MaxAiWorstCase.</summary>
        public const int MaxAiGeneralDelta = 15, MaxAiWorstCase = 200;

        static List<Hex> NearHexes(BattleDefinition def, Hex c)
        {
            var list = new List<Hex>();
            for (int row = 0; row < def.Height; row++)
                for (int col = 0; col < def.Width; col++)
                {
                    var h = Hex.FromOffset(col, row);
                    if (h.DistanceTo(c) <= 2) list.Add(h);
                }
            return list;
        }

        public static List<string> Validate(BattleDefinition def)
        {
            var errors = new List<string>();
            void Err(string m) => errors.Add(m);

            if (string.IsNullOrEmpty(def.Id)) Err("Battle id is empty");
            if (string.IsNullOrEmpty(def.Name)) Err("Battle name is empty");
            if (def.Sources.Count == 0) Err("No sources listed: every battle must record where its facts come from");
            if (string.IsNullOrEmpty(def.HistorySummary)) Err("historySummary is empty (needed for the \"what actually happened\" screen)");
            if (def.Era != null && !Generals.Eras.IsKnown(def.Era)) Err("era '" + def.Era + "' is unknown (use " + string.Join(", ", Generals.Eras.All) + ")");
            if (!TurnModes.IsKnown(def.TurnMode)) Err("turnMode '" + def.TurnMode + "' is unknown (use " + TurnModes.Simultaneous + " or " + TurnModes.UnitTurn + ")");
            if (def.MaxTurns < MinTurns || def.MaxTurns > MaxTurns) Err("maxTurns is " + def.MaxTurns + ", must be " + MinTurns + "-" + MaxTurns + " to fit a 10-15 minute session");
            if (def.BreakThreshold < 100 || def.BreakThreshold > 1000) Err("breakThreshold must be 100-1000 (per mille)");
            if (def.HistoricalWinner != 0 && def.HistoricalWinner != 1) Err("historicalWinner must be 0 or 1");
            if (def.Width <= 0 || def.Height <= 0) Err("Map is empty");

            bool InBounds(Hex h) => h.Col >= 0 && h.Col < def.Width && h.Row >= 0 && h.Row < def.Height;

            for (int i = 0; i < def.Sides.Length; i++)
            {
                var s = def.Sides[i];
                if (s == null) { Err("Side " + i + " is missing"); continue; }
                string p = "Side " + i + " (" + s.Name + ")";
                if (s.Weights.Sum != 100) Err(p + ": score weights sum to " + s.Weights.Sum + ", must be 100");
                if (s.Objectives.Count == 0) Err(p + ": no objectives defined");
                if (s.HomeEdge != "north" && s.HomeEdge != "south") Err(p + ": homeEdge must be \"north\" or \"south\"");
                if (s.AiDamagePercentWithGeneral != -1 && (s.AiDamagePercentWithGeneral < 1 || Math.Abs(s.AiDamagePercentWithGeneral - s.AiDamagePercent) > MaxAiGeneralDelta))
                    Err(p + ": aiDamagePercentWithGeneral must be -1 or within " + MaxAiGeneralDelta + " of aiDamagePercent");
                int aiPercent = s.AiDamagePercentWithGeneral != -1 ? s.AiDamagePercentWithGeneral : s.AiDamagePercent;
                if (aiPercent * Generals.GeneralValidator.MaxDealtAll / 100 > MaxAiWorstCase) Err(p + ": AI damage " + aiPercent + " with a general's bonus would pass " + MaxAiWorstCase);
                if (s.General != null && !Generals.GeneralValidator.IsValidId(s.General)) Err(p + ": general id is malformed");
                if (s.FlairTarget <= 0) Err(p + ": flairTarget must be positive");
                if (s.HistoricallyWon != (def.HistoricalWinner == i)) Err(p + ": historicallyWon disagrees with historicalWinner");
                if (s.Historical.LossPermille <= 0 || s.Historical.LossPermille > 1000) Err(p + ": historical lossPermille must be 1-1000");
                foreach (var o in s.Objectives)
                {
                    if (o.Type == ObjectiveType.BreakEnemy && (o.Target <= 0 || o.Target > 1000)) Err(p + ": breakEnemy target must be 1-1000");
                    if (o.Type == ObjectiveType.Survive && (o.Turns <= 0 || o.Turns > def.MaxTurns)) Err(p + ": survive turns must be 1-" + def.MaxTurns);
                    if ((o.Type == ObjectiveType.Hold || o.Type == ObjectiveType.Capture) && o.Hexes.Count == 0) Err(p + ": " + o.Type + " objective has no hexes");
                    foreach (var h in o.Hexes) if (!InBounds(h)) Err(p + ": objective hex " + h + " is off the map");
                }
                var z = s.Deployment;
                if (z.MinCol < 0 || z.MinRow < 0 || z.MaxCol >= def.Width || z.MaxRow >= def.Height || z.MinCol > z.MaxCol || z.MinRow > z.MaxRow)
                    Err(p + ": deployment zone is off the map or empty");
            }

            var ids = new HashSet<string>();
            var occupied = new Dictionary<Hex, string>();
            var perSide = new int[2];
            var guns = new int[2];
            foreach (var u in def.Units)
            {
                string p = "Unit " + u.Id;
                if (string.IsNullOrEmpty(u.Id)) { Err("A unit has no id"); continue; }
                if (!ids.Add(u.Id)) Err(p + ": duplicate id");
                if (u.Side != 0 && u.Side != 1) { Err(p + ": side must be 0 or 1"); continue; }
                perSide[u.Side]++;
                if (u.Strength <= 0) Err(p + ": strength must be positive");
                if (u.Morale <= 0 || u.Morale > 100) Err(p + ": morale must be 1-100");
                if (!InBounds(u.Position)) { Err(p + ": placed off the map at " + u.Position); continue; }
                bool reserve = u.Arrives != 0;
                if (reserve)
                {
                    // A reinforcement enters at its hex on its turn (or the nearest free hex): no deployment zone, no hex of its own.
                    if (u.Arrives < 2 || u.Arrives > def.MaxTurns - 1) Err(p + ": arrives must be 2-" + (def.MaxTurns - 1));
                }
                else if (occupied.TryGetValue(u.Position, out var other)) Err(p + ": shares hex " + u.Position + " with " + other);
                else occupied[u.Position] = u.Id;
                if (u.LockedUntil != 0 && (u.LockedUntil < 2 || u.LockedUntil > def.MaxTurns)) Err(p + ": lockedUntil must be 2-" + def.MaxTurns);
                if (u.LockedUntil != 0 && reserve && u.LockedUntil <= u.Arrives) Err(p + ": lockedUntil must be after the arrival turn");
                var side = def.Sides[u.Side];
                if (!reserve && side != null && !side.Deployment.Contains(u.Position)) Err(p + ": starts outside its side's deployment zone");
                if (u.Quality < MinQuality || u.Quality > MaxQuality) Err(p + ": quality must be " + MinQuality + "-" + MaxQuality);
                if (def.Terrain != null && !TerrainRules.IsPassable(def.TerrainAt(u.Position.Col, u.Position.Row), u.ProfileOrClass))
                    Err(p + ": starts on terrain it cannot enter");
                if (u.ProfileOrClass.Guns) guns[u.Side]++;
                if (reserve)
                    foreach (var h in def.Terrain != null ? NearHexes(def, u.Position) : new List<Hex>())
                        if (TerrainRules.IsWallLine(def.TerrainAt(h.Col, h.Row))) { Err(p + ": a reinforcement's entry hex is within 2 of a wall or gate (it could be placed on the wall)"); break; }
            }
            for (int i = 0; i < 2; i++)
            {
                if (perSide[i] < MinUnitsPerSide || perSide[i] > MaxUnitsPerSide)
                    Err("Side " + i + " has " + perSide[i] + " formations, must be " + MinUnitsPerSide + "-" + MaxUnitsPerSide);
                if (guns[i] > MaxGunsPerSide) Err("Side " + i + " has " + guns[i] + " artillery units, at most " + MaxGunsPerSide + " allowed");
            }

            foreach (var so in def.AiScript)
            {
                string p = "aiScript turn " + so.Turn + " unit " + so.UnitId;
                if (so.Turn < 1 || so.Turn > def.MaxTurns) Err(p + ": turn out of range");
                var unit = def.Units.Find(u => u.Id == so.UnitId);
                if (unit == null) { Err(p + ": unknown unit"); continue; }
                if (so.Order == OrderType.Attack || so.Order == OrderType.Charge)
                {
                    if (unit.ProfileOrClass.Guns) Err(p + ": guns cannot be scripted to attack or charge (they cannot fire after moving)");
                    var target = def.Units.Find(u => u.Id == so.TargetId);
                    if (target == null) Err(p + ": unknown target '" + so.TargetId + "'");
                    else if (target.Side == unit.Side) Err(p + ": target is on the same side");
                }
                if (so.Order == OrderType.Move && (!so.HasDestination || !InBounds(so.Destination))) Err(p + ": move needs a 'to' hex on the map");
            }

            foreach (var e in def.Events)
            {
                if (e.Turn < 1 || e.Turn > def.MaxTurns) Err("Event on turn " + e.Turn + " is outside the battle");
                foreach (var uid in e.Units) if (!ids.Contains(uid)) Err("Event on turn " + e.Turn + " names unknown unit '" + uid + "'");
                if (e.Units.Count > 0 && e.MoraleChange == 0) Err("Event on turn " + e.Turn + " lists units but changes no morale");
            }

            return errors;
        }
    }
}
