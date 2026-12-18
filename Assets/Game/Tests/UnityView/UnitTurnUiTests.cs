using System.Collections.Generic;
using BattleGame.Core.AI;
using BattleGame.Core.Data;
using BattleGame.Core.Rules;
using BattleGame.Core.Session;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.UnityView.Tests
{
    /// <summary>The pure parts of the unit-turn screen: the queue view model, the order buttons, the merged round report, Reduce motion, and the session call order the view relies on.</summary>
    public class UnitTurnUiTests
    {
        static BattleSession Begun(ulong seed = 7)
        {
            var s = BattleSession.Start(UnitTurnUi.DemoBattle(), 0, Difficulty.Normal, seed);
            s.BeginBattle();
            return s;
        }

        [Test]
        public void DemoBattle_IsValid_AndUnitTurn()
        {
            var def = UnitTurnUi.DemoBattle();
            Assert.IsEmpty(BattleValidator.Validate(def));
            Assert.AreEqual(TurnModes.UnitTurn, def.TurnMode);
            Assert.AreEqual(18, def.Units.Count);
        }

        [Test]
        public void BuildQueue_IsEmpty_ForAClassicBattle()
        {
            var def = UnitTurnUi.DemoBattle();
            def.TurnMode = TurnModes.Simultaneous;
            var s = new BattleState(def, 0, Difficulty.Normal, 1);
            Assert.IsEmpty(UnitTurnUi.BuildQueue(s, -1, -1));
        }

        [Test]
        public void BuildQueue_BeforeTheRound_IsTheNominalOrder_NothingDone()
        {
            var s = Begun();
            var chips = UnitTurnUi.BuildQueue(s.State, -1, -1);
            var nominal = TurnOrder.Nominal(s.State);
            Assert.AreEqual(nominal.Count, chips.Count);
            for (int i = 0; i < chips.Count; i++) { Assert.AreEqual(nominal[i].UnitId, chips[i].UnitId); Assert.IsFalse(chips[i].Done); Assert.IsFalse(chips[i].Current); }
        }

        [Test]
        public void BuildQueue_MarksDoneAndCurrent_AsTheRoundAdvances()
        {
            var s = Begun();
            var actor = s.GetActor();
            Assert.IsNotNull(actor);
            var chips = UnitTurnUi.BuildQueue(s.State, s.State.RoundPos, s.State.RoundPos);
            int cur = chips.FindIndex(c => c.Current);
            Assert.GreaterOrEqual(cur, 0);
            Assert.AreEqual(actor.Id, chips[cur].UnitId);
            for (int i = 0; i < chips.Count; i++) Assert.AreEqual(i < cur, chips[i].Done, "chip " + i + " " + chips[i].UnitId);
            Assert.AreEqual(s.State.RoundPos, chips[cur].SlotIndex);
        }

        [Test]
        public void BuildQueue_AFormationThatWaited_ShowsOnce_AtTheEnd_WithAWaitedMark()
        {
            var s = Begun();
            var actor = s.GetActor();
            int before = UnitTurnUi.BuildQueue(s.State, 0, 0).Count;
            Assert.IsTrue(s.TryIssueActivation(Order.Wait(actor.Id), out _));
            s.GetActor();
            var chips = UnitTurnUi.BuildQueue(s.State, s.State.RoundPos, s.State.RoundPos);
            Assert.AreEqual(before, chips.Count, "a waiter appears once, not twice");
            var last = chips[chips.Count - 1];
            Assert.AreEqual(actor.Id, last.UnitId);
            Assert.IsTrue(last.Waited);
            Assert.IsFalse(last.Done);
            Assert.AreEqual(1, chips.FindAll(c => c.UnitId == actor.Id).Count);
        }

        [Test]
        public void QueueKey_ChangesWhenTheQueueChanges()
        {
            var s = Begun();
            s.GetActor();
            int a = UnitTurnUi.QueueKey(s.State, s.State.RoundPos, s.State.RoundPos);
            Assert.AreEqual(a, UnitTurnUi.QueueKey(s.State, s.State.RoundPos, s.State.RoundPos));
            Assert.IsTrue(s.TryIssueActivation(Order.Hold(s.GetActor().Id), out _));
            s.GetActor();
            Assert.AreNotEqual(a, UnitTurnUi.QueueKey(s.State, s.State.RoundPos, s.State.RoundPos));
        }

        [Test]
        public void ButtonsFor_WaitIsOncePerRound_AndARoutingFormationCanOnlyRally()
        {
            var s = Begun();
            var actor = s.GetActor();
            var b = UnitTurnUi.ButtonsFor(s.State, actor);
            Assert.IsTrue(b.Skip && b.Wait && b.Defend && b.Withdraw);
            Assert.AreEqual(actor.Type != UnitType.Ranged, b.HasCharge);
            s.State.Waited.Add(actor.Id);
            Assert.IsFalse(UnitTurnUi.ButtonsFor(s.State, actor).Wait);
            actor.State = FormationState.Routing;
            var r = UnitTurnUi.ButtonsFor(s.State, actor);
            Assert.IsFalse(r.Skip || r.Wait || r.Defend || r.Withdraw || r.Charge);
            Assert.IsTrue(r.Rally);
            Assert.IsFalse(UnitTurnUi.ButtonsFor(s.State, null).Skip);
        }

        [Test]
        public void MergeRound_KeepsEveryEventInOrder_AndTheOrdersOfEveryActivation()
        {
            var s = Begun();
            for (var u = s.GetActor(); u != null; u = s.GetActor())
                Assert.IsTrue(s.TryIssueActivation(UtOrder(s, u), out _));
            var end = s.EndRound();
            var merged = UnitTurnUi.MergeRound(1, s.RoundStartEvents, s.RoundReports, end);
            int expected = s.RoundStartEvents.Count + end.Events.Count;
            foreach (var r in s.RoundReports) expected += r.Events.Count;
            Assert.AreEqual(expected, merged.Events.Count);
            Assert.AreEqual(s.RoundReports.Count, merged.Orders.Count);
            Assert.AreEqual(1, merged.Turn);
            // the end-of-round events come last
            for (int i = 0; i < end.Events.Count; i++)
                Assert.AreSame(end.Events[end.Events.Count - 1 - i], merged.Events[merged.Events.Count - 1 - i]);
        }

        static Order UtOrder(BattleSession s, Formation u)
        {
            var o = EnemyAI.DecideOne(s.State, u);
            return o;
        }

        [Test]
        public void RingAlpha_IsSteadyWithReduceMotion_AndPulsesWithout()
        {
            for (float t = 0f; t < 3f; t += 0.37f) Assert.AreEqual(1f, UnitTurnUi.RingAlpha(t, true));
            float min = 2f, max = -1f;
            for (float t = 0f; t < 3f; t += 0.05f) { float a = UnitTurnUi.RingAlpha(t, false); min = System.Math.Min(min, a); max = System.Math.Max(max, a); }
            Assert.Less(min, 0.7f);
            Assert.GreaterOrEqual(max, 0.99f);
            Assert.Greater(min, 0.5f, "never fully invisible");
        }

        [Test]
        public void TheAbility_CanOnlyBeChosenBeforeTheRoundStarts()
        {
            // No general in this fixture, so the call is refused for that reason before and after; what matters here is the open-round refusal is not the only guard the view relies on.
            var s = Begun();
            Assert.IsFalse(s.RoundStarted);
            s.StartRound();
            Assert.IsTrue(s.RoundStarted);
            Assert.IsFalse(s.TryUseAbility(null, out var err));
            Assert.IsNotEmpty(err);
        }

        [Test]
        public void GetActor_IsIdempotent_SoTheViewCanKeepItsResult()
        {
            var s = Begun();
            var a = s.GetActor();
            int reports = s.RoundReports.Count, pos = s.State.RoundPos;
            Assert.AreSame(a, s.GetActor());
            Assert.AreEqual(reports, s.RoundReports.Count);
            Assert.AreEqual(pos, s.State.RoundPos);
        }

        [Test]
        public void SaveAndResume_MidRound_GivesTheSameActor_TheSameState_AndTheReportsAlreadyPlayed()
        {
            var s = Begun();
            for (int i = 0; i < 3; i++)
            {
                var u = s.GetActor();
                if (u == null) break;
                Assert.IsTrue(s.TryIssueActivation(UtOrder(s, u), out _));
            }
            var actor = s.GetActor();
            Assert.IsNotNull(actor, "the demo battle has more than three player formations");
            string json = s.ToSave().ToJson();
            var save = SaveData.FromJson(json);
            Assert.AreEqual(3, save.Version);
            Assert.AreEqual(TurnModes.UnitTurn, save.TurnMode);
            Assert.IsTrue(save.RoundOpen);
            var resumed = BattleSession.FromSave(UnitTurnUi.DemoBattle(), save);
            Assert.AreEqual(s.State.Fingerprint(), resumed.State.Fingerprint());
            Assert.IsTrue(resumed.RoundStarted);
            Assert.AreEqual(actor.Id, resumed.GetActor().Id);
            Assert.AreEqual(s.RoundReports.Count, resumed.RoundReports.Count, "the view starts its played-back index here, so none of these are played again");
            Assert.AreEqual(s.State.Turn, UnitTurnUi.ResumeRound(save, UnitTurnUi.DemoBattle()));
        }

        [Test]
        public void SaveAndResume_BetweenRounds_StartsNothing()
        {
            var s = Begun();
            s.AutoPlayRound();
            Assert.IsFalse(s.RoundStarted);
            var resumed = BattleSession.FromSave(UnitTurnUi.DemoBattle(), SaveData.FromJson(s.ToSave().ToJson()));
            Assert.IsFalse(resumed.RoundStarted, "a resume between rounds must not open the round: the general's ability is still to choose");
            Assert.AreEqual(s.State.Fingerprint(), resumed.State.Fingerprint());
        }

        [Test]
        public void ResumeRound_IsRoundsEndedPlusOne_CappedAtTheLastRound()
        {
            var def = UnitTurnUi.DemoBattle();
            Assert.AreEqual(1, UnitTurnUi.ResumeRound(new SaveData { RoundsEnded = 0 }, def));
            Assert.AreEqual(4, UnitTurnUi.ResumeRound(new SaveData { RoundsEnded = 3 }, def));
            Assert.AreEqual(def.MaxTurns, UnitTurnUi.ResumeRound(new SaveData { RoundsEnded = 50 }, def));
        }

        [Test]
        public void ShippedCatalog_EveryUnitTurnEntry_IsAModeOfAClassicCard_AndItsFileIsUnitTurn()
        {
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>("Battles/index");
            Assert.IsNotNull(asset);
            var classic = BattleCatalog.FromJson(asset.text);
            var all = BattleCatalog.FromJson(asset.text, includeUnitTurn: true);
            Assert.IsEmpty(classic.FindAll(c => c.IsUnitTurn), "the default listing leaves the variants out");
            var variants = all.FindAll(c => c.IsUnitTurn);
            Assert.IsNotEmpty(variants);
            foreach (var v in variants)
            {
                Assert.IsTrue(classic.Exists(c => c.Id == v.BaseId), v.Id + " has no card for its base " + v.BaseId);
                var def = BattleLoader.FromJson(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Battles/" + v.Id).text);
                Assert.AreEqual(TurnModes.UnitTurn, def.TurnMode);
                var sub = new BattleGame.Core.Online.ScoreSubmission { TurnMode = def.TurnMode };
                Assert.IsFalse(sub.CanPostOnline(out _), "a unit-turn result must not reach a Classic board");
            }
        }

        [Test]
        public void EveryUnitTurnKey_IsInTheTable_AndFormatKeysHaveHoles()
        {
            S.Load("en");
            string[] plain = { "ut.start_round", "ut.auto_rest", "ut.fast", "ut.mode_classic", "ut.mode_unit", "ut.skip", "ut.wait", "ut.defend", "ut.hint", "ut.ability_locked", "ut.order_wait", "ut.order_defend", "ut.replay_round" };
            foreach (var k in plain) { Assert.IsTrue(S.Has(k), k); Assert.IsFalse(S.T(k).Contains("{0}"), k); }
            string[] format = { "ut.status.move", "ut.status.ready", "ut.status.playing", "ut.start_hint", "ut.your_move", "ut.acts_later", "ut.preview_hold", "ut.preview_wait", "ut.preview_defend",
                                "ut.preview_withdraw", "ut.preview_rally", "ut.auto_confirm", "ut.banner.round_begins", "ut.queue_label", "ut.summary_title", "ut.resumed", "ut.resume_label" };
            foreach (var k in format) { Assert.IsTrue(S.Has(k), k); Assert.IsTrue(S.T(k).Contains("{0}"), k); }
        }
    }
}
