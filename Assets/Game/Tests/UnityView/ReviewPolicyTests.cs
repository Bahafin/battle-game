using NUnit.Framework;

namespace BattleGame.UnityView.Tests
{
    public class ReviewPolicyTests
    {
        [Test] public void NotAfterALoss() => Assert.IsFalse(ReviewPolicy.ShouldAsk(false, 5, "", "1.0", false));

        [Test]
        public void NotBeforeTheThirdWin()
        {
            Assert.IsFalse(ReviewPolicy.ShouldAsk(true, 2, "", "1.0", false));
            Assert.IsTrue(ReviewPolicy.ShouldAsk(true, 3, "", "1.0", false));
        }

        [Test]
        public void OncePerVersion()
        {
            Assert.IsFalse(ReviewPolicy.ShouldAsk(true, 9, "1.0", "1.0", false));
            Assert.IsTrue(ReviewPolicy.ShouldAsk(true, 9, "1.0", "1.1", false));
        }

        [Test] public void NeverWhileRecording() => Assert.IsFalse(ReviewPolicy.ShouldAsk(true, 9, "", "1.0", true));

        [Test]
        public void ShareMessage_SaysScoreBattleSideAndHistory()
        {
            string beat = ReviewPolicy.ShareMessage(67, "Battle of Marathon", "Athens and Plataea", "Miltiades", 60);
            StringAssert.Contains("I scored 67 on Battle of Marathon as Athens and Plataea.", beat);
            StringAssert.Contains("beats Miltiades (60)", beat);
            StringAssert.Contains("Refought", beat);
            string worse = ReviewPolicy.ShareMessage(35, "Battle of Marathon", "Athens and Plataea", "Miltiades", 67);
            StringAssert.Contains("Miltiades scored 67", worse);
            StringAssert.DoesNotContain("beats", worse);
        }

        [Test]
        public void ClipboardPlatform_DoesNotClaimAShareSheet()
        {
            Assert.IsFalse(new ClipboardPlatform().HasShareSheet);
            Assert.DoesNotThrow(() => new ClipboardPlatform().RequestReview());
        }
    }
}
