using System;
using System.Collections.Generic;
using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// One level. Every level is played in the same lab; what changes is the recipes (more ingredients, more spells),
    /// which ingredients are on the shelf, and the Laws of the Cauldron (pairs that explode in the wrong order).
    /// Make a new level with Create > Potion Lab > Level and add it to the LevelSession's list.
    /// </summary>
    [CreateAssetMenu(menuName = "Potion Lab/Level")]
    public class LevelData : ScriptableObject
    {
        public string levelName = "New Level";
        [Tooltip("Shown on the level's button, e.g. Tutorial, Easy, Medium, Hard.")]
        public string difficulty = "Easy";
        [TextArea(2, 5)]
        [Tooltip("What the student says when the level starts.")]
        public string intro;
        [Tooltip("Optional: added to the level's button in the menu (a live event shows its last day here).")]
        public string buttonNote;

        [Tooltip("The tutorial: arrows show every step and only the click the recipe needs next works.")]
        public bool guided;

        [Header("Shelf")]
        [Tooltip("The ingredients the player can use. The others stay on the shelf, locked.")]
        public List<IngredientData> shelf = new List<IngredientData>();

        [Header("Laws of the Cauldron")]
        [Tooltip("Pairs that must go in in this order. Adding the First while the Second is already in makes the cauldron explode.")]
        public List<OrderRule> laws = new List<OrderRule>();

        [Header("Recipes, brewed in this order")]
        public List<RecipeData> recipes = new List<RecipeData>();

        public bool HasOnShelf(IngredientData ingredient)
        {
            return ingredient != null && shelf.Contains(ingredient);
        }

        /// <summary>The laws as plain data, for OrderLaws.</summary>
        public List<OrderLaw> CoreLaws()
        {
            var result = new List<OrderLaw>();
            foreach (OrderRule rule in laws)
            {
                if (rule != null) result.Add(rule.ToLaw());
            }
            return result;
        }

        /// <summary>The level as plain data, for LevelChecker.</summary>
        public LevelPlan ToPlan()
        {
            var available = new HashSet<string>();
            var allowed = new Dictionary<string, Prep>();
            foreach (IngredientData ingredient in shelf)
            {
                if (ingredient == null) continue;
                available.Add(ingredient.Id);
                allowed[ingredient.Id] = ingredient.canBe;
            }
            var plans = new List<RecipePlan>();
            foreach (RecipeData recipe in recipes)
            {
                if (recipe != null) plans.Add(recipe.ToPlan());
            }
            return new LevelPlan(levelName, available, allowed, CoreLaws(), plans, guided);
        }

        /// <summary>Every reason this level can't be finished. Empty means it is playable.</summary>
        public List<string> Problems()
        {
            var problems = LevelChecker.Check(ToPlan());
            if (recipes.Contains(null)) problems.Add($"{levelName}: the recipe list has an empty slot.");
            return problems;
        }
    }

    /// <summary>A Law of the Cauldron: the First ingredient must go in before the Second.</summary>
    [Serializable]
    public class OrderRule
    {
        public IngredientData first;
        public IngredientData second;

        public OrderLaw ToLaw()
        {
            return new OrderLaw(first != null ? first.Id : null, second != null ? second.Id : null);
        }

        /// <summary>"Nightbell Leaves before Moonstone"</summary>
        public string Describe()
        {
            string a = first != null ? first.displayName : "?";
            string b = second != null ? second.displayName : "?";
            return $"{a} before {b}";
        }
    }
}
