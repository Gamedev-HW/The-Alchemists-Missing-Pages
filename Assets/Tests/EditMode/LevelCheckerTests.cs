using System.Collections.Generic;
using NUnit.Framework;
using static PotionLab.Tests.TestData;

namespace PotionLab.Tests
{
    public class LevelCheckerTests
    {
        // the easy level: four ingredients, one law
        static readonly string[] Shelf = { "silver_dew", "nightbell", "moonstone", "sun_honey" };
        static readonly Dictionary<string, Prep> Allowed = new Dictionary<string, Prep>
        {
            { "silver_dew", Prep.Heated },
            { "sun_honey", Prep.Heated },
            { "nightbell", Prep.SlicedHeated },
            { "moonstone", Prep.SlicedHeated }
        };

        static RecipePlan Recipe(string name, params IngredientStep[] steps)
        {
            return new RecipePlan(name, Steps(steps), 0.40f, 0.62f, 2);
        }

        static LevelPlan Level(List<OrderLaw> laws, params RecipePlan[] recipes)
        {
            return new LevelPlan("Easy", new HashSet<string>(Shelf), Allowed, laws, recipes, false);
        }

        static RecipePlan GlowingKey()
        {
            return Recipe("Glowing Key", Step("nightbell"), Step("moonstone", Prep.Sliced));
        }

        [Test]
        public void PlayableLevel_HasNoProblems()
        {
            CollectionAssert.IsEmpty(LevelChecker.Check(Level(Laws("nightbell>moonstone"), GlowingKey())));
        }

        [Test]
        public void LevelWithoutRecipes_IsAProblem()
        {
            Assert.AreEqual(1, LevelChecker.Check(Level(Laws())).Count);
        }

        [Test]
        public void IngredientNotOnTheShelf_IsAProblem()
        {
            List<string> problems = LevelChecker.Check(Level(Laws(), Recipe("Phoenix", Step("amber"))));
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("isn't on the shelf", problems[0]);
        }

        [Test]
        public void SlicingALiquid_IsAProblem()
        {
            List<string> problems = LevelChecker.Check(Level(Laws(), Recipe("Bad", Step("silver_dew", Prep.Sliced))));
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("can't be sliced", problems[0]);
        }

        [Test]
        public void ARecipeWhoseOrderBreaksALaw_IsAProblem()
        {
            // the right answer itself would make the cauldron explode
            RecipePlan backwards = Recipe("Backwards Key", Step("moonstone", Prep.Sliced), Step("nightbell"));
            List<string> problems = LevelChecker.Check(Level(Laws("nightbell>moonstone"), backwards));
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("explode", problems[0]);
        }

        [Test]
        public void ALawAboutAnIngredientNotOnTheShelf_IsAProblem()
        {
            List<string> problems = LevelChecker.Check(Level(Laws("ember_root>sun_honey"), GlowingKey()));
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("can never be broken", problems[0]);
        }

        [Test]
        public void ContradictingAndRepeatedLaws_AreProblems()
        {
            var laws = Laws("nightbell>moonstone", "moonstone>nightbell", "nightbell>moonstone");
            List<string> problems = LevelChecker.Check(Level(laws, Recipe("Tea", Step("sun_honey"))));
            Assert.AreEqual(3, problems.Count, string.Join("\n", problems));
        }

        [Test]
        public void EmptySilverBand_IsAProblem()
        {
            var recipe = new RecipePlan("Odd", Steps(Step("nightbell")), 0.6f, 0.4f, 1);
            Assert.AreEqual(1, LevelChecker.CheckRecipe(Level(Laws()), recipe).Count);
        }

        [Test]
        public void GuidedLevelWithTwoRecipes_IsAProblem()
        {
            var level = new LevelPlan("Tutorial", new HashSet<string>(Shelf), Allowed, Laws(), new[] { GlowingKey(), GlowingKey() }, true);
            Assert.AreEqual(1, LevelChecker.Check(level).Count);
        }
    }
}
