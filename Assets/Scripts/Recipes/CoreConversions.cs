using System.Collections.Generic;

namespace PotionLab
{
    /// <summary>
    /// Turns the Unity assets (RecipeData, RecipeStep) into the plain data the Core rules work on (IngredientStep,
    /// BrewTarget, RecipePlan). The rules themselves live in Scripts/Core, where they are unit tested without Unity.
    /// </summary>
    public static class CoreConversions
    {
        public static IngredientStep ToStep(this RecipeStep step)
        {
            IngredientData ingredient = step.ingredient;
            return ingredient == null
                ? new IngredientStep(null, "(empty step)", step.prep)
                : new IngredientStep(ingredient.Id, ingredient.displayName, step.prep);
        }

        /// <summary>The steps that name an ingredient, in order. Empty steps are skipped, as SERVE has always done.</summary>
        public static List<IngredientStep> ToSteps(this IEnumerable<RecipeStep> steps)
        {
            var result = new List<IngredientStep>();
            foreach (RecipeStep step in steps)
            {
                if (step != null && step.ingredient != null) result.Add(step.ToStep());
            }
            return result;
        }

        /// <summary>The right answer SERVE compares the cauldron with.</summary>
        public static BrewTarget ToTarget(this RecipeData recipe)
        {
            return new BrewTarget(recipe.potionName, recipe.pourMin, recipe.pourMax, recipe.steps.ToSteps(), recipe.orderMatters, recipe.mixTimes);
        }

        /// <summary>The recipe as the level checker sees it. Empty steps are kept, so the checker can report them.</summary>
        public static RecipePlan ToPlan(this RecipeData recipe)
        {
            var steps = new List<IngredientStep>();
            foreach (RecipeStep step in recipe.steps)
            {
                if (step != null) steps.Add(step.ToStep());
            }
            return new RecipePlan(recipe.potionName, steps, recipe.pourMin, recipe.pourMax, recipe.mixTimes);
        }
    }
}
