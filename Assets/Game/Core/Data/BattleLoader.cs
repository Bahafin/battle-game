using System;
using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Json;
using BattleGame.Core.Rules;

namespace BattleGame.Core.Data
{
    public sealed class BattleDataException : Exception
    {
        public BattleDataException(string message) : base(message) { }
    }

    /// <summary>
    /// Reads a battle from JSON text. Coordinates in the file are [col, row] on the odd-q offset grid.
    /// Structural problems (wrong types, missing fields) throw BattleDataException;
    /// rule checks (weights sum to 100, units in their zones...) are done by BattleValidator.
    /// </summary>
    public static class BattleLoader
    {
        public static BattleDefinition FromJson(string json)
        {
            object root;
            try { root = MiniJson.Parse(json); }
            catch (JsonException e) { throw new BattleDataException("Invalid JSON: " + e.Message); }
            var o = Obj(root, "battle");

            var def = new BattleDefinition
            {
                Id = Str(o, "id", "battle"),
                Name = Str(o, "name", "battle"),
                Year = OptStr(o, "year"),
                Era = OptStr(o, "era"),
                TurnMode = OptStr(o, "turnMode") ?? TurnModes.Simultaneous,
                Briefing = OptStr(o, "briefing"),
                HistorySummary = OptStr(o, "historySummary"),
                MaxTurns = Int(o, "maxTurns", "battle"),
                BreakThreshold = OptInt(o, "breakThreshold", 700),
                HistoricalWinner = Int(o, "historicalWinner", "battle"),
            };
            foreach (var s in OptArr(o, "sources")) def.Sources.Add(s as string ?? "");

            // Map
            var map = Obj(Get(o, "map", "battle"), "map");
            var rows = Arr(Get(map, "rows", "map"), "map.rows");
            def.Height = rows.Count;
            def.Width = rows.Count > 0 && rows[0] is string first ? first.Length : 0;
            def.Terrain = new Terrain[def.Width * def.Height];
            for (int r = 0; r < rows.Count; r++)
            {
                if (!(rows[r] is string line)) throw new BattleDataException("map.rows[" + r + "] must be a string");
                if (line.Length != def.Width) throw new BattleDataException("map.rows[" + r + "] has " + line.Length + " hexes, expected " + def.Width);
                for (int c = 0; c < line.Length; c++)
                {
                    if (!TerrainRules.TryFromChar(line[c], out var t))
                        throw new BattleDataException("map.rows[" + r + "] column " + c + ": unknown terrain '" + line[c] + "'");
                    def.Terrain[r * def.Width + c] = t;
                }
            }

            // Sides
            var sides = Arr(Get(o, "sides", "battle"), "sides");
            if (sides.Count != 2) throw new BattleDataException("A battle needs exactly 2 sides, found " + sides.Count);
            for (int i = 0; i < 2; i++) def.Sides[i] = ReadSide(Obj(sides[i], "sides[" + i + "]"), i);

            // Units
            var units = Arr(Get(o, "units", "battle"), "units");
            for (int i = 0; i < units.Count; i++)
            {
                string path = "units[" + i + "]";
                var u = Obj(units[i], path);
                string facingName = Str(u, "facing", path);
                int facing = HexDir.Parse(facingName);
                if (facing < 0) throw new BattleDataException(path + ".facing: unknown direction '" + facingName + "' (use N, NE, SE, S, SW, NW)");
                UnitProfile profile;
                try { profile = UnitRules.ParseProfile(Str(u, "type", path)); }
                catch (FormatException e) { throw new BattleDataException(path + ".type: " + e.Message); }
                def.Units.Add(new UnitDefinition
                {
                    Id = Str(u, "id", path),
                    Name = Str(u, "name", path),
                    Side = Int(u, "side", path),
                    Type = profile.Class,
                    Profile = profile,
                    Position = HexAt(Get(u, "at", path), path + ".at"),
                    Facing = facing,
                    Strength = Int(u, "strength", path),
                    Morale = OptInt(u, "morale", 80),
                    Quality = OptInt(u, "quality", 100),
                    Arrives = OptInt(u, "arrives", 0),
                    LockedUntil = OptInt(u, "lockedUntil", 0),
                    HoldsPosition = u.TryGetValue("holdsPosition", out var hp) && hp is bool hpb && hpb,
                });
            }

            // AI script
            var script = OptArr(o, "aiScript");
            for (int i = 0; i < script.Count; i++)
            {
                string path = "aiScript[" + i + "]";
                var so = Obj(script[i], path);
                string orderName = Str(so, "order", path);
                if (!Order.TryParseType(orderName, out var type)) throw new BattleDataException(path + ".order: unknown order '" + orderName + "'");
                var entry = new ScriptedOrder { Turn = Int(so, "turn", path), UnitId = Str(so, "unit", path), Order = type, TargetId = OptStr(so, "target") };
                if (so.TryGetValue("to", out var to)) { entry.HasDestination = true; entry.Destination = HexAt(to, path + ".to"); }
                def.AiScript.Add(entry);
            }

            // Events
            var events = OptArr(o, "events");
            for (int i = 0; i < events.Count; i++)
            {
                string path = "events[" + i + "]";
                var e = Obj(events[i], path);
                var ev = new ScriptedEvent
                {
                    Turn = Int(e, "turn", path),
                    Text = Str(e, "text", path),
                    Side = OptInt(e, "side", -1),
                    MoraleChange = OptInt(e, "morale", 0),
                };
                foreach (var uid in OptArr(e, "units")) ev.Units.Add(uid as string ?? "");
                def.Events.Add(ev);
            }
            return def;
        }

        static SideDefinition ReadSide(Dictionary<string, object> o, int index)
        {
            string path = "sides[" + index + "]";
            var side = new SideDefinition
            {
                Index = index,
                Name = Str(o, "name", path),
                Commander = Str(o, "commander", path),
                HistoricallyWon = Bool(o, "historicallyWon", path),
                DifficultyTag = OptStr(o, "difficultyTag") ?? "Normal",
                HomeEdge = Str(o, "homeEdge", path),
                FlairTarget = OptInt(o, "flairTarget", 30),
                AiDamagePercent = OptInt(o, "aiDamagePercent", 100),
                AiDamagePercentWithGeneral = OptInt(o, "aiDamagePercentWithGeneral", -1),
                General = OptStr(o, "general"),
            };

            var w = Obj(Get(o, "weights", path), path + ".weights");
            side.Weights = new ScoreWeights
            {
                Objective = Int(w, "objective", path + ".weights"),
                Casualties = Int(w, "casualties", path + ".weights"),
                Tempo = Int(w, "tempo", path + ".weights"),
                Survival = Int(w, "survival", path + ".weights"),
                Flair = Int(w, "flair", path + ".weights"),
            };

            var objectives = Arr(Get(o, "objectives", path), path + ".objectives");
            for (int i = 0; i < objectives.Count; i++)
            {
                string opath = path + ".objectives[" + i + "]";
                var od = Obj(objectives[i], opath);
                var obj = new ObjectiveDefinition { Description = OptStr(od, "description") };
                string type = Str(od, "type", opath);
                switch (type)
                {
                    case "breakEnemy": obj.Type = ObjectiveType.BreakEnemy; obj.Target = Int(od, "target", opath); break;
                    case "survive": obj.Type = ObjectiveType.Survive; obj.Turns = Int(od, "turns", opath); break;
                    case "hold": obj.Type = ObjectiveType.Hold; break;
                    case "capture": obj.Type = ObjectiveType.Capture; break;
                    default: throw new BattleDataException(opath + ".type: unknown objective '" + type + "' (use breakEnemy, survive, hold, capture)");
                }
                if (obj.Type == ObjectiveType.Hold || obj.Type == ObjectiveType.Capture)
                {
                    var hexes = Arr(Get(od, "hexes", opath), opath + ".hexes");
                    for (int h = 0; h < hexes.Count; h++) obj.Hexes.Add(HexAt(hexes[h], opath + ".hexes[" + h + "]"));
                }
                side.Objectives.Add(obj);
            }

            var dz = Obj(Get(o, "deployment", path), path + ".deployment");
            side.Deployment = new DeploymentZone
            {
                MinCol = Int(dz, "minCol", path + ".deployment"),
                MaxCol = Int(dz, "maxCol", path + ".deployment"),
                MinRow = Int(dz, "minRow", path + ".deployment"),
                MaxRow = Int(dz, "maxRow", path + ".deployment"),
            };

            var h0 = Obj(Get(o, "historical", path), path + ".historical");
            string hp = path + ".historical";
            side.Historical = new HistoricalOutcome
            {
                LossPermille = Int(h0, "lossPermille", hp),
                ObjectivePermille = Int(h0, "objectivePermille", hp),
                CompletedTurn = OptInt(h0, "completedTurn", 0),
                SavedPermille = Int(h0, "savedPermille", hp),
                TurnsSurvived = Int(h0, "turnsSurvived", hp),
                FlairPoints = OptInt(h0, "flairPoints", 0),
                Note = OptStr(h0, "note"),
            };
            return side;
        }

        // ---- small typed accessors with readable error paths ----

        static object Get(Dictionary<string, object> o, string key, string path)
        {
            if (!o.TryGetValue(key, out var v) || v == null) throw new BattleDataException(path + ": missing '" + key + "'");
            return v;
        }

        static Dictionary<string, object> Obj(object v, string path) =>
            v as Dictionary<string, object> ?? throw new BattleDataException(path + " must be an object");

        static List<object> Arr(object v, string path) =>
            v as List<object> ?? throw new BattleDataException(path + " must be an array");

        static List<object> OptArr(Dictionary<string, object> o, string key) =>
            o.TryGetValue(key, out var v) && v is List<object> l ? l : new List<object>();

        static string Str(Dictionary<string, object> o, string key, string path) =>
            Get(o, key, path) as string ?? throw new BattleDataException(path + "." + key + " must be a string");

        static string OptStr(Dictionary<string, object> o, string key) =>
            o.TryGetValue(key, out var v) ? v as string : null;

        static int Int(Dictionary<string, object> o, string key, string path)
        {
            var v = Get(o, key, path);
            if (v is long l) return (int)l;
            throw new BattleDataException(path + "." + key + " must be a whole number");
        }

        static int OptInt(Dictionary<string, object> o, string key, int fallback) =>
            o.TryGetValue(key, out var v) && v is long l ? (int)l : fallback;

        static bool Bool(Dictionary<string, object> o, string key, string path) =>
            Get(o, key, path) is bool b ? b : throw new BattleDataException(path + "." + key + " must be true or false");

        static Hex HexAt(object v, string path)
        {
            var a = Arr(v, path);
            if (a.Count != 2 || !(a[0] is long c) || !(a[1] is long r)) throw new BattleDataException(path + " must be [col, row]");
            return Hex.FromOffset((int)c, (int)r);
        }
    }
}
