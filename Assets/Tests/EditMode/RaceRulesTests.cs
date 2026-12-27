using NUnit.Framework;

namespace PotionLab.Tests
{
    public class RaceRulesTests
    {
        [TestCase(false, true, true, false)]
        [TestCase(true, false, true, false)]
        [TestCase(true, true, false, false)]
        [TestCase(true, true, true, true)]
        public void CountdownRequiresTwoReadyPlayers(bool seated, bool first, bool second, bool expected)
        {
            Assert.AreEqual(expected, RaceRules.CanStart(seated, first, second));
        }

        [TestCase(RacePhase.Waiting, true, 0, 1, false)]
        [TestCase(RacePhase.Countdown, true, 0, 1, false)]
        [TestCase(RacePhase.Running, false, 0, 1, false)]
        [TestCase(RacePhase.Running, true, 0, 1, true)]
        [TestCase(RacePhase.Running, true, 1, 2, true)]
        [TestCase(RacePhase.Running, true, 0, 2, false)]
        [TestCase(RacePhase.Running, true, 1, 1, false)]
        [TestCase(RacePhase.Running, true, 2, 3, false)]
        [TestCase(RacePhase.Finished, true, 1, 2, false)]
        [TestCase(RacePhase.Aborted, true, 0, 1, false)]
        public void ProgressRequiresNextValidRecipe(RacePhase phase, bool seated, int previous, int reported, bool expected)
        {
            Assert.AreEqual(expected, RaceRules.AcceptProgress(phase, seated, previous, reported));
        }

        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        public void OnlyTwoCompletedPotionsWin(int count, bool expected)
        {
            Assert.AreEqual(expected, RaceRules.IsWinner(count));
        }
    }
}
