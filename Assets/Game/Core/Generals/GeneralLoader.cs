using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Json;

namespace BattleGame.Core.Generals
{
    /// <summary>
    /// Reads generals.json. Stricter than BattleLoader on purpose: numbers must be whole (no fractions), flags must be
    /// true or false, and an unknown key is an error, so a typo can never silently turn a bonus off.
    /// Rule checks (caps, ids, eras) are done by GeneralValidator.
    /// </summary>
    public static class GeneralLoader
    {
        static readonly string[] ScopeKeys = { "infantry", "heavy", "cavalry", "ranged", "firearm", "guns" };

        public static GeneralCatalog FromJson(string json)
        {
            object root;
            try { root = MiniJson.Parse(json); }
            catch (JsonException e) { throw new BattleDataException("Invalid generals JSON: " + e.Message); }
            var o = Obj(root, "generals file");
            CheckKeys(o, "generals file", "rev", "generals");
            var cat = new GeneralCatalog { Rev = Int(o, "rev", "generals file") };
            var list = Arr(Get(o, "generals", "generals file"), "generals");
            for (int i = 0; i < list.Count; i++) cat.Generals.Add(ReadGeneral(Obj(list[i], "generals[" + i + "]"), "generals[" + i + "]"));
            return cat;
        }

        /// <summary>Reads offers.json: {"free": [ids], "weekly": {"start": "YYYY-MM-DD", "periodDays": 7, "list": [ids]}}; "weekly" is optional. Strict like the generals file.</summary>
        public static GeneralOffers OffersFromJson(string json)
        {
            object root;
            try { root = MiniJson.Parse(json); }
            catch (JsonException e) { throw new BattleDataException("Invalid offers JSON: " + e.Message); }
            var o = Obj(root, "offers file");
            CheckKeys(o, "offers file", "free", "weekly");
            var offers = new GeneralOffers();
            foreach (var v in Arr(Get(o, "free", "offers file"), "free"))
                offers.Free.Add(v as string ?? throw new BattleDataException("free must list general ids (strings)"));
            if (o.ContainsKey("weekly"))
            {
                const string wp = "weekly";
                var w = Obj(o["weekly"], wp);
                CheckKeys(w, wp, "start", "periodDays", "list");
                var rule = new WeeklyRule { PeriodDays = w.ContainsKey("periodDays") ? Int(w, "periodDays", wp) : 7 };
                rule.StartDay = ParseDay(Str(w, "start", wp), wp + ".start");
                foreach (var v in Arr(Get(w, "list", wp), wp + ".list"))
                    rule.List.Add(v as string ?? throw new BattleDataException(wp + ".list must list general ids (strings)"));
                offers.Weekly = rule;
            }
            return offers;
        }

        static int ParseDay(string text, string path)
        {
            // Exactly YYYY-MM-DD, nothing else, so a date can never be read two ways.
            bool ok = text.Length == 10 && text[4] == '-' && text[7] == '-';
            for (int i = 0; ok && i < 10; i++) if (i != 4 && i != 7 && (text[i] < '0' || text[i] > '9')) ok = false;
            if (!ok) throw new BattleDataException(path + " must be a date written YYYY-MM-DD");
            try { return GeneralOffers.DayOf(int.Parse(text.Substring(0, 4)), int.Parse(text.Substring(5, 2)), int.Parse(text.Substring(8, 2))); }
            catch (System.ArgumentOutOfRangeException) { throw new BattleDataException(path + " is not a real calendar date"); }
        }

        static General ReadGeneral(Dictionary<string, object> o, string path)
        {
            CheckKeys(o, path, "id", "name", "era", "product", "home", "passive", "ability", "aiUse");
            var g = new General
            {
                Id = Str(o, "id", path),
                Name = Str(o, "name", path),
                Era = Str(o, "era", path),
            };
            g.Product = o.ContainsKey("product") ? Str(o, "product", path) : General.ProductPrefix + g.Id;
            if (o.ContainsKey("home"))
            {
                var homes = Arr(o["home"], path + ".home");
                for (int i = 0; i < homes.Count; i++)
                {
                    string hp = path + ".home[" + i + "]";
                    var h = Obj(homes[i], hp);
                    CheckKeys(h, hp, "battle", "side");
                    g.Home.Add(new HomeRef { Battle = Str(h, "battle", hp), Side = Int(h, "side", hp) });
                }
            }
            g.Passive = ReadMods(Obj(Get(o, "passive", path), path + ".passive"), path + ".passive");
            if (o.ContainsKey("ability")) g.Ability = ReadAbility(Obj(o["ability"], path + ".ability"), path + ".ability");
            if (o.ContainsKey("aiUse"))
            {
                string ap = path + ".aiUse";
                var a = Obj(o["aiUse"], ap);
                CheckKeys(a, ap, "trigger", "turn");
                g.AiUse = new AiUse { Trigger = Str(a, "trigger", ap), Turn = a.ContainsKey("turn") ? Int(a, "turn", ap) : 0 };
            }
            return g;
        }

        static GeneralAbility ReadAbility(Dictionary<string, object> o, string path)
        {
            CheckKeys(o, path, "name", "target", "requires", "radius", "turns", "mods", "moraleInstant", "dropOrder", "faceEnemy");
            var a = new GeneralAbility { Name = Str(o, "name", path) };
            string target = Str(o, "target", path);
            switch (target)
            {
                case "none": a.Target = AbilityTarget.None; break;
                case "own": a.Target = AbilityTarget.Own; break;
                case "enemy": a.Target = AbilityTarget.Enemy; break;
                default: throw new BattleDataException(path + ".target: unknown target '" + target + "' (use none, own, enemy)");
            }
            if (o.ContainsKey("requires")) a.Requires = Scope(Str(o, "requires", path), path + ".requires");
            if (o.ContainsKey("radius")) a.Radius = Int(o, "radius", path);
            if (o.ContainsKey("turns")) a.Turns = Int(o, "turns", path);
            if (o.ContainsKey("mods")) a.Mods = ReadMods(Obj(o["mods"], path + ".mods"), path + ".mods");
            if (o.ContainsKey("moraleInstant")) a.MoraleInstant = Int(o, "moraleInstant", path);
            if (o.ContainsKey("dropOrder")) a.DropOrder = Bool(o, "dropOrder", path);
            if (o.ContainsKey("faceEnemy")) a.FaceEnemy = Bool(o, "faceEnemy", path);
            return a;
        }

        static ModScope Scope(string key, string path)
        {
            int i = System.Array.IndexOf(ScopeKeys, key);
            if (i < 0) throw new BattleDataException(path + ": unknown scope '" + key + "' (use " + string.Join(", ", ScopeKeys) + ")");
            return (ModScope)i;
        }

        static ModifierSet ReadMods(Dictionary<string, object> o, string path)
        {
            CheckKeys(o, path, "dealt", "taken", "charge", "flankAdd", "rearAdd", "flankTakenAdd", "flankMoraleHitAdd", "rearMoraleHitAdd",
                "startMorale", "rally", "recovery", "routSpreadCut", "encircledCut", "encircleAdd", "breakMorale",
                "cutDownOwn", "cutDownCav", "moveAdd", "withdrawAdd", "seizeInitiative", "ignoreZoc", "ignoreShaken", "moraleFloor");
            var m = new ModifierSet();
            if (o.ContainsKey("dealt")) ReadScoped(Obj(o["dealt"], path + ".dealt"), path + ".dealt", true, ref m.All, m.Dealt);
            if (o.ContainsKey("taken")) ReadScoped(Obj(o["taken"], path + ".taken"), path + ".taken", true, ref m.AllTaken, m.Taken);
            if (o.ContainsKey("charge")) { int unused = 0; ReadScoped(Obj(o["charge"], path + ".charge"), path + ".charge", false, ref unused, m.Charge); }
            m.FlankAdd = OptInt(o, "flankAdd", 0, path); m.RearAdd = OptInt(o, "rearAdd", 0, path); m.FlankTakenAdd = OptInt(o, "flankTakenAdd", 0, path);
            m.FlankMoraleHitAdd = OptInt(o, "flankMoraleHitAdd", 0, path); m.RearMoraleHitAdd = OptInt(o, "rearMoraleHitAdd", 0, path);
            m.StartMoraleAdd = OptInt(o, "startMorale", 0, path);
            m.RallyAdd = OptInt(o, "rally", 0, path); m.RecoveryAdd = OptInt(o, "recovery", 0, path);
            m.RoutSpreadCut = OptInt(o, "routSpreadCut", 0, path); m.EncircledCut = OptInt(o, "encircledCut", 0, path); m.EncircleAdd = OptInt(o, "encircleAdd", 0, path);
            m.BreakMoraleAdd = OptInt(o, "breakMorale", 0, path);
            m.CutDownOwnPct = OptInt(o, "cutDownOwn", 100, path); m.CutDownCavPct = OptInt(o, "cutDownCav", 100, path);
            m.MoveAdd = OptInt(o, "moveAdd", 0, path); m.WithdrawAdd = OptInt(o, "withdrawAdd", 0, path);
            m.SeizeInitiative = o.ContainsKey("seizeInitiative") && Bool(o, "seizeInitiative", path);
            m.IgnoreZoc = o.ContainsKey("ignoreZoc") && Bool(o, "ignoreZoc", path);
            m.IgnoreShaken = o.ContainsKey("ignoreShaken") && Bool(o, "ignoreShaken", path);
            m.MoraleFloor = OptInt(o, "moraleFloor", 0, path);
            return m;
        }

        static void ReadScoped(Dictionary<string, object> o, string path, bool allowAll, ref int all, int[] perScope)
        {
            foreach (var kv in o)
            {
                if (kv.Key == "all" && allowAll) { all = Int(o, "all", path); continue; }
                perScope[(int)Scope(kv.Key, path)] = Int(o, kv.Key, path);
            }
        }

        // ---- strict typed accessors ----

        static void CheckKeys(Dictionary<string, object> o, string path, params string[] allowed)
        {
            foreach (var k in o.Keys)
                if (System.Array.IndexOf(allowed, k) < 0) throw new BattleDataException(path + ": unknown key '" + k + "'");
        }

        static object Get(Dictionary<string, object> o, string key, string path)
        {
            if (!o.TryGetValue(key, out var v) || v == null) throw new BattleDataException(path + ": missing '" + key + "'");
            return v;
        }

        static Dictionary<string, object> Obj(object v, string path) =>
            v as Dictionary<string, object> ?? throw new BattleDataException(path + " must be an object");

        static List<object> Arr(object v, string path) =>
            v as List<object> ?? throw new BattleDataException(path + " must be an array");

        static string Str(Dictionary<string, object> o, string key, string path) =>
            Get(o, key, path) as string ?? throw new BattleDataException(path + "." + key + " must be a string");

        static bool Bool(Dictionary<string, object> o, string key, string path) =>
            Get(o, key, path) is bool b ? b : throw new BattleDataException(path + "." + key + " must be true or false");

        static int Int(Dictionary<string, object> o, string key, string path)
        {
            if (Get(o, key, path) is long l && l >= int.MinValue && l <= int.MaxValue) return (int)l;
            throw new BattleDataException(path + "." + key + " must be a whole number");
        }

        static int OptInt(Dictionary<string, object> o, string key, int fallback, string path) =>
            o.ContainsKey(key) ? Int(o, key, path) : fallback;
    }
}
