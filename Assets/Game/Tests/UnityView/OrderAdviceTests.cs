using NUnit.Framework;

namespace BattleGame.UnityView.Tests
{
    public class OrderAdviceTests
    {
        [Test]
        public void RoutingAndNotInContact_RallyIsOn_OtherOrdersAreOff()
        {
            Assert.IsTrue(OrderAdvice.CanRally(inContact: false));
            Assert.IsFalse(OrderAdvice.CanGiveOtherOrders(routing: true));
            Assert.AreEqual("info.routing_only_rally", OrderAdvice.ReasonKey(routing: true, inContact: false));
        }

        [Test]
        public void RoutingAndInContact_RallyIsOff_AndTheReasonSaysItBreaksAwayOnItsOwn()
        {
            Assert.IsFalse(OrderAdvice.CanRally(inContact: true));
            Assert.AreEqual("info.routing_in_contact", OrderAdvice.ReasonKey(routing: true, inContact: true));
        }

        [Test]
        public void NotRoutingAndInContact_RallyIsOff_OtherOrdersAreOn()
        {
            Assert.IsFalse(OrderAdvice.CanRally(inContact: true));
            Assert.IsTrue(OrderAdvice.CanGiveOtherOrders(routing: false));
            Assert.AreEqual("info.rally_in_contact", OrderAdvice.ReasonKey(routing: false, inContact: true));
        }

        [Test]
        public void ReadyAndFree_NothingToExplain()
        {
            Assert.IsTrue(OrderAdvice.CanRally(false));
            Assert.IsNull(OrderAdvice.ReasonKey(false, false));
        }

        [Test]
        public void EveryReasonKey_IsInTheStringTable()
        {
            S.Load("en");
            foreach (var routing in new[] { false, true })
                foreach (var contact in new[] { false, true })
                {
                    var key = OrderAdvice.ReasonKey(routing, contact);
                    if (key != null) Assert.IsTrue(S.Has(key), key);
                }
        }
    }
}
