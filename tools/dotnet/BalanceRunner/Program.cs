using System;
using System.IO;
using System.Linq;
using System.Text;
using BattleGame.Core.Data;
using BattleGame.Core.Scoring;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;

// AI-vs-AI batch runs for side balance (target: each side wins 35-65% of runs), and a text view of one battle.
//   dotnet run --project tools/dotnet/BalanceRunner -- --runs 200
//   dotnet run --project tools/dotnet/BalanceRunner -- --watch 42
//   dotnet run --project tools/dotnet/BalanceRunner -- --battle path/to/battle.json --runs 100
//   dotnet run --project tools/dotnet/BalanceRunner -- --manual   (writes docs/design/manual-tables.json)
static class Program
{
    static int Main(string[] args)
    {
        if (Array.IndexOf(args, "--manual") >= 0) return ManualTables.Write(Arg(args, "--manual"));
        string battlePath = Arg(args, "--battle") ?? FindBattle("cannae");
        int runs = int.Parse(Arg(args, "--runs") ?? "200");
        string watch = Arg(args, "--watch");

        var def = BattleLoader.FromJson(File.ReadAllText(battlePath));
        var errors = BattleValidator.Validate(def);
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
        if (human != null) { HumanProxies(def, human, runs, (Arg(args, "--cadet") ?? "no") == "yes"); return 0; }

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
            string flag = pct < 35 || pct > 65 ? "  <-- outside 35-65% target" : "";
            Console.WriteLine($"  {def.Sides[side].Name,-10} wins {pct,3}%   avg score {score[side] / runs,3}{flag}");
        }
        Console.WriteLine($"  Average length: {(double)turns / runs:0.0} turns of {def.MaxTurns}");
        return 0;
    }

    // A stand-in for a person: plays one side with a simple style against the scripted AI on the other.
    //   turtle: never gives an order (every formation holds)   greedy: the AI's own scoring, minus the historical script
    //   counter: attacks what it can reach, never advances      scripted: the full AI, historical script included
    static void HumanProxies(BattleDefinition def, string style, int runs, bool cadet)
    {
        Console.WriteLine(def.Name + ": a '" + style + "' player against the scripted AI, " + runs + " runs per side" + (cadet ? " (Cadet)" : ""));
        for (int side = 0; side < 2; side++)
        {
            int won = 0;
            long score = 0, turns = 0;
            for (int i = 0; i < runs; i++)
            {
                var s = BattleSession.Start(def, side, cadet ? Difficulty.Cadet : Difficulty.Normal, (ulong)(i + 1));
                s.BeginBattle();
                while (s.Phase == BattlePhase.Command)
                {
                    foreach (var o in PlayerOrders(s, style)) s.TryIssueOrder(o, out _);
                    s.EndTurn();
                }
                var r = s.GetResult();
                if (r.Winner == side) won++;
                score += r.Score.Total;
                turns += r.TurnsPlayed;
            }
            // Targets: doing nothing or only waiting must lose; plain aggression should be a fair fight, not a walkover.
            int pct = won * 100 / runs;
            bool bad = style == "turtle" ? pct > 15 : style == "counter" ? pct > 35 : style == "greedy" && (pct < 35 || pct > 65);
            Console.WriteLine($"  as {def.Sides[side].Name,-10} wins {pct,3}%   avg score {score / runs,3}   avg length {(double)turns / runs:0.0} turns{(bad ? "  <-- outside target" : "")}");
        }
    }

    static void ShowProxy(BattleDefinition def, string style, int side, ulong seed)
    {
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
        while (s.Phase == BattlePhase.Command) { s.AutoOrderPlayer(); s.EndTurn(); }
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
            s.AutoOrderPlayer();
            var report = s.EndTurn();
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

    // I infantry, H heavy, C cavalry, R ranged; M musketeers, P pike and shot, A artillery, K horse archers.
    static char ProfileLetter(BattleGame.Core.Rules.UnitProfile p)
    {
        switch (p.Id)
        {
            case "musketeers": return 'M';
            case "pike_shot": return 'P';
            case "artillery": return 'A';
            case "horse_archers": return 'K';
            default: return "IHCR"[(int)p.Class];
        }
    }

    static string Arg(string[] args, string name)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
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
