using System.Collections.Generic;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;

namespace BattleGame.Core.Data
{
    /// <summary>Everything about one battle. Loaded from a JSON file; adding a battle needs no code.</summary>
    public sealed class BattleDefinition
    {
        public string Id;
        public string Name;
        public string Year;
        /// <summary>"ancient", "medieval", "earlymodern", "napoleonic" or "modern" (generals.md 2.3); null when a file does not say. Separate from the sold pack.</summary>
        public string Era;
        public string Briefing;
        public string HistorySummary;
        public List<string> Sources = new List<string>();

        /// <summary>"simultaneous" (default, absent in JSON: plan every formation, then resolve) or "unit-turn" (one formation acts at a time). See <see cref="TurnModes"/>.</summary>
        public string TurnMode = TurnModes.Simultaneous;

        public int MaxTurns;
        /// <summary>A side is broken once this share (per mille) of its starting strength is routed, fled or lost.</summary>
        public int BreakThreshold = 700;
        /// <summary>Side index that won historically.</summary>
        public int HistoricalWinner;

        public int Width;
        public int Height;
        public Terrain[] Terrain; // row-major, index = row * Width + col

        public SideDefinition[] Sides = new SideDefinition[2];
        public List<UnitDefinition> Units = new List<UnitDefinition>();
        public List<ScriptedOrder> AiScript = new List<ScriptedOrder>();
        public List<ScriptedEvent> Events = new List<ScriptedEvent>();

        public Terrain TerrainAt(int col, int row) => Terrain[row * Width + col];
    }

    public static class TurnModes
    {
        public const string Simultaneous = "simultaneous";
        public const string UnitTurn = "unit-turn";
        public static bool IsKnown(string m) => m == Simultaneous || m == UnitTurn;
    }

    public sealed class SideDefinition
    {
        public int Index;
        public string Name;
        public string Commander;
        public bool HistoricallyWon;
        /// <summary>Shown on side selection, e.g. "Normal" or "Hard".</summary>
        public string DifficultyTag;
        /// <summary>Damage this side deals while the computer commands it (100 = as written). Lets a battle make its AI a tougher opponent than the same army is when a person plays it.</summary>
        public int AiDamagePercent = 100;
        /// <summary>Used instead of AiDamagePercent while this side is AI-controlled and fields a general; -1 = use AiDamagePercent.</summary>
        public int AiDamagePercentWithGeneral = -1;
        /// <summary>The general this side historically had (generals.md 3.3 rule 1); null = none named. Only read when a general is in play.</summary>
        public string General;
        /// <summary>Which map edge the side retreats toward: "north" or "south".</summary>
        public string HomeEdge;
        public ScoreWeights Weights = new ScoreWeights();
        public List<ObjectiveDefinition> Objectives = new List<ObjectiveDefinition>();
        public DeploymentZone Deployment = new DeploymentZone();
        /// <summary>Flair points that earn the full tactical flair score.</summary>
        public int FlairTarget = 30;
        /// <summary>What really happened, run through the same scoring formula to get the benchmark.</summary>
        public HistoricalOutcome Historical = new HistoricalOutcome();
    }

    public sealed class ScoreWeights
    {
        public int Objective, Casualties, Tempo, Survival, Flair;
        public int Sum => Objective + Casualties + Tempo + Survival + Flair;
    }

    public enum ObjectiveType { BreakEnemy, Hold, Capture, Survive }

    public sealed class ObjectiveDefinition
    {
        public ObjectiveType Type;
        public string Description;
        /// <summary>BreakEnemy: share of enemy strength (per mille) that must be broken.</summary>
        public int Target;
        /// <summary>Survive: number of turns the side must stay unbroken.</summary>
        public int Turns;
        /// <summary>Hold / Capture: hexes to control at the end.</summary>
        public List<Hex> Hexes = new List<Hex>();
    }

    public sealed class DeploymentZone
    {
        public int MinCol, MaxCol, MinRow, MaxRow;
        public bool Contains(Hex h) => h.Col >= MinCol && h.Col <= MaxCol && h.Row >= MinRow && h.Row <= MaxRow;
    }

    public sealed class HistoricalOutcome
    {
        public int LossPermille;
        public int ObjectivePermille;
        /// <summary>Turn the objectives were complete, or 0 if never.</summary>
        public int CompletedTurn;
        public int SavedPermille;
        public int TurnsSurvived;
        public int FlairPoints;
        /// <summary>Optional note on how these numbers were derived from the sources.</summary>
        public string Note;
    }

    public sealed class UnitDefinition
    {
        public string Id;
        public string Name;
        public int Side;
        public UnitType Type;
        /// <summary>The unit profile ("musketeers"); null means the ancient profile of Type.</summary>
        public UnitProfile Profile;
        public Hex Position;
        public int Facing;
        public int Strength;
        public int Morale = 80;
        /// <summary>Damage dealt in percent, 80-125 (default 100).</summary>
        public int Quality = 100;
        /// <summary>Turn a reinforcement arrives at Position (0 = on the map from the start).</summary>
        public int Arrives;
        /// <summary>The unit holds and takes no orders before this turn (0 = free).</summary>
        public int LockedUntil;
        /// <summary>The computer never moves this unit (it still fights what is in reach). Computer orders only: a player's own orders can still move it.</summary>
        public bool HoldsPosition;

        public UnitProfile ProfileOrClass => Profile ?? UnitRules.ClassProfile(Type);
    }

    /// <summary>A historical behavior: when a side is AI-controlled, this unit follows this order on this turn.</summary>
    public sealed class ScriptedOrder
    {
        public int Turn;
        public string UnitId;
        public OrderType Order;
        public string TargetId;
        public bool HasDestination;
        public Hex Destination;
    }

    /// <summary>A scripted event (weather, a speech, a panic) applied at the start of a turn.</summary>
    public sealed class ScriptedEvent
    {
        public int Turn;
        public string Text;
        /// <summary>-1 for both sides.</summary>
        public int Side = -1;
        public int MoraleChange;
        /// <summary>When not empty, the morale change applies only to these units (Giustiniani's wound).</summary>
        public List<string> Units = new List<string>();
    }
}
