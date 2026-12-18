using System.Collections.Generic;
using BattleGame.Core.Sim;
using NUnit.Framework;

namespace BattleGame.Core.Tests
{
    public class TurnOrderTests
    {
        [Test]
        public void Nominal_ListsEveryFieldedFormationOnce_ByInitiativeClass()
        {
            var state = new BattleState(TestBattles.Cannae(), 0, Difficulty.Normal, 1);
            var slots = TurnOrder.Nominal(state);
            int onField = 0;
            foreach (var u in state.Units) if (u.OnField) onField++;
            Assert.AreEqual(onField, slots.Count);
            var seen = new HashSet<string>();
            int last = 0;
            foreach (var s in slots)
            {
                Assert.IsTrue(seen.Add(s.UnitId), "duplicate " + s.UnitId);
                Assert.GreaterOrEqual(s.InitiativeClass, last, "classes must not go backwards");
                last = s.InitiativeClass;
            }
        }

        [Test]
        public void Nominal_MatchesTheResolversOrder_AndTheLeaderSwapsEachTurn()
        {
            var state = new BattleState(TestBattles.Cannae(), 0, Difficulty.Normal, 1);
            var slots = TurnOrder.Nominal(state);
            var real = TurnResolver.InitiativeOrder(state);
            for (int i = 0; i < real.Count; i++) Assert.AreEqual(real[i].Id, slots[i].UnitId);
            int firstSideTurn1 = slots[0].Side;
            state.Turn = 2;
            Assert.AreNotEqual(firstSideTurn1, TurnOrder.Nominal(state)[0].Side, "the first mover alternates each turn");
        }
    
        [Test]
        public void ClassLabelKey_CoversTheFourClasses_AndClamps()
        {
            Assert.AreEqual("turnorder.class.0", TurnOrder.ClassLabelKey(0));
            Assert.AreEqual("turnorder.class.3", TurnOrder.ClassLabelKey(3));
            Assert.AreEqual("turnorder.class.3", TurnOrder.ClassLabelKey(9));
            Assert.AreEqual("turnorder.class.0", TurnOrder.ClassLabelKey(-1));
        }
    }
}
