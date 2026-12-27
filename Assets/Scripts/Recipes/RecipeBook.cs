using System;
using System.Collections.Generic;
using UnityEngine;

namespace PotionLab
{
    /// <summary>The recipes of the level being played, in order, and which one the player is brewing now.</summary>
    public class RecipeBook : MonoBehaviour
    {
        [Tooltip("Brewed in this order. LevelSession replaces them with the level's recipes when a level starts.")]
        [SerializeField] RecipeData[] recipes = new RecipeData[0];

        int index;

        public event Action Changed;
        /// <summary>Raised once the last recipe of the book has been brewed.</summary>
        public event Action Finished;

        /// <summary>The recipe to brew now, or null when the book is empty or finished.</summary>
        public RecipeData Current => index < recipes.Length ? recipes[index] : null;
        public bool IsFinished => recipes.Length > 0 && index >= recipes.Length;
        public int Number => Mathf.Min(index + 1, recipes.Length);
        public int Count => recipes.Length;
        // Only Advance, called after a successful ServePotion, increments this count.
        public int CompletedCount => index;

        /// <summary>Starts a new book (a level's recipes) from its first recipe.</summary>
        public void Load(IEnumerable<RecipeData> levelRecipes)
        {
            var list = new List<RecipeData>();
            foreach (RecipeData recipe in levelRecipes)
            {
                if (recipe != null) list.Add(recipe);
            }
            recipes = list.ToArray();
            index = 0;
            Changed?.Invoke();
        }

        /// <summary>
        /// Adds a recipe (e.g. a live event's) and makes it the current one. Once it's brewed, the book carries on
        /// with the recipe that was current before.
        /// </summary>
        public void Insert(RecipeData recipe)
        {
            var list = new List<RecipeData>(recipes);
            list.Insert(Mathf.Min(index, list.Count), recipe);
            recipes = list.ToArray();
            Changed?.Invoke();
        }

        /// <summary>Moves on to the next recipe. Returns true (and raises Finished) when that was the last one.</summary>
        public bool Advance()
        {
            if (recipes.Length == 0 || IsFinished) return false;
            index++;
            Changed?.Invoke();
            if (!IsFinished) return false;
            Finished?.Invoke();
            return true;
        }
    }
}
