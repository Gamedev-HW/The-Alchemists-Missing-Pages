using System.Collections.Generic;
using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// Turns a live event from the config into a real LevelData: its recipe, its shelf (the config's "shelf", or just
    /// the recipe's ingredients) and its Laws of the Cauldron (the config's "laws", e.g. "nightbell>moonstone").
    /// The level is checked like every other level, so a broken config can't make a level that can't be finished.
    /// Static because it is a pure conversion: it keeps no state.
    /// </summary>
    public static class LiveLevelFactory
    {
        /// <summary>The event's level, or null with the reason in 'problem'.</summary>
        public static LevelData Create(LiveEvent source, IReadOnlyList<IngredientData> ingredients, string difficulty, string buttonNote,
            out string problem)
        {
            if (source.recipe == null || source.recipe.steps == null || source.recipe.steps.Length == 0)
            {
                problem = "it has no recipe";
                return null;
            }
            RecipeData recipe = LiveRecipeFactory.Create(source.recipe, ingredients, out problem);
            if (recipe == null) return null;

            var level = ScriptableObject.CreateInstance<LevelData>();
            level.name = "Event_" + source.id;   // also the key that remembers it was finished
            level.levelName = string.IsNullOrEmpty(source.title) ? recipe.potionName : source.title;
            level.difficulty = difficulty;
            level.intro = source.startMessage;
            level.buttonNote = buttonNote;
            level.recipes = new List<RecipeData> { recipe };
            if (!FillShelf(level, source, recipe, ingredients, out problem)) return null;
            if (!FillLaws(level, source, ingredients, out problem)) return null;

            List<string> problems = level.Problems();
            if (problems.Count > 0)
            {
                problem = problems[0];
                return null;
            }
            return level;
        }

        static bool FillShelf(LevelData level, LiveEvent source, RecipeData recipe, IReadOnlyList<IngredientData> ingredients, out string problem)
        {
            problem = null;
            level.shelf = new List<IngredientData>();
            if (source.shelf == null || source.shelf.Length == 0)
            {
                foreach (RecipeStep step in recipe.steps)
                {
                    if (!level.shelf.Contains(step.ingredient)) level.shelf.Add(step.ingredient);
                }
                return true;
            }
            foreach (string id in source.shelf)
            {
                IngredientData ingredient = LiveRecipeFactory.FindIngredient(ingredients, id);
                if (ingredient == null)
                {
                    problem = $"unknown ingredient '{id}' on the shelf";
                    return false;
                }
                if (!level.shelf.Contains(ingredient)) level.shelf.Add(ingredient);
            }
            return true;
        }

        static bool FillLaws(LevelData level, LiveEvent source, IReadOnlyList<IngredientData> ingredients, out string problem)
        {
            problem = null;
            level.laws = new List<OrderRule>();
            if (source.laws == null) return true;
            foreach (string law in source.laws)
            {
                string[] pair = law.Split('>');
                IngredientData first = pair.Length == 2 ? LiveRecipeFactory.FindIngredient(ingredients, pair[0].Trim()) : null;
                IngredientData second = pair.Length == 2 ? LiveRecipeFactory.FindIngredient(ingredients, pair[1].Trim()) : null;
                if (first == null || second == null)
                {
                    problem = $"the law '{law}' should be two ingredient ids, like \"nightbell>moonstone\"";
                    return false;
                }
                level.laws.Add(new OrderRule { first = first, second = second });
            }
            return true;
        }
    }
}
