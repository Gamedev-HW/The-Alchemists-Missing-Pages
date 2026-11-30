using NUnit.Framework;
using static PotionLab.Tests.TestData;

namespace PotionLab.Tests
{
    public class OrderLawsTests
    {
        [Test]
        public void NoLaws_NothingExplodes()
        {
            Assert.AreEqual(-1, OrderLaws.FindBroken(Laws(), Ids("moonstone"), "nightbell"));
        }

        [Test]
        public void FirstAddedAfterSecond_BreaksTheLaw()
        {
            // law: nightbell before moonstone; the moonstone is already in, the nightbell comes too late
            Assert.AreEqual(0, OrderLaws.FindBroken(Laws("nightbell>moonstone"), Ids("moonstone"), "nightbell"));
        }

        [Test]
        public void FirstAddedBeforeSecond_IsLawful()
        {
            Assert.AreEqual(-1, OrderLaws.FindBroken(Laws("nightbell>moonstone"), Ids("nightbell"), "moonstone"));
        }

        [Test]
        public void OnlyOneOfThePair_IsLawful()
        {
            var laws = Laws("nightbell>moonstone");
            Assert.AreEqual(-1, OrderLaws.FindBroken(laws, Ids(), "moonstone"), "the second alone");
            Assert.AreEqual(-1, OrderLaws.FindBroken(laws, Ids(), "nightbell"), "the first alone");
        }

        [Test]
        public void UnrelatedIngredients_AreIgnored()
        {
            Assert.AreEqual(-1, OrderLaws.FindBroken(Laws("nightbell>moonstone"), Ids("amber", "glowcap"), "silver_dew"));
        }

        [Test]
        public void ReturnsTheIndexOfTheLawThatWasBroken()
        {
            var laws = Laws("ember_root>sun_honey", "silver_dew>glowcap");
            Assert.AreEqual(1, OrderLaws.FindBroken(laws, Ids("sun_honey", "glowcap"), "silver_dew"));
        }

        [Test]
        public void IncompleteLaws_NeverExplode()
        {
            var laws = Laws("moonstone>moonstone");
            laws.Add(new OrderLaw(null, "moonstone"));
            Assert.AreEqual(-1, OrderLaws.FindBroken(laws, Ids("moonstone"), "moonstone"));
        }

        [Test]
        public void FirstBreak_FindsTheFirstUnlawfulAddition()
        {
            var laws = Laws("frost_lily>dragon_scale", "bog_berries>star_essence");
            int position = OrderLaws.FirstBreak(laws, Ids("star_essence", "dragon_scale", "frost_lily"), out int law);
            Assert.AreEqual(2, position);
            Assert.AreEqual(0, law);
        }

        [Test]
        public void FirstBreak_LawfulOrder_ReturnsMinusOne()
        {
            int position = OrderLaws.FirstBreak(Laws("frost_lily>dragon_scale"), Ids("frost_lily", "dragon_scale"), out int law);
            Assert.AreEqual(-1, position);
            Assert.AreEqual(-1, law);
        }

        [Test]
        public void ReversedLaws_Contradict()
        {
            var laws = Laws("amber>griffin_feather", "griffin_feather>amber", "amber>bog_berries");
            Assert.IsTrue(OrderLaws.Contradict(laws[0], laws[1]));
            Assert.IsFalse(OrderLaws.Contradict(laws[0], laws[2]));
        }
    }
}
