using System;
using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Sim;

namespace BattleGame.Core.Scoring
{
    /// <summary>The raw facts of how a battle went for one side. Comes from play, or from history in the battle file.</summary>
    public sealed class OutcomeStats
    {
        public int LossPermille;
        public int ObjectivePermille;
        public int CompletedTurn;
        public int SavedPermille;
        public int TurnsSurvived;
        public int FlairPoints;
        public bool Won;

        public static OutcomeStats FromHistory(SideDefinition side) => new OutcomeStats
        {
            LossPermille = side.Historical.LossPermille,
            ObjectivePermille = side.Historical.ObjectivePermille,
            CompletedTurn = side.Historical.CompletedTurn,
            SavedPermille = side.Historical.SavedPermille,
            TurnsSurvived = side.Historical.TurnsSurvived,
            FlairPoints = side.Historical.FlairPoints,
            Won = side.HistoricallyWon,
        };

        public static OutcomeStats FromState(BattleState s, int side)
        {
            int start = Math.Max(1, s.StartStrength(side));
            int turnsPlayed = Math.Min(s.Turn - 1, s.Def.MaxTurns);
            int broken = s.Stats[side].BrokenOnTurn;
            return new OutcomeStats
            {
                LossPermille = s.LossPermille(side),
                ObjectivePermille = Objectives.Evaluate(s, side, turnsPlayed),
                CompletedTurn = s.Stats[side].CompletedTurn,
                SavedPermille = (int)((long)(s.ActiveStrength(side) + s.Stats[side].FledStrength) * 1000 / start),
                TurnsSurvived = broken > 0 ? broken - 1 : turnsPlayed,
                FlairPoints = s.Stats[side].FlairPoints,
                Won = s.Winner == side,
            };
        }
    }

    public sealed class CategoryScore
    {
        public string Category;
        /// <summary>How well the category went, 0-1000.</summary>
        public int Permille;
        public int Weight;
        /// <summary>Points earned, in tenths (Weight * Permille / 100).</summary>
        public int Tenths;
    }

    public sealed class ScoreBreakdown
    {
        public readonly List<CategoryScore> Categories = new List<CategoryScore>();
        /// <summary>Final score out of 100.</summary>
        public int Total;
    }

    public enum Verdict { WorseThanHistory, MatchedHistory, BeatHistory, RewroteHistory }

    /// <summary>
    /// The score formula. Deterministic and pure: the same stats always give the same score.
    /// Each category is rated 0-1000, multiplied by the side's weight; weights sum to 100.
    /// </summary>
    public static class Scorer
    {
        /// <summary>Scores within this many points of the benchmark count as matching history.</summary>
        public const int MatchBand = 5;

        public static ScoreBreakdown Score(SideDefinition side, OutcomeStats o, int maxTurns)
        {
            var w = side.Weights;
            var b = new ScoreBreakdown();
            Add(b, "Objective", w.Objective, Clamp(o.ObjectivePermille));
            Add(b, "Casualties", w.Casualties, CasualtyRating(o.LossPermille, side.Historical.LossPermille));
            Add(b, "Tempo", w.Tempo, o.CompletedTurn > 0 ? Clamp(1000 - (o.CompletedTurn - 1) * 1000 / maxTurns) : 0);
            Add(b, "Survival", w.Survival, (Clamp(o.SavedPermille) + Clamp(o.TurnsSurvived * 1000 / maxTurns)) / 2);
            Add(b, "Tactical flair", w.Flair, Clamp(o.FlairPoints * 1000 / Math.Max(1, side.FlairTarget)));
            int tenths = 0;
            foreach (var c in b.Categories) tenths += c.Tenths;
            b.Total = (tenths + 5) / 10;
            return b;
        }

        /// <summary>Losing exactly what history lost rates 500; no losses rates 1000; twice history rates 0.</summary>
        public static int CasualtyRating(int lossPermille, int historicalLossPermille)
        {
            int hist = Math.Max(1, historicalLossPermille);
            return Clamp(1000 - lossPermille * 500 / hist);
        }

        /// <summary>The real commander's score: history run through the same formula.</summary>
        public static int Benchmark(BattleDefinition def, int side) =>
            Score(def.Sides[side], OutcomeStats.FromHistory(def.Sides[side]), def.MaxTurns).Total;

        public static Verdict Judge(SideDefinition side, bool won, int score, int benchmark)
        {
            if (won && !side.HistoricallyWon) return Verdict.RewroteHistory;
            if (!won && side.HistoricallyWon) return Verdict.WorseThanHistory;
            if (score > benchmark + MatchBand) return Verdict.BeatHistory;
            if (score < benchmark - MatchBand) return Verdict.WorseThanHistory;
            return Verdict.MatchedHistory;
        }

        public static string VerdictText(Verdict v)
        {
            switch (v)
            {
                case Verdict.WorseThanHistory: return "Worse than history";
                case Verdict.MatchedHistory: return "Matched history";
                case Verdict.BeatHistory: return "Beat history";
                default: return "Rewrote history";
            }
        }

        static void Add(ScoreBreakdown b, string name, int weight, int permille) =>
            b.Categories.Add(new CategoryScore { Category = name, Weight = weight, Permille = permille, Tenths = weight * permille / 100 });

        static int Clamp(int v) => Math.Max(0, Math.Min(1000, v));
    }
}
