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
static class Program
{
    static int Main(string[] args)
    {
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

    // Text map: one character per hex. Side 0 uppercase, side 1 lowercase: I infantry, H heavy, C cavalry, R ranged.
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
                        c = "IHCR"[(int)u.Type];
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
