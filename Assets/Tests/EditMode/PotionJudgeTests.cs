using System.Collections.Generic;
using NUnit.Framework;
using static PotionLab.Tests.TestData;

namespace PotionLab.Tests
{
    public class PotionJudgeTests
    {
        // Ember Tonic: Ember Root heated, Nightbell Leaves sliced, Sun Honey raw; 3 stirs; order matters
        static BrewTarget EmberTonic(bool orderMatters = true)
        {
            var steps = Steps(Step("ember_root", Prep.Heated), Step("nightbell", Prep.Sliced), Step("sun_honey"));
            return new BrewTarget("Ember Tonic", 0.40f, 0.62f, steps, orderMatters, 3);
        }

        static Verdict Judge(BrewTarget target, float level, List<IngredientStep> added, int mixes)
        {
            return PotionJudge.Judge(target, new BrewAttempt(level, added, mixes));
        }

        static List<IngredientStep> RightIngredients()
        {
            return Steps(Step("ember_root", Prep.Heated), Step("nightbell", Prep.Sliced), Step("sun_honey"));
        }

        [Test]
        public void ExactBrew_IsPerfect()
        {
            Verdict verdict = Judge(EmberTonic(), 0.5f, RightIngredients(), 3);
            Assert.IsTrue(verdict.IsPerfect);
            Assert.AreEqual("", verdict.Message);
        }

        [Test]
        public void TheEdgesOfTheSilverBand_AreInside()
        {
            Assert.IsTrue(Judge(EmberTonic(), 0.40f, RightIngredients(), 3).IsPerfect);
            Assert.IsTrue(Judge(EmberTonic(), 0.62f, RightIngredients(), 3).IsPerfect);
        }

        [Test]
        public void LiquidOutsideTheBand_IsTheFirstThingReported()
        {
            // the ingredients are wrong too, but the liquid is checked first
            Assert.AreEqual(VerdictKind.TooLittleLiquid, Judge(EmberTonic(), 0.2f, Steps(), 0).Kind);
            Assert.AreEqual(VerdictKind.TooMuchLiquid, Judge(EmberTonic(), 0.9f, Steps(), 0).Kind);
        }

        [Test]
        public void MissingIngredient_NamesIt()
        {
            Verdict verdict = Judge(EmberTonic(), 0.5f, Steps(Step("ember_root", Prep.Heated), Step("nightbell", Prep.Sliced)), 3);
            Assert.AreEqual(VerdictKind.Missing, verdict.Kind);
            StringAssert.Contains("Sun Honey", verdict.Message);
        }

        [Test]
        public void WrongPreparation_SaysWhatItShouldBe()
        {
            var added = Steps(Step("ember_root", Prep.Sliced), Step("nightbell", Prep.Sliced), Step("sun_honey"));
            Verdict verdict = Judge(EmberTonic(), 0.5f, added, 3);
            Assert.AreEqual(VerdictKind.WrongPrep, verdict.Kind);
            Assert.AreEqual("Ember Root should be heated, not sliced.", verdict.Message);
        }

        [Test]
        public void ExtraIngredient_DoesNotBelong()
        {
            List<IngredientStep> added = RightIngredients();
            added.Add(Step("glowcap"));
            Assert.AreEqual(VerdictKind.DoesNotBelong, Judge(EmberTonic(), 0.5f, added, 3).Kind);
        }

        [Test]
        public void SameIngredientTwice_IsRepeated()
        {
            List<IngredientStep> added = RightIngredients();
            added.Add(Step("sun_honey"));
            Assert.AreEqual(VerdictKind.Repeated, Judge(EmberTonic(), 0.5f, added, 3).Kind);
        }

        [Test]
        public void WrongOrder_WhenOrderMatters_NamesTheFirstMisplacedIngredient()
        {
            var added = Steps(Step("nightbell", Prep.Sliced), Step("ember_root", Prep.Heated), Step("sun_honey"));
            Verdict verdict = Judge(EmberTonic(), 0.5f, added, 3);
            Assert.AreEqual(VerdictKind.WrongOrder, verdict.Kind);
            Assert.AreEqual("Right ingredients, wrong order: Ember Root goes in first.", verdict.Message);
        }

        [Test]
        public void AnyOrder_WhenOrderDoesNotMatter_IsPerfect()
        {
            var added = Steps(Step("sun_honey"), Step("nightbell", Prep.Sliced), Step("ember_root", Prep.Heated));
            Assert.IsTrue(Judge(EmberTonic(orderMatters: false), 0.5f, added, 3).IsPerfect);
        }

        [Test]
        public void Stirring_TooLittleOrTooMuch()
        {
            Assert.AreEqual(VerdictKind.TooFewMixes, Judge(EmberTonic(), 0.5f, RightIngredients(), 2).Kind);
            Assert.AreEqual(VerdictKind.TooManyMixes, Judge(EmberTonic(), 0.5f, RightIngredients(), 4).Kind);
        }
    }
}
