using System.Collections.Generic;
using NUnit.Framework;
using static PotionLab.Tests.TestData;

namespace PotionLab.Tests
{
    public class TutorialPlannerTests
    {
        static List<GuideKind> Kinds(List<GuideStep> steps)
        {
            return steps.ConvertAll(step => step.Kind);
        }

        [Test]
        public void MoonlightElixir_FollowsTheRecipe()
        {
            List<GuideStep> plan = TutorialPlanner.Plan(Steps(Step("moonstone", Prep.Sliced)), 2, readBookFirst: true);

            CollectionAssert.AreEqual(new[]
            {
                GuideKind.OpenBook, GuideKind.CloseBook, GuideKind.Pour, GuideKind.PickIngredient,
                GuideKind.Spell, GuideKind.DropInPot, GuideKind.Mix, GuideKind.Serve
            }, Kinds(plan));
            Assert.AreEqual("moonstone", plan[3].IngredientId);
            Assert.AreEqual(Prep.Sliced, plan[4].Spell);
            Assert.AreEqual(1, plan[5].Count, "one moonstone in the pot");
            Assert.AreEqual(2, plan[6].Count, "two stirs");
        }

        [Test]
        public void WithoutTheBook_StartsWithPour()
        {
            List<GuideStep> plan = TutorialPlanner.Plan(Steps(Step("moonstone")), 1, readBookFirst: false);
            Assert.AreEqual(GuideKind.Pour, plan[0].Kind);
        }

        [Test]
        public void RawIngredient_HasNoSpellStep()
        {
            List<GuideStep> plan = TutorialPlanner.Plan(Steps(Step("silver_dew")), 1, false);
            CollectionAssert.AreEqual(new[]
            {
                GuideKind.Pour, GuideKind.PickIngredient, GuideKind.DropInPot, GuideKind.Mix, GuideKind.Serve
            }, Kinds(plan));
        }

        [Test]
        public void SlicedAndHeated_SlicesFirstThenHeats()
        {
            List<GuideStep> plan = TutorialPlanner.Plan(Steps(Step("dragon_scale", Prep.SlicedHeated)), 1, false);
            Assert.AreEqual(Prep.Sliced, plan[2].Spell);
            Assert.AreEqual(Prep.Heated, plan[3].Spell);
            Assert.AreEqual(BrewActionId.Slice, plan[2].Button);
            Assert.AreEqual(BrewActionId.Heat, plan[3].Button);
        }

        [Test]
        public void SameIngredientTwice_CountsUpInThePot()
        {
            List<GuideStep> plan = TutorialPlanner.Plan(Steps(Step("amber"), Step("amber")), 1, false);
            List<GuideStep> drops = plan.FindAll(step => step.Kind == GuideKind.DropInPot);
            Assert.AreEqual(1, drops[0].Count);
            Assert.AreEqual(2, drops[1].Count);
        }

        [Test]
        public void NoStirring_HasNoMixStep()
        {
            List<GuideStep> plan = TutorialPlanner.Plan(Steps(Step("amber")), 0, false);
            Assert.IsFalse(Kinds(plan).Contains(GuideKind.Mix));
            Assert.AreEqual(GuideKind.Serve, plan[plan.Count - 1].Kind);
        }

        [Test]
        public void EmptyIngredientSteps_AreSkipped()
        {
            List<GuideStep> plan = TutorialPlanner.Plan(Steps(new IngredientStep(null, null, Prep.Raw)), 1, false);
            Assert.IsFalse(Kinds(plan).Contains(GuideKind.PickIngredient));
        }
    }
}
