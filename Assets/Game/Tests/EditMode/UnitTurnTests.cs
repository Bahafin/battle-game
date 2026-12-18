using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Generals;
using BattleGame.Core.Online;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    /// <summary>Unit-turn mode (docs/design/unit-turn-plan.md, stages 1 and 2). The fixture is built in code; no battle file sets turnMode.</summary>
    public class UnitTurnTests
    {
        /// <summary>Six formations a side (cavalry, ranged, three infantry, heavy) on an open 9x9 field. Valid under BattleValidator.</summary>
        static BattleDefinition Fixture(bool unitTurn = true)
        {
            var def = TestBattles.Field();
            def.Id = "unit_turn_fixture";
            def.MaxTurns = 8;
            if (unitTurn) def.TurnMode = TurnModes.UnitTurn;
            var types = new[] { UnitType.Cavalry, UnitType.Ranged, UnitType.Infantry, UnitType.Infantry, UnitType.HeavyInfantry, UnitType.Infantry };
            for (int i = 0; i < types.Length; i++)
            {
                TestBattles.Unit(def, "s" + i, 0, types[i], 1 + i, 7, 0);
                TestBattles.Unit(def, "n" + i, 1, types[i], 1 + i, 1, 3);
            }
            return def;
        }

        static List<string> Ids(IEnumerable<Formation> fs) { var l = new List<string>(); foreach (var f in fs) l.Add(f.Id); return l; }

        static BattleSession Started(BattleDefinition def, int side = 0, ulong seed = 3)
        {
            var s = BattleSession.Start(def, side, Difficulty.Normal, seed);
            s.BeginBattle();
            return s;
        }

        // ---------------- Stage 1: data and rules ----------------

        [Test]
        public void TurnMode_DefaultsToSimultaneous_AndOnlyTwoValuesValidate()
        {
            Assert.AreEqual(TurnModes.Simultaneous, TestBattles.Cannae().TurnMode);
            Assert.IsEmpty(BattleValidator.Validate(Fixture()));
            Assert.IsEmpty(BattleValidator.Validate(Fixture(false)));
            var bad = Fixture();
            bad.TurnMode = "simultaneus";
            Assert.IsNotEmpty(BattleValidator.Validate(bad));
            string json = TestBattles.ReadBattleJson("cannae").Replace("\"maxTurns\"", "\"turnMode\": \"unit-turn\", \"maxTurns\"");
            Assert.AreEqual(TurnModes.UnitTurn, BattleLoader.FromJson(json).TurnMode);
        }

        [Test]
        public void Fingerprint_AppendsRoundState_OnlyInUnitTurn()
        {
            var classic = new BattleState(Fixture(false), 0, Difficulty.Normal, 1);
            var unit = new BattleState(Fixture(), 0, Difficulty.Normal, 1);
            Assert.IsFalse(classic.Fingerprint().Contains("|R"));
            Assert.IsTrue(unit.Fingerprint().Contains("|R"));
            Assert.IsTrue(unit.Fingerprint().StartsWith(classic.Fingerprint()), "the unit-turn fingerprint only appends");
        }

        [Test]
        public void RoundOne_QueueEqualsInitiativeOrder()
        {
            var s = new BattleState(Fixture(), 0, Difficulty.Normal, 1);
            TurnResolver.BeginRound(s);
            CollectionAssert.AreEqual(Ids(TurnResolver.InitiativeOrder(s)), s.RoundQueue);
            Assert.AreEqual(12, s.RoundQueue.Count);
            Assert.AreEqual("s0", s.RoundQueue[0], "side 0 leads on turn 1, cavalry first");
            Assert.AreEqual("n0", s.RoundQueue[1]);
            Assert.AreEqual("s0", TurnResolver.NextActor(s).Id);
        }

        [Test]
        public void ClassicBattle_RefusesTheUnitTurnEntryPoints()
        {
            var s = new BattleState(Fixture(false), 0, Difficulty.Normal, 1);
            Assert.Throws<System.InvalidOperationException>(() => TurnResolver.BeginRound(s));
            var session = Started(Fixture(false));
            Assert.Throws<System.InvalidOperationException>(() => session.GetActor());
            Assert.IsFalse(session.TryIssueOrder(Order.Defend("s0"), out _), "Defend and Wait are unit-turn only");
            Assert.IsFalse(session.TryIssueOrder(Order.Wait("s0"), out _));
        }

        [Test]
        public void UnitTurnSession_RefusesClassicEntryPoints()
        {
            var session = Started(Fixture());
            Assert.IsFalse(session.TryIssueOrder(Order.Hold("s0"), out _));
            Assert.Throws<System.InvalidOperationException>(() => session.EndTurn());
        }

        [Test]
        public void Wait_PutsAFormationLast_OnlyOncePerRound()
        {
            var s = new BattleState(Fixture(), 0, Difficulty.Normal, 1);
            TurnResolver.BeginRound(s);
            var first = TurnResolver.NextActor(s);
            var r = TurnResolver.ResolveActivation(s, first, Order.Wait(first.Id));
            Assert.AreEqual(first.Id, s.RoundQueue[s.RoundQueue.Count - 1]);
            Assert.AreEqual(13, s.RoundQueue.Count);
            Assert.IsFalse(first.Holding, "waiting is not holding");
            Assert.AreEqual(OrderStance.Wait, r.Order.Stance);

            var acted = new List<string>();
            for (var u = TurnResolver.NextActor(s); u != null; u = TurnResolver.NextActor(s))
            {
                acted.Add(u.Id);
                // A second Wait is a plain Hold: the formation does not wait twice.
                TurnResolver.ResolveActivation(s, u, u == first ? Order.Wait(u.Id) : Order.Hold(u.Id));
                if (u == first) break;
            }
            Assert.AreEqual(first.Id, acted[acted.Count - 1], "the waiter acts last");
            Assert.IsTrue(first.Holding, "its second Wait became a Hold");
            Assert.IsNull(TurnResolver.NextActor(s), "and nothing is queued after it");
        }

        [Test]
        public void Wait_RefusedTwiceBySession()
        {
            var session = Started(Fixture());
            var a = session.GetActor();
            Assert.IsTrue(session.TryIssueActivation(Order.Wait(a.Id), out var e), e);
            // Play on until the waiter's second slot comes up.
            for (int guard = 0; guard < 40; guard++)
            {
                var u = session.GetActor();
                if (u == null) Assert.Fail("round ended before the waiter's second slot");
                if (u == a) break;
                Assert.IsTrue(session.TryIssueActivation(Order.Hold(u.Id), out e), e);
            }
            Assert.IsFalse(session.TryIssueActivation(Order.Wait(a.Id), out e));
            StringAssert.Contains("already waited", e);
        }

        [Test]
        public void RoutingFormation_OnlyRallies()
        {
            var def = Fixture();
            var s = new BattleState(def, 0, Difficulty.Normal, 1);
            var router = s.Find("s2");
            router.State = FormationState.Routing;
            router.Morale = 15;
            TurnResolver.BeginRound(s);
            SkipTo(s, "s2");
            var before = router.Position;
            // An attack order is ignored: no move, no strike.
            var report = TurnResolver.ResolveActivation(s, router, Order.Attack("s2", "n2"));
            Assert.AreEqual(before, router.Position);
            Assert.AreEqual(FormationState.Routing, router.State);
            Assert.IsEmpty(report.Events);
            // A rally out of contact works (next round, same state).
            var s2 = new BattleState(def, 0, Difficulty.Normal, 1);
            var r2 = s2.Find("s2"); r2.State = FormationState.Routing; r2.Morale = 15;
            TurnResolver.BeginRound(s2);
            SkipTo(s2, "s2");
            TurnResolver.ResolveActivation(s2, r2, Order.Rally("s2"));
            Assert.AreEqual(FormationState.Shaken, r2.State);

            var session = Started(def);
            session.State.Find("s2").State = FormationState.Routing;
            for (var u = session.GetActor(); u != null && u.Id != "s2"; u = session.GetActor())
                Assert.IsTrue(session.TryIssueActivation(Order.Hold(u.Id), out _));
            Assert.IsFalse(session.TryIssueActivation(Order.Move("s2", Core.Hexes.Hex.FromOffset(3, 5)), out var err));
            StringAssert.Contains("only rally", err);
            Assert.IsFalse(session.TryIssueActivation(Order.Defend("s2"), out _));
            Assert.IsTrue(session.TryIssueActivation(Order.Rally("s2"), out err), err);
        }

        static void SkipTo(BattleState s, string until)
        {
            while (TurnResolver.NextActor(s).Id != until) TurnResolver.ResolveActivation(s, TurnResolver.NextActor(s), Order.Hold(TurnResolver.NextActor(s).Id));
        }

        [Test]
        public void FullRound_PlusMoralePhase_MatchesTheClassicMoralePhase()
        {
            // No two formations touch, so every Hold is a no-op and the whole difference would be the morale phase.
            BattleState Setup(bool unit)
            {
                var s = new BattleState(Fixture(unit), 0, Difficulty.Normal, 9);
                var router = s.Find("n3");
                router.State = FormationState.Routing; router.Morale = 12;
                s.Find("s1").Morale = 60;   // recovers 5
                s.Find("s4").State = FormationState.Shaken; s.Find("s4").Morale = 44; // recovers above the shaken line
                return s;
            }
            var classic = Setup(false);
            var unit = Setup(true);
            TurnResolver.Resolve(classic, new List<Order>());
            TurnResolver.BeginRound(unit);
            for (var u = TurnResolver.NextActor(unit); u != null; u = TurnResolver.NextActor(unit))
                TurnResolver.ResolveActivation(unit, u, Order.Hold(u.Id));
            TurnResolver.EndRound(unit);

            Assert.AreEqual(classic.Turn, unit.Turn);
            Assert.AreEqual(classic.Rng.State, unit.Rng.State);
            for (int i = 0; i < classic.Units.Count; i++)
            {
                var a = classic.Units[i]; var b = unit.Units[i];
                Assert.AreEqual(a.ToString(), b.ToString(), a.Id);
                Assert.AreEqual(a.State, b.State);
            }
            for (int side = 0; side < 2; side++)
                Assert.AreEqual(classic.Stats[side].FlairPoints, unit.Stats[side].FlairPoints);
            Assert.AreEqual(65, unit.Find("s1").Morale);
        }

        [Test]
        public void Defend_CutsFrontalDamageBeyondHold()
        {
            int Taken(bool hold, bool defend)
            {
                var def = TestBattles.Field();
                def.TurnMode = TurnModes.UnitTurn;
                TestBattles.Unit(def, "d", 0, UnitType.Infantry, 4, 4, 0);
                TestBattles.Unit(def, "a", 1, UnitType.Infantry, 4, 3, 3);
                var s = new BattleState(def, 0, Difficulty.Normal, 1);
                var d = s.Find("d");
                d.Holding = hold || defend; d.Defending = defend;
                int before = d.Strength;
                Combat.Resolve(s, s.Find("a"), d, false, 100, new List<BattleEvent>());
                return before - d.Strength;
            }
            int open = Taken(false, false), held = Taken(true, false), defended = Taken(true, true);
            Assert.Greater(open, held);
            Assert.Greater(held, defended);
        }

        [Test]
        public void GeneralAbility_OfOneTurn_LastsExactlyOneRound()
        {
            const string json = "{ \"rev\": 1, \"generals\": [ { \"id\": \"seizer\", \"name\": \"Seizer\", \"era\": \"modern\", \"passive\": {}, " +
                                "\"ability\": { \"name\": \"Seize\", \"target\": \"none\", \"turns\": 1, \"mods\": { \"seizeInitiative\": true } } } ] }";
            var cat = GeneralLoader.FromJson(json);
            var def = Fixture();
            var s = new BattleState(def, 0, Difficulty.Normal, 1, BattleGenerals.Build(def, null, cat.Generals[0]));
            s.Pending[1] = new PendingAbility();
            TurnResolver.BeginRound(s);
            Assert.AreEqual(1, s.Active.Count, "the ability fires when the round opens");
            Assert.AreEqual("n0", s.RoundQueue[0], "side 1 seized the initiative: it leads every class this round");
            int count = 0;
            for (var u = TurnResolver.NextActor(s); u != null; u = TurnResolver.NextActor(s))
            {
                TurnResolver.ResolveActivation(s, u, Order.Hold(u.Id));
                count++;
                Assert.AreEqual(1, s.Active.Count, "still in force for every activation of the round");
            }
            Assert.AreEqual(12, count);
            TurnResolver.EndRound(s);
            Assert.AreEqual(0, s.Active.Count, "gone when the round ends, exactly like a Classic turn");
            TurnResolver.BeginRound(s);
            Assert.AreEqual("n0", s.RoundQueue[0], "round 2: side 1 leads by the normal alternation, not by the ability");
        }

        // ---------------- Stage 2: session, saves, replay ----------------

        static void PlaySomeRounds(BattleSession s, int rounds)
        {
            for (int r = 0; r < rounds && s.Phase == BattlePhase.Command; r++) s.AutoPlayRound();
        }

        /// <summary>A mixed game: a few Defend and Wait orders by hand, the AI's choice for the rest.</summary>
        static BattleSession PlayFull(BattleDefinition def, int side, ulong seed)
        {
            var s = Started(def, side, seed);
            int n = 0;
            for (int guard = 0; guard < 1000 && s.Phase == BattlePhase.Command; guard++)
            {
                var u = s.GetActor();
                if (u == null) { s.EndRound(); continue; }
                Order o;
                if (n % 7 == 3 && !s.State.Waited.Contains(u.Id) && u.State != FormationState.Routing) o = Order.Wait(u.Id);
                else if (n % 5 == 2 && u.State != FormationState.Routing) o = Order.Defend(u.Id);
                else o = AI.EnemyAI.DecideOne(s.State, u);
                n++;
                if (!s.TryIssueActivation(o, out _)) Assert.IsTrue(s.TryIssueActivation(u.State == FormationState.Routing ? Order.Rally(u.Id) : Order.Hold(u.Id), out var e), e);
            }
            return s;
        }

        [Test]
        public void Session_ActivationLoop_PlaysTheAiBetweenPlayerSlots()
        {
            var s = Started(Fixture(), 1); // the player is side 1, so side 0 acts first
            Assert.AreEqual("n0", s.GetActor().Id, "side 0's cavalry (and every earlier AI slot) already played");
            Assert.AreEqual(1, s.RoundReports.Count);
            Assert.AreEqual("s0", s.RoundReports[0].UnitId);
            Assert.AreSame(s.GetActor(), s.GetActor(), "repeat calls do not play more");
            Assert.IsTrue(s.TryIssueActivation(Order.Defend("n0"), out var err), err);
            Assert.IsTrue(s.State.Find("n0").Defending);
            Assert.IsFalse(s.TryIssueActivation(Order.Hold("s9"), out _));
            PlaySomeRounds(s, 1);
            Assert.AreEqual(2, s.State.Turn);
            Assert.AreEqual(12, s.RoundReports.Count, "RoundReports keeps the finished round until the next one opens");
        }

        [Test]
        public void Save_IsVersion3_OnlyForUnitTurn_AndRoundTripsMidRound()
        {
            var def = Fixture();
            var s = Started(def, 0, 11);
            PlaySomeRounds(s, 2);
            string err;
            var first = s.GetActor();
            Assert.IsTrue(s.TryIssueActivation(first.State == FormationState.Routing ? Order.Rally(first.Id) : Order.Defend(first.Id), out err), err);
            var wait = s.GetActor();
            Assert.IsTrue(s.TryIssueActivation(wait.State == FormationState.Routing ? Order.Rally(wait.Id) : Order.Wait(wait.Id), out err), err);
            s.GetActor();

            string json = s.ToSave().ToJson();
            StringAssert.Contains("\"version\":3", json.Replace(" ", ""));
            StringAssert.Contains("unit-turn", json);
            var save = SaveData.FromJson(json);
            Assert.AreEqual(3, save.Version);
            Assert.AreEqual(TurnModes.UnitTurn, save.TurnMode);
            Assert.AreEqual(2, save.RoundsEnded);

            var back = BattleSession.FromSave(Fixture(), save);
            Assert.AreEqual(s.State.Fingerprint(), back.State.Fingerprint());
            Assert.AreEqual(s.State.Turn, back.State.Turn);
            Assert.IsTrue(back.State.RoundOpen);
            Assert.AreEqual(s.GetActor().Id, back.GetActor().Id);

            // The restored game plays on exactly like the original.
            while (s.Phase == BattlePhase.Command) { s.AutoPlayRound(); back.AutoPlayRound(); }
            Assert.AreEqual(s.State.Fingerprint(), back.State.Fingerprint());
            Assert.AreEqual(s.GetResult().Score.Total, back.GetResult().Score.Total);
        }

        [Test]
        public void Save_ClassicStillWritesV1_AndLoadsUnchanged()
        {
            var def = Fixture(false);
            var s = Started(def, 0, 5);
            for (int i = 0; i < 3; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
            string json = s.ToSave().ToJson();
            StringAssert.Contains("\"version\":1", json.Replace(" ", ""));
            StringAssert.DoesNotContain("turnMode", json);
            StringAssert.DoesNotContain("activations", json);
            var back = BattleSession.FromSave(Fixture(false), SaveData.FromJson(json));
            Assert.AreEqual(s.State.Fingerprint(), back.State.Fingerprint());

            // And a real Classic battle with a v2-style save, as before.
            var cannae = BattleSession.Start(TestBattles.Cannae(), 0, Difficulty.Normal, 4);
            cannae.BeginBattle(); cannae.AutoOrderPlayer(); cannae.EndTurn();
            var loaded = SaveData.FromJson(cannae.ToSave().ToJson());
            Assert.AreEqual(1, loaded.Version);
            Assert.AreEqual(TurnModes.Simultaneous, loaded.TurnMode);
            Assert.AreEqual(cannae.State.Fingerprint(), BattleSession.FromSave(TestBattles.Cannae(), loaded).State.Fingerprint());
        }

        [Test]
        public void Save_ModeMismatch_IsRefused()
        {
            var save = SaveData.FromJson(PlayFull(Fixture(), 0, 2).ToSave().ToJson());
            Assert.Throws<System.ArgumentException>(() => BattleSession.FromSave(Fixture(false), save));
        }

        [Test]
        public void Replay_OfAUnitTurnBattle_Verifies_AndForgeriesFail()
        {
            for (int side = 0; side < 2; side++)
            {
                var s = PlayFull(Fixture(), side, 40 + (ulong)side);
                Assert.AreEqual(BattlePhase.Ended, s.Phase);
                var save = SaveData.FromJson(s.ToSave().ToJson());
                var v = ReplayVerifier.Verify(Fixture(), save);
                Assert.IsTrue(v.Valid, v.Reason);
                Assert.AreEqual(s.GetResult().Score.Total, v.Score);
                Assert.AreEqual(s.GetResult().TurnsPlayed, v.Turns);

                // The replay record carries the mode: the same save against a Classic definition is refused.
                var wrongMode = ReplayVerifier.Verify(Fixture(false), save);
                Assert.IsFalse(wrongMode.Valid);
                StringAssert.Contains("turn mode", wrongMode.Reason);

                // Re-ordering an activation (wrong formation for the slot) is refused.
                var forged = SaveData.FromJson(s.ToSave().ToJson());
                forged.Activations[2].Order = Order.Hold(forged.Activations[3].Order.UnitId);
                Assert.IsFalse(ReplayVerifier.Verify(Fixture(), forged).Valid);

                // Dropping the last activation leaves rounds unfinished.
                var cut = SaveData.FromJson(s.ToSave().ToJson());
                cut.Activations.RemoveAt(cut.Activations.Count - 1);
                Assert.IsFalse(ReplayVerifier.Verify(Fixture(), cut).Valid);
            }
        }

        [Test]
        public void Replay_ClassicVerifierStillWorks()
        {
            var s = BattleSession.Start(TestBattles.Cannae(), 0, Difficulty.Normal, 777);
            s.BeginBattle();
            for (int i = 0; i < 40 && s.Phase == BattlePhase.Command; i++) { s.AutoOrderPlayer(); s.EndTurn(); }
            Assert.IsTrue(ReplayVerifier.Verify(TestBattles.Cannae(), SaveData.FromJson(s.ToSave().ToJson())).Valid);
        }
    }
}
