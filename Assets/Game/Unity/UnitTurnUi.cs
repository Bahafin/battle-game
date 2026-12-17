using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using UnityEngine;
using Terrain = BattleGame.Core.Rules.Terrain;

namespace BattleGame.UnityView
{
    /// <summary>One chip of the live queue strip (unit-turn mode).</summary>
    public sealed class QueueChip
    {
        public string UnitId;
        public int Side;
        public int InitiativeClass;
        /// <summary>Index in State.RoundQueue (a waiter's second slot has a higher index than its first).</summary>
        public int SlotIndex;
        public bool Done;
        public bool Current;
        /// <summary>This is the slot a formation moved to by waiting.</summary>
        public bool Waited;
    }

    /// <summary>
    /// The pure parts of the unit-turn screen (docs/design/ux-revamp.md section 9): the queue view model, which order buttons are on, the merged
    /// round report the turn-summary card reads, the ring pulse, and the demo battle the -shot-mode unit-turn run plays. No scene, no
    /// MonoBehaviour, so the edit-mode tests can call all of it.
    /// </summary>
    public static class UnitTurnUi
    {
        /// <summary>
        /// The queue as the player should see it. Before the round opens it is the nominal order. Once open, a formation that waited shows
        /// once, at its new place with a "waited" mark; slots before <paramref name="viewPos"/> are done; the slot at <paramref name="currentSlot"/> is current.
        /// </summary>
        public static List<QueueChip> BuildQueue(BattleState s, int viewPos, int currentSlot)
        {
            var chips = new List<QueueChip>();
            if (!s.UnitTurn) return chips;
            if (!s.RoundOpen)
            {
                int i = 0;
                foreach (var slot in TurnOrder.Nominal(s))
                    chips.Add(new QueueChip { UnitId = slot.UnitId, Side = slot.Side, InitiativeClass = slot.InitiativeClass, SlotIndex = i++ });
                return chips;
            }
            var lastIndex = new Dictionary<string, int>();
            for (int i = 0; i < s.RoundQueue.Count; i++) lastIndex[s.RoundQueue[i]] = i;
            for (int i = 0; i < s.RoundQueue.Count; i++)
            {
                string id = s.RoundQueue[i];
                var f = s.Find(id);
                if (f == null) continue;
                bool waitedAway = lastIndex[id] != i;         // an earlier slot of a formation that waited: it moved, so it is not shown here
                if (waitedAway) continue;
                bool done = i < viewPos;
                if (!done && !f.OnField) continue;             // gone before its slot came up
                chips.Add(new QueueChip
                {
                    UnitId = id, Side = f.Side, InitiativeClass = f.Stats.Initiative, SlotIndex = i,
                    Done = done, Current = i == currentSlot, Waited = s.Waited.Contains(id),
                });
            }
            return chips;
        }

        /// <summary>A cheap key that changes whenever <see cref="BuildQueue"/> would give another answer.</summary>
        public static int QueueKey(BattleState s, int viewPos, int currentSlot)
        {
            int key = s.Turn * 31 + (s.RoundOpen ? 1 : 0);
            key = key * 31 + viewPos; key = key * 31 + currentSlot;
            key = key * 31 + s.RoundQueue.Count; key = key * 31 + s.Waited.Count;
            foreach (var u in s.Units) if (u.OnField) key = key * 31 + u.Id.GetHashCode();
            return key;
        }

        /// <summary>Which of the actor's order buttons are on, and why a button is off. Wait is once a round; a routing formation can only rally.</summary>
        public struct Buttons
        {
            public bool Skip, Wait, Defend, Charge, Withdraw, Rally;
            public bool HasCharge;
        }

        public static Buttons ButtonsFor(BattleState s, Formation actor)
        {
            var b = new Buttons();
            if (actor == null) return b;
            bool routing = actor.State == FormationState.Routing;
            bool contact = s.AdjacentEnemies(actor).Count > 0;
            b.HasCharge = actor.Type != UnitType.Ranged;
            b.Skip = !routing;
            b.Defend = !routing;
            b.Wait = !routing && !s.Waited.Contains(actor.Id);
            b.Charge = !routing;
            b.Withdraw = !routing;
            b.Rally = OrderAdvice.CanRally(contact);
            return b;
        }

        /// <summary>
        /// All the events of a round, in the order they happened, as one TurnReport the turn-summary card reads: the ability events, every activation's events (the
        /// AI's and the player's), then the end of round (morale, objectives) and the next round's scripted events. Orders are the activations' orders.
        /// </summary>
        public static TurnReport MergeRound(int round, IList<BattleEvent> roundStart, IList<ActivationReport> activations, TurnReport end)
        {
            var report = new TurnReport { Turn = round };
            if (roundStart != null) report.Events.AddRange(roundStart);
            foreach (var a in activations)
            {
                report.Events.AddRange(a.Events);
                if (a.Order != null) report.Orders.Add(a.Order);
            }
            if (end != null) { report.Events.AddRange(end.Events); report.BattleEnded = end.BattleEnded; }
            return report;
        }

        /// <summary>The ring colour of the formation to act. Pulses (about one beat a second) unless Reduce motion is on, when it is steady.</summary>
        public static float RingAlpha(float time, bool reduceMotion)
        {
            if (reduceMotion) return 1f;
            return 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(time * 5f));
        }

        /// <summary>The resume line for a save: the round a unit-turn save is in (rounds ended plus one), capped at the battle's last.</summary>
        public static int ResumeRound(SaveData save, BattleDefinition def) => Mathf.Min(save.RoundsEnded + 1, def.MaxTurns);

        public const string DemoId = "unit-turn-demo";

        /// <summary>
        /// A small unit-turn battle built in code for testing and screenshots (no shipped battle sets the mode yet): nine formations a side on an
        /// 11 by 9 field with a hill and a wood, the two lines three hexes apart. Valid under BattleValidator.
        /// </summary>
        public static BattleDefinition DemoBattle()
        {
            const int w = 11, h = 9;
            var def = new BattleDefinition
            {
                Id = DemoId,
                Name = "Unit-turn demo",
                Year = "Test",
                Era = "napoleonic",
                Briefing = "A test battle for the one-formation command screen.",
                HistorySummary = "Test",
                TurnMode = TurnModes.UnitTurn,
                MaxTurns = 8,
                Width = w,
                Height = h,
                Terrain = new Terrain[w * h],
                HistoricalWinner = 0,
            };
            def.Sources.Add("Test");
            def.Terrain[3 * w + 5] = Terrain.Hill; def.Terrain[3 * w + 6] = Terrain.Hill; def.Terrain[4 * w + 5] = Terrain.Hill;
            def.Terrain[5 * w + 2] = Terrain.Forest; def.Terrain[5 * w + 3] = Terrain.Forest; def.Terrain[4 * w + 2] = Terrain.Forest;
            for (int i = 0; i < 2; i++)
            {
                def.Sides[i] = new SideDefinition
                {
                    Index = i,
                    Name = i == 0 ? "South" : "North",
                    Commander = "Test",
                    HistoricallyWon = i == 0,
                    HomeEdge = i == 0 ? "south" : "north",
                    Weights = new ScoreWeights { Objective = 35, Casualties = 20, Tempo = 15, Survival = 10, Flair = 20 },
                    Deployment = new DeploymentZone { MinCol = 0, MaxCol = w - 1, MinRow = i == 0 ? 5 : 0, MaxRow = i == 0 ? h - 1 : 3 },
                    Historical = new HistoricalOutcome { LossPermille = 300, ObjectivePermille = 1000, SavedPermille = 700, TurnsSurvived = 8 },
                };
                def.Sides[i].Objectives.Add(new ObjectiveDefinition { Type = ObjectiveType.BreakEnemy, Target = 700 });
            }
            var types = new[] { UnitType.Cavalry, UnitType.Infantry, UnitType.Infantry, UnitType.HeavyInfantry, UnitType.Infantry, UnitType.Ranged, UnitType.Infantry, UnitType.Cavalry, UnitType.Ranged };
            string[] names = { "Dragoons", "Line", "Grenadiers", "Guard", "Fusiliers", "Skirmishers", "Rifles", "Hussars", "Battery" };
            for (int i = 0; i < types.Length; i++)
            {
                int col = 1 + i;
                if (col > w - 1) col = w - 1;
                def.Units.Add(new UnitDefinition { Id = "s" + i, Name = "S " + names[i], Side = 0, Type = types[i], Position = Hex.FromOffset(col, i % 2 == 0 ? 6 : 5), Facing = 0, Strength = 4000 + 400 * (i % 3), Morale = 80 });
                def.Units.Add(new UnitDefinition { Id = "n" + i, Name = "N " + names[i], Side = 1, Type = types[i], Position = Hex.FromOffset(col, i % 2 == 0 ? 2 : 3), Facing = 3, Strength = 4000 + 300 * (i % 3), Morale = 80 });
            }
            return def;
        }
    }
}
