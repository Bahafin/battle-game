using System.Collections.Generic;
using System.Linq;
using BattleGame.Core.AI;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Online;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>Engine Phase B (era-engine-extensions.md): the line profile, square, town/works/slope, reserves and locked units.</summary>
    public class PhaseBTests
    {
        static List<Order> Orders(params Order[] o) => new List<Order>(o);

        // ---------- line profile ----------

        [Test]
        public void LineIsFirearmInfantryThatFormsSquare()
        {
            var p = UnitRules.Line;
            Assert.AreSame(p, UnitRules.ParseProfile("line"));
            Assert.AreEqual(UnitType.Infantry, p.Class);
            Assert.IsTrue(p.Firearm && p.Square);
            Assert.IsFalse(p.Guns || p.Mounted || p.Spear);
            Assert.IsFalse(p.IsAncient);
            Assert.AreEqual(new[] { 4, 10, 10, 1, 20, 2 }, new[] { p.Stats.MovePoints, p.Stats.Attack, p.Stats.Defense, p.Stats.Range, p.Stats.ChargeBonus, p.Stats.Initiative });
            foreach (var other in UnitRules.AllProfiles.Where(x => x != p)) Assert.IsFalse(other.Square, other.Id);
        }

        // ---------- square ----------

        /// <summary>A line (side 1, facing south) at (4,2) and enemy horse at the given row of column 4.</summary>
        static BattleState LineAndHorse(int cavRow, UnitProfile target = null)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "line", 1, target ?? UnitRules.Line, 4, 2, HexDir.S);
            TestBattles.Unit(def, "cav", 0, UnitType.Cavalry, 4, cavRow, HexDir.N);
            return TestBattles.State(def);
        }

        [Test]
        public void SquareRadiusIsThreeHexesOfActiveHorse()
        {
            Assert.IsTrue(Combat.WouldSquare(LineAndHorse(5), LineAndHorse(5).Find("line")), "distance 3");
            var far = LineAndHorse(6);
            Assert.IsFalse(Combat.WouldSquare(far, far.Find("line")), "distance 4");
            var s = LineAndHorse(5);
            s.Find("cav").State = FormationState.Routing;
            Assert.IsFalse(Combat.WouldSquare(s, s.Find("line")), "routing horse does not threaten");
            var musk = LineAndHorse(5, UnitRules.Musketeers);
            Assert.IsFalse(Combat.WouldSquare(musk, musk.Find("line")), "no Square trait");
            var inf = LineAndHorse(5);
            inf.Find("cav").Type = UnitType.Infantry; inf.Find("cav").Profile = UnitRules.InfantryProfile;
            Assert.IsFalse(Combat.WouldSquare(inf, inf.Find("line")), "foot is no threat");
        }

        [Test]
        public void SquareHasNoFlankOrRearAgainstHorseButAgainstFootYes()
        {
            var s = LineAndHorse(5);
            var line = s.Find("line"); var cav = s.Find("cav");
            var rearHex = Hex.FromOffset(4, 1); // behind a unit facing south
            Assert.AreEqual(AttackPosition.Rear, Combat.PositionVs(line, cav, rearHex));
            line.InSquare = true;
            Assert.AreEqual(AttackPosition.Front, Combat.PositionVs(line, cav, rearHex));
            var foot = new Formation { Type = UnitType.Infantry };
            Assert.AreEqual(AttackPosition.Rear, Combat.PositionVs(line, foot, rearHex), "square only protects against horse");
        }

        [Test]
        public void SquareHalvesDamageFromHorseAndKillsTheChargeBonus()
        {
            var s = LineAndHorse(5);
            var line = s.Find("line"); var cav = s.Find("cav");
            int Hit(bool charge, AttackPosition pos) => Combat.ComputeLosses(s, cav, Hex.FromOffset(4, 3), line, pos, false, charge, 100, 100);
            int openCharge = Hit(true, AttackPosition.Front), openFoot = Hit(false, AttackPosition.Front);
            Assert.Greater(openCharge, openFoot * 15 / 10, "an unsquared charge is much stronger");
            line.InSquare = true;
            int squaredCharge = Hit(true, AttackPosition.Front), squaredPlain = Hit(false, AttackPosition.Front);
            Assert.AreEqual(squaredPlain, squaredCharge, "no charge bonus against a square");
            Assert.That(squaredPlain, Is.EqualTo(openFoot / 2).Within(openFoot / 50 + 2), "x50 against horse");
        }

        [Test]
        public void SquareTakesMoreFromGunsAndStrikesAtHalf()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "line", 1, UnitRules.Line, 4, 2, HexDir.S);
            TestBattles.Unit(def, "guns", 0, UnitRules.Artillery, 4, 4, HexDir.N, 1500);
            TestBattles.Unit(def, "inf", 0, UnitType.Infantry, 4, 3, HexDir.N);
            var s = TestBattles.State(def);
            var line = s.Find("line"); var guns = s.Find("guns");
            int Shot() => Combat.ComputeLosses(s, guns, guns.Position, line, AttackPosition.Front, true, false, 100, 100);
            int open = Shot();
            line.InSquare = true;
            Assert.That(Shot(), Is.EqualTo(open * 130 / 100).Within(open / 50 + 2), "x130 from guns");

            var inf = s.Find("inf");
            int Volley(Formation f) => Combat.ComputeLosses(s, f, f.Position, inf, AttackPosition.Front, true, false, 100, 100);
            line.InSquare = false;
            int line1 = Volley(line);
            line.InSquare = true;
            Assert.That(Volley(line), Is.EqualTo(line1 / 2).Within(line1 / 50 + 2), "its own strikes x50");
        }

        [Test]
        public void GunsTakeLessFromArrowsButNotFromFirearms()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "archers", 1, UnitType.Ranged, 4, 2, HexDir.S, 6000);
            TestBattles.Unit(def, "guns", 0, UnitRules.Artillery, 4, 4, HexDir.N, 1500);
            var s = TestBattles.State(def);
            var archers = s.Find("archers"); var guns = s.Find("guns");
            int Arrows() => Combat.ComputeLosses(s, archers, archers.Position, guns, AttackPosition.Front, true, false, 100, 100);
            long full = (long)Combat.FightingStrength(archers.Strength) * Combat.RangedBase * archers.Stats.Attack / guns.Stats.Defense;
            long expected = full * UnitRules.CounterPercent(UnitType.Ranged, UnitType.Ranged) / 100 * Combat.GunsVsArrowsPercent / 100 / 1000;
            Assert.AreEqual((int)System.Math.Min(expected, guns.Strength), Arrows(), "arrows at guns are cut by GunsVsArrowsPercent");
            Assert.Less(Combat.GunsVsArrowsPercent, 100);
        }

        [Test]
        public void HoldingLineFormsSquareOnlyWithHorseCloseAtTheStartOfTheTurn()
        {
            int Loss(int cavRow, UnitProfile target)
            {
                var s = LineAndHorse(cavRow, target);
                var report = TurnResolver.Resolve(s, Orders(Order.Charge("cav", "line")));
                var hit = report.Events.First(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "cav" && e.Charge);
                Assert.IsFalse(s.Find("line").InSquare, "square is per-turn state, cleared at the end of the turn");
                return hit.DefenderLosses;
            }
            int near = Loss(5, UnitRules.Line), far = Loss(6, UnitRules.Line), musk = Loss(5, UnitRules.Musketeers);
            Assert.Less(near * 3, far, "horse within 3 meets a square, horse at 4 does not");
            Assert.Less(near * 3, musk, "a unit without the Square trait does not form one");
        }

        [Test]
        public void ALineThatMovesDoesNotFormSquare()
        {
            var s = LineAndHorse(5);
            var report = TurnResolver.Resolve(s, Orders(Order.Charge("cav", "line"), Order.Move("line", Hex.FromOffset(4, 2))));
            var s2 = LineAndHorse(6);
            var report2 = TurnResolver.Resolve(s2, Orders(Order.Charge("cav", "line"), Order.Move("line", Hex.FromOffset(4, 2))));
            // Not holding either way: the near case equals the far case apart from the charge approach, i.e. no x50.
            int a = report.Events.First(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "cav").DefenderLosses;
            int b = report2.Events.First(e => e.Kind == BattleEventKind.Attacked && e.UnitId == "cav").DefenderLosses;
            Assert.That(a, Is.EqualTo(b).Within(b / 3), "a moving line gets no square");
        }

        [Test]
        public void ChargingASquareStillMeetsTheClosingVolley()
        {
            var s = LineAndHorse(5);
            var report = TurnResolver.Resolve(s, Orders(Order.Charge("cav", "line")));
            Assert.IsTrue(report.Events.Any(e => e.UnitId == "line" && e.Kind == BattleEventKind.Attacked && e.Text.Contains("volley")));
        }

        [Test]
        public void AiLineWithHorseNearHoldsInsteadOfAdvancing()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "line", 1, UnitRules.Line, 4, 2, HexDir.S);
            TestBattles.Unit(def, "cav", 0, UnitType.Cavalry, 4, 5, HexDir.N);
            TestBattles.Unit(def, "foot", 0, UnitType.Infantry, 3, 4, HexDir.N);
            var s = TestBattles.State(def);
            Assert.AreEqual(OrderType.Hold, EnemyAI.DecideOne(s, s.Find("line"), false).Type);
        }

        [Test]
        public void AiPlansForSquareAndRestoresTheFlag()
        {
            var s = LineAndHorse(5);
            var line = s.Find("line"); var cav = s.Find("cav");
            int vsLine = Combat.EstimateExchange(s, cav, Hex.FromOffset(4, 3), line, true, out _);
            Assert.IsFalse(line.InSquare, "estimates leave no trace");
            var musk = LineAndHorse(5, UnitRules.Musketeers);
            int vsMusk = Combat.EstimateExchange(musk, musk.Find("cav"), Hex.FromOffset(4, 3), musk.Find("line"), true, out _);
            Assert.Less(vsLine * 3, vsMusk, "the AI expects a square to blunt the charge");
        }

        [Test]
        public void AiCavalryDoesNotCountOnFlankingASquare()
        {
            // Plenty of room to the rear, but the target would square: the flank bonus must not lure the AI in.
            var s = LineAndHorse(5);
            var o = EnemyAI.DecideOne(s, s.Find("cav"), false);
            // Whatever it picks, it must not be valued as a flank: the estimate for a rear hex equals the front one.
            var line = s.Find("line"); var cav = s.Find("cav");
            int rear = Combat.EstimateExchange(s, cav, Hex.FromOffset(4, 1), line, true, out _);
            int front = Combat.EstimateExchange(s, cav, Hex.FromOffset(4, 3), line, true, out _);
            Assert.AreEqual(front, rear);
            Assert.IsNotNull(o);
        }

        // ---------- terrain ----------

        [Test]
        public void TownWorksAndSlopeTables()
        {
            Assert.AreEqual(new[] { 3, 6, 3 }, new[] { TerrainRules.MoveCost(Terrain.Town, UnitRules.InfantryProfile), TerrainRules.MoveCost(Terrain.Town, UnitRules.CavalryProfile), TerrainRules.MoveCost(Terrain.Town, UnitRules.Artillery) });
            Assert.AreEqual(new[] { 4, 8, 6 }, new[] { TerrainRules.MoveCost(Terrain.Works, UnitRules.Line), TerrainRules.MoveCost(Terrain.Works, UnitRules.CavalryProfile), TerrainRules.MoveCost(Terrain.Works, UnitRules.Artillery) });
            Assert.AreEqual(new[] { 3, 3, 4 }, new[] { TerrainRules.MoveCost(Terrain.Slope, UnitRules.Line), TerrainRules.MoveCost(Terrain.Slope, UnitRules.CavalryProfile), TerrainRules.MoveCost(Terrain.Slope, UnitRules.Artillery) });
            Assert.AreEqual(new[] { 140, 135, 110 }, new[] { TerrainRules.DefensePercent(Terrain.Town), TerrainRules.DefensePercent(Terrain.Works), TerrainRules.DefensePercent(Terrain.Slope) });
            Assert.AreEqual(new[] { 160, 140, 150 }, new[] { TerrainRules.FireDefensePercent(Terrain.Town), TerrainRules.FireDefensePercent(Terrain.Works), TerrainRules.FireDefensePercent(Terrain.Slope) });
            foreach (var (c, t) in new[] { ('T', Terrain.Town), ('E', Terrain.Works), ('S', Terrain.Slope) })
            {
                Assert.IsTrue(TerrainRules.TryFromChar(c, out var got)); Assert.AreEqual(t, got);
                Assert.AreEqual(c, TerrainRules.ToChar(t));
                foreach (var p in UnitRules.AllProfiles) Assert.IsTrue(TerrainRules.IsPassable(t, p));
            }
        }

        [Test]
        public void SlopeProtectsFromFireMoreThanFromSteel()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "guns", 0, UnitRules.Artillery, 4, 6, HexDir.N, 1500);
            TestBattles.Unit(def, "foe", 1, UnitRules.InfantryProfile, 4, 4, HexDir.S);
            var s = TestBattles.State(def);
            var guns = s.Find("guns"); var foe = s.Find("foe");
            int open = Combat.ComputeLosses(s, guns, guns.Position, foe, AttackPosition.Front, true, false, 100, 100);
            TestBattles.SetTerrain(def, 4, 4, Terrain.Slope);
            int behind = Combat.ComputeLosses(TestBattles.State(def), guns, guns.Position, foe, AttackPosition.Front, true, false, 100, 100);
            Assert.That(behind, Is.EqualTo(open * 100 / 150).Within(2), "guns do little to troops behind the crest");
        }

        [Test]
        public void AiHoldsATownInsteadOfWalkingOff()
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "garrison", 1, UnitRules.InfantryProfile, 4, 2, HexDir.S);
            TestBattles.Unit(def, "foe", 0, UnitType.HeavyInfantry, 4, 5, HexDir.N);
            TestBattles.SetTerrain(def, 4, 2, Terrain.Town);
            var s = TestBattles.State(def);
            Assert.AreEqual(OrderType.Hold, EnemyAI.DecideOne(s, s.Find("garrison"), false).Type);
            var open = TestBattles.Field();
            TestBattles.Unit(open, "garrison", 1, UnitRules.InfantryProfile, 4, 2, HexDir.S);
            TestBattles.Unit(open, "foe", 0, UnitType.HeavyInfantry, 4, 5, HexDir.N);
            var s2 = TestBattles.State(open);
            Assert.AreNotEqual(OrderType.Hold, EnemyAI.DecideOne(s2, s2.Find("garrison"), false).Type, "the same unit in the open goes forward");
        }

        // ---------- reserves ----------

        static BattleDefinition Reinforced(int arrives = 3, int col = 4, int row = 8)
        {
            var def = TestBattles.Field();
            TestBattles.Unit(def, "a", 0, UnitType.Infantry, 2, 8, HexDir.N);
            TestBattles.Unit(def, "late", 0, UnitRules.Line, col, row, HexDir.N, 4000).Arrives = arrives;
            TestBattles.Unit(def, "x", 1, UnitType.Infantry, 2, 0, HexDir.S);
            TestBattles.Unit(def, "y", 1, UnitType.Infantry, 6, 0, HexDir.S);
            return def;
        }

        [Test]
        public void ReserveIsOffTheMapUntilItsTurn()
        {
            var s = TestBattles.State(Reinforced(3));
            var late = s.Find("late");
            Assert.AreEqual(FormationState.Reserve, late.State);
            Assert.IsFalse(late.OnField || late.IsActive);
            TurnResolver.BeginTurn(s, TestBattles.Log());
            s.Turn = 2;
            TurnResolver.BeginTurn(s, TestBattles.Log());
            Assert.AreEqual(FormationState.Reserve, late.State);
            Assert.IsNull(s.UnitAt(Hex.FromOffset(4, 8)));
            ulong rng = s.Rng.State;
            s.Turn = 3;
            var log = TestBattles.Log();
            TurnResolver.BeginTurn(s, log);
            Assert.AreEqual(FormationState.Ready, late.State);
            Assert.AreEqual(Hex.FromOffset(4, 8), late.Position);
            Assert.AreSame(late, s.UnitAt(Hex.FromOffset(4, 8)));
            Assert.IsTrue(log.Any(e => e.UnitId == "late" && e.Text.Contains("arrives")));
            Assert.AreEqual(rng, s.Rng.State, "arrival draws no random numbers");
        }

        [Test]
        public void ReserveStrengthCountsAsActive()
        {
            var s = TestBattles.State(Reinforced(3));
            Assert.AreEqual(s.StartStrength(0), s.ActiveStrength(0));
            Assert.AreEqual(0, s.BrokenPermille(0));
            Assert.AreEqual(0, s.LossPermille(0));
        }

        [Test]
        public void ArrivalFallsBackToTheNearestFreeHexInFixedOrder()
        {
            var def = Reinforced(2);
            TestBattles.Unit(def, "blocker", 0, UnitType.Infantry, 4, 8, HexDir.N);
            var s = TestBattles.State(def);
            s.Turn = 2;
            TurnResolver.BeginTurn(s, TestBattles.Log());
            var late = s.Find("late");
            Assert.AreEqual(FormationState.Ready, late.State);
            var entry = Hex.FromOffset(4, 8);
            Assert.AreEqual(1, late.Position.DistanceTo(entry));
            var expected = s.Map.AllHexes().Where(h => h.DistanceTo(entry) == 1 && h != late.Position && s.UnitAt(h) == null).Concat(new[] { late.Position })
                .OrderBy(h => h.Row).ThenBy(h => h.Col).First();
            Assert.AreEqual(expected, late.Position, "first free neighbour, row by row");
        }

        [Test]
        public void ArrivalWaitsWhenNoHexIsFree()
        {
            var def = TestBattles.Field(5, 5);
            for (int i = 0; i < def.Terrain.Length; i++) def.Terrain[i] = Terrain.Water;
            TestBattles.SetTerrain(def, 2, 2, Terrain.Open);
            TestBattles.Unit(def, "blocker", 0, UnitType.Infantry, 2, 2, HexDir.N);
            TestBattles.Unit(def, "late", 0, UnitRules.Line, 2, 2, HexDir.N).Arrives = 2;
            var s = TestBattles.State(def);
            s.Turn = 2;
            TurnResolver.BeginTurn(s, TestBattles.Log());
            Assert.AreEqual(FormationState.Reserve, s.Find("late").State, "waits");
            s.Find("blocker").State = FormationState.Destroyed;
            s.Turn = 3;
            TurnResolver.BeginTurn(s, TestBattles.Log());
            Assert.AreEqual(FormationState.Ready, s.Find("late").State);
            Assert.AreEqual(Hex.FromOffset(2, 2), s.Find("late").Position);
        }

        static BattleSession Started(BattleDefinition def)
        {
            var s = BattleSession.Start(def, 0, Difficulty.Normal, 1);
            s.BeginBattle();
            return s;
        }

        [Test]
        public void SessionRefusesOrdersAndDeploymentForReservesAndLockedUnits()
        {
            var def = Reinforced(3);
            def.Units.First(u => u.Id == "a").LockedUntil = 3;
            var s = BattleSession.Start(def, 0, Difficulty.Normal, 1);
            Assert.IsFalse(s.TryDeploy("late", Hex.FromOffset(3, 8), out var deployErr));
            StringAssert.Contains("arrives on turn 3", deployErr);
            s.BeginBattle();
            Assert.IsFalse(s.TryIssueOrder(Order.Move("late", Hex.FromOffset(4, 6)), out var err));
            StringAssert.Contains("arrives on turn 3", err);
            Assert.IsFalse(s.TryIssueOrder(Order.Move("a", Hex.FromOffset(2, 6)), out err));
            StringAssert.Contains("until turn 3", err);
            Assert.IsTrue(s.TryIssueOrder(Order.Hold("x"), out _) == false, "not your formation");
            s.EndTurn();
            s.EndTurn();
            Assert.AreEqual(3, s.State.Turn);
            Assert.AreEqual(FormationState.Ready, s.State.Find("late").State, "arrived at the start of turn 3");
            Assert.IsTrue(s.TryIssueOrder(Order.Move("a", Hex.FromOffset(2, 6)), out err), err);
            Assert.IsTrue(s.TryIssueOrder(Order.Move("late", Hex.FromOffset(4, 6)), out err), err);
        }

        [Test]
        public void LockedUnitsIgnoreScriptedAndAiOrdersUntilTheirTurn()
        {
            var def = Reinforced(3);
            var locked = TestBattles.Unit(def, "stuck", 1, UnitType.Infantry, 4, 0, HexDir.S);
            locked.LockedUntil = 3;
            var s = TestBattles.State(def);
            var start = s.Find("stuck").Position;
            Assert.AreEqual(OrderType.Hold, EnemyAI.DecideOne(s, s.Find("stuck")).Type);
            var report = TurnResolver.Resolve(s, Orders(Order.Move("stuck", Hex.FromOffset(4, 4))));
            Assert.AreEqual(start, s.Find("stuck").Position, "an order to a locked unit is dropped");
            Assert.IsFalse(report.Orders.Any(o => o.UnitId == "stuck"));
            s.Turn = 3;
            TurnResolver.Resolve(s, Orders(Order.Move("stuck", Hex.FromOffset(4, 4))));
            Assert.AreNotEqual(start, s.Find("stuck").Position, "free from its turn");
        }

        [Test]
        public void ReplayVerifierRejectsAnOrderToALockedUnit()
        {
            var def = Reinforced(3);
            def.Units.First(u => u.Id == "a").LockedUntil = 3;
            var s = Started(def);
            s.EndTurn();
            var save = s.ToSave();
            save.Turns.Clear();
            save.Turns.Add(new List<Order> { Order.Move("a", Hex.FromOffset(2, 6)) });
            var v = ReplayVerifier.Verify(def, save);
            Assert.IsFalse(v.Valid);
            StringAssert.Contains("Illegal order", v.Reason);
        }

        [Test]
        public void ReinforcedBattlePlaysSavesResumesAndVerifies()
        {
            var def = Reinforced(3);
            for (int i = 0; i < 4; i++) { TestBattles.Unit(def, "p" + i, 0, UnitType.Infantry, i, 7, HexDir.N); TestBattles.Unit(def, "q" + i, 1, UnitType.Infantry, i + 1, 1, HexDir.S); }
            def.Units.First(u => u.Id == "x").LockedUntil = 4;
            var s = Started(def);
            for (int i = 0; i < 40 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
            Assert.AreEqual(BattlePhase.Ended, s.Phase);
            Assert.AreEqual(FormationState.Reserve == s.State.Find("late").State, false, "it arrived");
            var save = SaveData.FromJson(s.ToSave().ToJson());
            Assert.AreEqual(s.State.Fingerprint(), BattleSession.FromSave(def, save).State.Fingerprint());
            var r = s.GetResult();
            var claim = new ScoreSubmission { Board = new BoardKey("test", r.PlayerSide), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed };
            Assert.IsTrue(ReplayVerifier.Matches(def, save, claim, out var why), why);
        }

        // ---------- loader and validator ----------

        static BattleDefinition Valid()
        {
            var def = TestBattles.Field();
            def.MaxTurns = 10;
            for (int i = 0; i < 6; i++) { TestBattles.Unit(def, "s" + i, 0, UnitType.Infantry, i, 8, HexDir.N); TestBattles.Unit(def, "n" + i, 1, UnitType.Infantry, i, 0, HexDir.S); }
            return def;
        }

        [Test]
        public void ValidatorChecksArrivalsAndLocks()
        {
            var def = Valid();
            var late = TestBattles.Unit(def, "late", 0, UnitRules.Line, 8, 4, HexDir.N); // outside nothing: reserves skip the zone check
            late.Arrives = 4;
            Assert.IsEmpty(BattleValidator.Validate(def));
            late.Arrives = 1;
            Assert.IsTrue(BattleValidator.Validate(def).Any(e => e.Contains("Unit late") && e.Contains("arrives")));
            late.Arrives = def.MaxTurns;
            Assert.IsTrue(BattleValidator.Validate(def).Any(e => e.Contains("arrives")));
            late.Arrives = 4; late.LockedUntil = 4;
            Assert.IsTrue(BattleValidator.Validate(def).Any(e => e.Contains("lockedUntil")), "locked until before it arrives");
            late.LockedUntil = 0;
            def.Units.First(u => u.Id == "s0").LockedUntil = 99;
            Assert.IsTrue(BattleValidator.Validate(def).Any(e => e.Contains("Unit s0") && e.Contains("lockedUntil")));
            def.Units.First(u => u.Id == "s0").LockedUntil = 5;
            Assert.IsEmpty(BattleValidator.Validate(def));
            late.Position = Hex.FromOffset(3, 3);
            TestBattles.SetTerrain(def, 3, 3, Terrain.Water);
            Assert.IsTrue(BattleValidator.Validate(def).Any(e => e.Contains("Unit late") && e.Contains("cannot enter")), "entry hex must be passable");
        }

        [Test]
        public void LoaderReadsLineArrivalsLocksAndNewTerrain()
        {
            string json = TestBattles.ReadBattleJson("cannae")
                .Replace("\"type\": \"cavalry\",  \"at\": [10, 7]", "\"type\": \"line\", \"arrives\": 4, \"lockedUntil\": 6, \"at\": [10, 7]")
                .Replace("\"~............\",", "\"TES..........\",");
            var def = BattleLoader.FromJson(json);
            var u = def.Units.First(x => x.Id == "c_numid");
            Assert.AreSame(UnitRules.Line, u.Profile);
            Assert.AreEqual(4, u.Arrives);
            Assert.AreEqual(6, u.LockedUntil);
            Assert.AreEqual(0, def.Units.First(x => x.Id == "c_hcav").Arrives);
            Assert.AreEqual(Terrain.Town, def.Terrain[0]);
            Assert.AreEqual(Terrain.Works, def.Terrain[1]);
            Assert.AreEqual(Terrain.Slope, def.Terrain[2]);
        }

        [Test]
        public void ManualListsLineWithItsSquareTrait()
        {
            var line = RulesReference.UnitOf(UnitRules.Line);
            Assert.IsNotNull(line);
            Assert.IsTrue(line.Square);
            Assert.IsTrue(line.Traits.Any(t => t.StartsWith("Forms square")));
            foreach (var t in new[] { Terrain.Town, Terrain.Works, Terrain.Slope })
                Assert.IsTrue(RulesReference.Terrains().Any(x => x.Terrain == t), t.ToString());
        }

        // ---------- Austerlitz (first Phase B battle) ----------

        static BattleDefinition Austerlitz() => BattleLoader.FromJson(TestBattles.ReadBattleJson("austerlitz"));

        [Test]
        public void AusterlitzIsValidAndUsesPhaseBFeatures()
        {
            var def = Austerlitz();
            Assert.IsEmpty(BattleValidator.Validate(def));
            Assert.AreEqual("napoleonic", def.Era);
            Assert.AreEqual("napoleonic", BattleCatalog.FromJson(TestBattles.ReadBattleJson("index")).Single(e => e.Id == "austerlitz").Pack);
            Assert.IsTrue(def.Units.Any(u => u.ProfileOrClass.Id == "line"));
            Assert.IsTrue(def.Units.Any(u => u.Arrives != 0), "Davout's detachment arrives");
            Assert.IsTrue(def.Units.Any(u => u.LockedUntil != 0), "the Guards are held back");
            foreach (var t in new[] { Terrain.Town, Terrain.Slope, Terrain.Hill, Terrain.Marsh }) Assert.IsTrue(def.Terrain.Contains(t), t.ToString());
        }

        [TestCase(0, 21UL)]
        [TestCase(1, 22UL)]
        public void AusterlitzPlaysToAnEndAndReplaysExactly(int side, ulong seed)
        {
            var s = BattleSession.Start(Austerlitz(), side, Difficulty.Normal, seed);
            s.BeginBattle();
            for (int i = 0; i < 40 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
            Assert.AreEqual(BattlePhase.Ended, s.Phase);
            var save = SaveData.FromJson(s.ToSave().ToJson());
            var resumed = BattleSession.FromSave(Austerlitz(), save);
            Assert.AreEqual(s.State.Fingerprint(), resumed.State.Fingerprint());
            var r = s.GetResult();
            var claim = new ScoreSubmission { Board = new BoardKey("austerlitz", r.PlayerSide), Score = r.Score.Total, Turns = r.TurnsPlayed, Seed = s.Seed };
            Assert.IsTrue(ReplayVerifier.Matches(Austerlitz(), save, claim, out var why), why);
        }
    }
}
