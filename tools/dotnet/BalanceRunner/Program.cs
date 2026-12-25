using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BattleGame.Core.Generals;
using BattleGame.Core.Data;
using BattleGame.Core.Scoring;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;

// AI-vs-AI batch runs for side balance (target: each side wins 35-65% of runs), and a text view of one battle.
//   dotnet run --project tools/dotnet/BalanceRunner -- --runs 200
//   dotnet run --project tools/dotnet/BalanceRunner -- --watch 42
//   dotnet run --project tools/dotnet/BalanceRunner -- --battle path/to/battle.json --runs 100
//   dotnet run --project tools/dotnet/BalanceRunner -- --manual   (writes docs/design/manual-tables.json)
// Generals (with --human <style>): --general <id|all|none> (default none), --ai-general <auto|none|id> (default auto),
//   --ability <auto|never|turn:N> (default auto: the general's own aiUse hint).  --sweep runs the generals.md 2.4 gate over
//   every battle, side and style for none + each general and prints a markdown table (--runs, --generals-file <path>).
static class Program
{
    static int Main(string[] args)
    {
        if (Array.IndexOf(args, "--manual") >= 0) return ManualTables.Write(Arg(args, "--manual"));
        Symmetric = Array.IndexOf(args, "--symmetric") >= 0; // the old 35-65 band for both sides
        Cadet = (Arg(args, "--cadet") ?? "no") == "yes";   // judge greedy and AI-vs-AI cells against the Cadet bands
        if (Array.IndexOf(args, "--sweep") >= 0) return Sweep(args);
        string battlePath = Arg(args, "--battle") ?? FindBattle("cannae");
        int runs = int.Parse(Arg(args, "--runs") ?? "200");
        string watch = Arg(args, "--watch");

        var def = BattleLoader.FromJson(File.ReadAllText(battlePath));
        // --unit-turn plays the file in unit-turn mode even if it is a Classic battle (a quick what-if); the *_unit battle files already say so.
        if (Array.IndexOf(args, "--unit-turn") >= 0) def.TurnMode = TurnModes.UnitTurn;
        if (Array.IndexOf(args, "--no-stances") >= 0) BattleGame.Core.AI.EnemyAI.StanceMask = 0; // A/B: the unit-turn AI as before Stage 3
        if (Arg(args, "--stances") != null) BattleGame.Core.AI.EnemyAI.StanceMask = int.Parse(Arg(args, "--stances")); // bits: 1/2 Defend side 0/1, 4/8 Wait side 0/1
        var errors = Array.IndexOf(args, "--novalidate") >= 0 ? new System.Collections.Generic.List<string>() : BattleValidator.Validate(def); // --novalidate: 1v1 duel files for unit-matchup checks
        if (errors.Count > 0)
        {
            Console.WriteLine("Battle file has errors:");
            foreach (var e in errors) Console.WriteLine("  - " + e);
            return 1;
        }

        if (watch != null) { Watch(def, ulong.Parse(watch)); return 0; }
        if (Array.IndexOf(args, "--noscript") >= 0) def.AiScript.Clear(); // both sides lose the historical orders
        string human = Arg(args, "--human");
        string show = Arg(args, "--show");
        if (human != null && show != null) { ShowProxy(def, human, int.Parse(Arg(args, "--side") ?? "1"), ulong.Parse(show)); return 0; }
        if (human != null) { HumanProxies(def, human, runs, (Arg(args, "--cadet") ?? "no") == "yes", Gen.From(args)); return 0; }

        Console.WriteLine(def.Name + " (" + def.Year + "): " + runs + " AI-vs-AI runs");
        Console.WriteLine("Benchmarks: " + def.Sides[0].Name + " " + Scorer.Benchmark(def, 0) + ", " + def.Sides[1].Name + " " + Scorer.Benchmark(def, 1));
        var wins = new int[2];
        var score = new long[2];
        long turns = 0;
        for (int i = 0; i < runs; i++)
        {
            var s = Play(def, (ulong)(i + 1));
            var r = s.GetResult();
            wins[r.Winner]++;
            turns += r.TurnsPlayed;
            for (int side = 0; side < 2; side++)
            {
                var o = side == r.PlayerSide ? r.PlayerOutcome : r.EnemyOutcome;
                score[side] += Scorer.Score(def.Sides[side], o, def.MaxTurns).Total;
            }
        }
        for (int side = 0; side < 2; side++)
        {
            int pct = wins[side] * 100 / runs;
            var (lo, hi) = Band(def, side);
            string flag = pct < lo || pct > hi ? "  <-- outside " + lo + "-" + hi + "% target" : "";
            Console.WriteLine($"  {def.Sides[side].Name,-10} wins {pct,3}%   avg score {score[side] / runs,3}{flag}");
        }
        Console.WriteLine($"  Average length: {(double)turns / runs:0.0} turns of {def.MaxTurns}");
        return 0;
    }

    // A stand-in for a person: plays one side with a simple style against the scripted AI on the other.
    //   turtle: never gives an order (every formation holds)   greedy: the AI's own scoring, minus the historical script
    //   counter: attacks what it can reach, never advances      scripted: the full AI, historical script included
    /// <summary>Which generals a proxy game uses (all null = Classic).</summary>
    sealed class Gen
    {
        public GeneralCatalog Catalog;
        public General Player;
        public bool All;
        public string AiMode = "auto";   // auto | none | an id
        public string Ability = "auto";  // auto | never | turn:N

        public static Gen From(string[] args)
        {
            var g = new Gen { AiMode = Arg(args, "--ai-general") ?? "auto", Ability = Arg(args, "--ability") ?? "auto" };
            string id = Arg(args, "--general") ?? "none";
            if (id != "none" || g.AiMode != "auto" && g.AiMode != "none") g.Catalog = LoadCatalog(Arg(args, "--generals-file"));
            g.All = id == "all";
            if (id != "none" && id != "all") g.Player = g.Catalog.Find(id) ?? throw new ArgumentException("Unknown general " + id);
            return g;
        }

        public Gen With(General player) => new Gen { Catalog = Catalog, Player = player, AiMode = AiMode, Ability = Ability };
    }

    static GeneralCatalog LoadCatalog(string path)
    {
        path = path ?? FindFile(Path.Combine("Assets", "Game", "Resources", "Generals", "generals.json"));
        return GeneralLoader.FromJson(File.ReadAllText(path));
    }

    static BattleSession StartProxy(BattleDefinition def, int side, bool cadet, ulong seed, Gen g)
    {
        var diff = cadet ? Difficulty.Cadet : Difficulty.Normal;
        if (g == null || g.Catalog == null) return BattleSession.Start(def, side, diff, seed);
        General aiOverride = null;
        bool noAi = g.AiMode == "none";
        if (g.AiMode != "auto" && !noAi) aiOverride = g.Catalog.Find(g.AiMode) ?? throw new ArgumentException("Unknown AI general " + g.AiMode);
        return BattleSession.Start(def, side, diff, seed, g.Player, g.Catalog, aiOverride, noAi);
    }

    static void MaybeUseAbility(BattleSession s, Gen g)
    {
        if (g == null || s.PlayerGeneral == null || s.AbilityUsed || g.Ability == "never") return;
        if (g.Ability == "auto")
        {
            var pa = BattleGame.Core.AI.EnemyAI.DecideAbility(s.State, s.PlayerSide);
            if (pa != null) s.TryUseAbility(pa.TargetId, out _);
            return;
        }
        if (g.Ability.StartsWith("turn:") && s.State.Turn == int.Parse(g.Ability.Substring(5)))
        {
            if (!s.TryUseAbility(null, out _))
                foreach (var u in s.State.Units.OrderBy(u => u.Id, StringComparer.Ordinal))
                    if (u.Side == s.PlayerSide && s.TryUseAbility(u.Id, out _)) break;
        }
    }

    // One proxy run per seed 1..runs, in parallel (each run is independent and deterministic).
    static (int won, long score, long turns) RunProxy(BattleDefinition def, int side, string style, int runs, bool cadet, Gen g)
    {
        int won = 0; long score = 0, turns = 0;
        Parallel.For(1, runs + 1, i =>
        {
            var s = StartProxy(def, side, cadet, (ulong)i, g);
            s.BeginBattle();
            while (s.Phase == BattlePhase.Command)
            {
                MaybeUseAbility(s, g);
                if (s.State.UnitTurn) { PlayUnitTurnRound(s, style); continue; }
                foreach (var o in PlayerOrders(s, style)) s.TryIssueOrder(o, out _);
                s.EndTurn();
            }
            var r = s.GetResult();
            if (r.Winner == side) Interlocked.Increment(ref won);
            Interlocked.Add(ref score, r.Score.Total);
            Interlocked.Add(ref turns, r.TurnsPlayed);
        });
        return (won, score, turns);
    }

    // A stand-in for a person: plays one side with a simple style against the scripted AI on the other.
    //   turtle: never gives an order (every formation holds)   greedy: the AI's own scoring, minus the historical script
    //   counter: attacks what it can reach, never advances      scripted: the full AI, historical script included
    static void HumanProxies(BattleDefinition def, string style, int runs, bool cadet, Gen gen)
    {
        var players = new System.Collections.Generic.List<General> { gen.Player };
        if (gen.All) { players.Clear(); players.AddRange(gen.Catalog.Generals); }
        foreach (var player in players)
        {
            var g = gen.With(player);
            Console.WriteLine(def.Name + ": a '" + style + "' player against the scripted AI, " + runs + " runs per side" + (cadet ? " (Cadet)" : "")
                + (player != null ? ", general " + player.Id : "") + (gen.Catalog != null ? ", AI general " + gen.AiMode : ""));
            for (int side = 0; side < 2; side++)
            {
                var (won, score, turns) = RunProxy(def, side, style, runs, cadet, g);
                // Targets: doing nothing or only waiting must lose; plain aggression should be a fair fight, not a walkover.
                int pct = won * 100 / runs;
                Console.WriteLine($"  as {def.Sides[side].Name,-10} wins {pct,3}%   avg score {score / runs,3}   avg length {(double)turns / runs:0.0} turns{(Bad(def, side, style, pct) ? "  <-- outside target" : "")}");
            }
        }
    }

    // One round of a unit-turn battle: the proxy answers each of its own activations as it comes up (the AI's are played by the session).
    //   turtle: defends in place   counter: the AI's choice minus advancing (a Move becomes a Defend)   greedy: the AI's own choice, no script
    //   scripted: the full AI, historical script included
    static void PlayUnitTurnRound(BattleSession s, string style)
    {
        for (var u = s.GetActor(); u != null; u = s.GetActor())
        {
            var o = UnitTurnOrder(s, u, style);
            if (!s.TryIssueActivation(o, out _) && !s.TryIssueActivation(u.State == FormationState.Routing ? BattleGame.Core.Rules.Order.Rally(u.Id) : BattleGame.Core.Rules.Order.Hold(u.Id), out var err))
                throw new InvalidOperationException(err);
        }
        s.EndRound();
    }

    static BattleGame.Core.Rules.Order UnitTurnOrder(BattleSession s, Formation u, string style)
    {
        if (u.State == FormationState.Routing) return BattleGame.Core.Rules.Order.Rally(u.Id);
        switch (style)
        {
            case "turtle": return BattleGame.Core.Rules.Order.Defend(u.Id);
            case "scripted": return BattleGame.Core.AI.EnemyAI.DecideOne(s.State, u);
            case "counter":
                var c = BattleGame.Core.AI.EnemyAI.DecideOne(s.State, u, false);
                return c.Type == BattleGame.Core.Rules.OrderType.Move ? BattleGame.Core.Rules.Order.Defend(u.Id) : c;
            default: return BattleGame.Core.AI.EnemyAI.DecideOne(s.State, u, false);
        }
    }

    // The gate (docs/design/balance-unit-turn.md, "History-weighted gate"). Default: the side that won historically must win
    // more often than the side that lost, so the historical loser plays the harder game. --symmetric restores the old
    // 35-65 band for both sides.
    static bool Symmetric;
    public const int LoserLo = 20, LoserHi = 40, WinnerLo = 60, WinnerHi = 80;
    public const int CounterLoserMax = 35, CounterWinnerMax = 80; // the winner's counter may not exceed the ceiling of its greedy band

    /// <summary>Allowed win percent for greedy play and AI vs AI.</summary>
    static (int lo, int hi) Band(BattleDefinition def, int side) =>
        Symmetric ? (35, 65) : Cadet ? (side == def.HistoricalWinner ? (CadetWinnerLo, CadetWinnerHi) : (CadetLoserLo, CadetLoserHi))
        : side == def.HistoricalWinner ? (WinnerLo, WinnerHi) : (LoserLo, LoserHi);

    // Cadet (the easy level) must mean something: the historical loser gets a fair fight, the winner is very likely to win.
    static bool Cadet;
    public const int CadetLoserLo = 45, CadetLoserHi = 70, CadetWinnerLo = 75, CadetWinnerHi = 95;

    static bool Bad(BattleDefinition def, int side, string style, int pct)
    {
        if (style == "turtle") return pct > (Cadet ? 25 : 15);
        if (style == "counter") return pct > (Cadet ? (side == def.HistoricalWinner ? 100 : 60) : Symmetric || side != def.HistoricalWinner ? CounterLoserMax : CounterWinnerMax);
        if (style != "greedy") return false;
        var (lo, hi) = Band(def, side);
        return pct < lo || pct > hi;
    }

    // generals.md 2.4: every battle x side x style, Classic and each general (AI general auto), as a markdown table.
    static int Sweep(string[] args)
    {
        int runs = int.Parse(Arg(args, "--runs") ?? "200");
        var cat = LoadCatalog(Arg(args, "--generals-file"));
        var styles = new[] { "turtle", "counter", "greedy", "scripted" };
        // --generals a,b limits the columns (the AI general is still chosen from the whole roster).
        string only_g = Arg(args, "--generals");
        var columns = only_g == null ? cat.Generals : cat.Generals.Where(g => only_g.Split(',').Contains(g.Id)).ToList();
        var baseGen = new Gen { Catalog = cat, AiMode = Arg(args, "--ai-general") ?? "auto", Ability = Arg(args, "--ability") ?? "auto" };
        var dir = Path.GetDirectoryName(FindBattle("cannae"));
        // Every battle in index.json, in its order, so a new battle is swept without touching this tool.
        // Unit-turn variants are swept only with --unit-turn (their own proxies and targets), Classic battles only without it.
        bool unit = Array.IndexOf(args, "--unit-turn") >= 0;
        var battles = BattleCatalog.FromJson(File.ReadAllText(Path.Combine(dir, "index.json")), true).Where(e => e.IsUnitTurn == unit).Select(e => e.Id).ToArray();
        string only = Arg(args, "--only");
        if (only != null) battles = battles.Where(x => x == only).ToArray();
        // --ai-delta N: the AI side's damage percent with a general is its Classic percent + N (tuning lever, generals.md 3.3).
        int aiDelta = int.Parse(Arg(args, "--ai-delta") ?? "0");
        Console.WriteLine("Rev " + cat.Rev + ", " + runs + " runs per cell, AI general " + baseGen.AiMode + ", ability " + baseGen.Ability + ". Cells are win% for the player; (+n) is the change against Classic.");
        Console.WriteLine();
        Console.Write("| Battle | Side | Style | Classic |");
        foreach (var gn in columns) Console.Write(" " + gn.Id + " |");
        Console.WriteLine();
        Console.WriteLine("|---|---|---|---|" + string.Concat(columns.Select(_ => "---|")));
        int bad = 0;
        foreach (var b in battles)
        {
            var def = BattleLoader.FromJson(File.ReadAllText(Path.Combine(dir, b + ".json")));
            if (Arg(args, "--ai-delta") != null)
                foreach (var sd in def.Sides) sd.AiDamagePercentWithGeneral = sd.AiDamagePercent + aiDelta;
            for (int side = 0; side < 2; side++)
                foreach (var style in styles)
                {
                    int classic = RunProxy(def, side, style, runs, false, new Gen { Catalog = null }).won * 100 / runs;
                    var row = new StringBuilder($"| {b} | {side} | {style} | {classic}{(Bad(def, side, style, classic) ? "*" : "")} |");
                    foreach (var gn in columns)
                    {
                        int pct = RunProxy(def, side, style, runs, false, baseGen.With(gn)).won * 100 / runs;
                        int d = pct - classic;
                        string flag = "";
                        // The 2.4 gate. A cell already outside its target may not get more than 3 points worse.
                        bool inTarget = !Bad(def, side, style, pct);
                        if (style == "turtle" || style == "counter") { if (!inTarget && (!Bad(def, side, style, classic) || d > 3)) flag = "!"; }
                        else if (d > 12 || d < -5) flag = "!";
                        if (flag != "") bad++;
                        row.Append($" {pct} ({(d >= 0 ? "+" : "")}{d}){flag} |");
                    }
                    Console.WriteLine(row);
                }
        }
        Console.WriteLine();
        Console.WriteLine("`*` Classic cell outside its target. `!` gate failure. Failures: " + bad);
        return 0;
    }

    static void ShowProxy(BattleDefinition def, string style, int side, ulong seed)
    {
        if (def.TurnMode == TurnModes.UnitTurn) { Console.WriteLine("--show does not support unit-turn battles"); return; }
        var s = BattleSession.Start(def, side, Difficulty.Normal, seed);
        s.BeginBattle();
        Console.WriteLine(def.Name + ": '" + style + "' as " + def.Sides[side].Name + ", seed " + seed);
        Draw(s.State);
        while (s.Phase == BattlePhase.Command)
        {
            int turn = s.State.Turn;
            foreach (var o in PlayerOrders(s, style)) s.TryIssueOrder(o, out _);
            var report = s.EndTurn();
            Console.WriteLine();
            Console.WriteLine("=== Turn " + turn + " ===");
            foreach (var e in report.Events.Where(e => e.Kind != BattleEventKind.Moved)) Console.WriteLine("  " + e);
            Draw(s.State);
        }
        var r = s.GetResult();
        Console.WriteLine("Winner: " + def.Sides[r.Winner].Name + " after " + r.TurnsPlayed + " turns");
    }

    static System.Collections.Generic.IEnumerable<BattleGame.Core.Rules.Order> PlayerOrders(BattleSession s, string style)
    {
        switch (style)
        {
            case "turtle": return new BattleGame.Core.Rules.Order[0];
            case "scripted": return BattleGame.Core.AI.EnemyAI.Decide(s.State, s.PlayerSide);
            case "counter":
                return BattleGame.Core.AI.EnemyAI.Decide(s.State, s.PlayerSide, false)
                    .Where(o => o.Type != BattleGame.Core.Rules.OrderType.Move);
            default: return BattleGame.Core.AI.EnemyAI.Decide(s.State, s.PlayerSide, false);
        }
    }

    static BattleSession Play(BattleDefinition def, ulong seed)
    {
        var s = BattleSession.Start(def, 0, Difficulty.Normal, seed);
        s.BeginBattle();
        while (s.Phase == BattlePhase.Command) { if (s.State.UnitTurn) s.AutoPlayRound(); else { s.AutoOrderPlayer(); s.EndTurn(); } }
        return s;
    }

    static void Watch(BattleDefinition def, ulong seed)
    {
        var s = BattleSession.Start(def, 0, Difficulty.Normal, seed);
        s.BeginBattle();
        Console.WriteLine(def.Name + ", seed " + seed);
        foreach (var e in s.TurnStartEvents) Console.WriteLine("  " + e);
        Draw(s.State);
        while (s.Phase == BattlePhase.Command)
        {
            int turn = s.State.Turn;
            TurnReport report;
            if (s.State.UnitTurn) { report = s.AutoPlayRound(); report.Events.InsertRange(0, s.RoundReports.SelectMany(a => a.Events)); }
            else { s.AutoOrderPlayer(); report = s.EndTurn(); }
            Console.WriteLine();
            Console.WriteLine("=== Turn " + turn + " ===");
            foreach (var e in report.Events.Where(e => e.Kind != BattleEventKind.Moved)) Console.WriteLine("  " + e);
            Draw(s.State);
        }
        var r = s.GetResult();
        Console.WriteLine();
        Console.WriteLine("Winner: " + def.Sides[r.Winner].Name + " after " + r.TurnsPlayed + " turns");
        for (int side = 0; side < 2; side++)
        {
            var o = side == r.PlayerSide ? r.PlayerOutcome : r.EnemyOutcome;
            var b = Scorer.Score(def.Sides[side], o, def.MaxTurns);
            int bench = Scorer.Benchmark(def, side);
            Console.WriteLine($"{def.Sides[side].Name}: {b.Total}/100 vs {def.Sides[side].Commander}'s {bench} -> {Scorer.VerdictText(Scorer.Judge(def.Sides[side], o.Won, b.Total, bench))}");
            foreach (var c in b.Categories) Console.WriteLine($"    {c.Category,-15} {c.Tenths / 10.0,5:0.0} / {c.Weight}");
        }
    }

    // Text map: one character per hex (W water). Side 0 uppercase, side 1 lowercase: see ProfileLetter.
    // Routing formations show as '!' (side 0) or '?' (side 1).
    static void Draw(BattleState s)
    {
        var sb = new StringBuilder();
        for (int row = 0; row < s.Map.Height; row++)
        {
            sb.Append(row.ToString().PadLeft(3)).Append(' ');
            for (int col = 0; col < s.Map.Width; col++)
            {
                var h = BattleGame.Core.Hexes.Hex.FromOffset(col, row);
                var u = s.UnitAt(h);
                char c = BattleGame.Core.Rules.TerrainRules.ToChar(s.Map.TerrainAt(h));
                if (u != null)
                {
                    if (u.State == FormationState.Routing) c = u.Side == 0 ? '!' : '?';
                    else
                    {
                        c = ProfileLetter(u.Profile);
                        if (u.Side == 1) c = char.ToLowerInvariant(c);
                    }
                }
                sb.Append(c).Append(' ');
            }
            sb.AppendLine();
        }
        sb.Append("    ").Append(s.Def.Sides[0].Name).Append(" broken ").Append(s.BrokenPermille(0) / 10).Append("%, ")
          .Append(s.Def.Sides[1].Name).Append(" broken ").Append(s.BrokenPermille(1) / 10).Append('%');
        Console.WriteLine(sb.ToString());
    }

    // I infantry, H heavy, C cavalry, R ranged; M musketeers, P pike and shot, A artillery, K horse archers, L line.
    static char ProfileLetter(BattleGame.Core.Rules.UnitProfile p)
    {
        switch (p.Id)
        {
            case "musketeers": return 'M';
            case "pike_shot": return 'P';
            case "artillery": return 'A';
            case "horse_archers": return 'K';
            case "line": return 'L';
            default: return "IHCR"[(int)p.Class];
        }
    }

    static string Arg(string[] args, string name)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    static string FindFile(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var p = Path.Combine(dir.FullName, relative);
            if (File.Exists(p)) return p;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Could not find " + relative);
    }

    static string FindBattle(string id)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var p = Path.Combine(dir.FullName, "Assets", "Game", "Resources", "Battles", id + ".json");
            if (File.Exists(p)) return p;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Could not find " + id + ".json; pass --battle <path>");
    }
}
