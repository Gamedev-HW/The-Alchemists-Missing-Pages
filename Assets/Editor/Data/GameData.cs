using System.Collections.Generic;
using UnityEngine;

namespace PotionLab.EditorTools
{
    /// <summary>Every data asset the scene needs, gathered in one place while the scene is built.</summary>
    public class GameData
    {
        public AnimLibrary library;
        public readonly Dictionary<string, IngredientData> ingredients = new Dictionary<string, IngredientData>();
        public RecipeData[] recipes;
        /// <summary>Every level, in file-name order (0_Tutorial, 1_Easy...).</summary>
        public LevelData[] levels;
        public SpellData slice;
        public SpellData heat;

        // events
        public BrewActionEvent buttonPressed;
        public ShelfItemEvent shelfItemClicked;
        public GameEvent cauldronClicked;
        public GameEvent recipeBookToggled;
        public GameEvent potionBrewed;
        public GameEvent potionFailed;
        public TextEvent speech;
        public TextEvent journal;

        // levels
        public LevelEvent levelStarted;
        public LevelEvent levelCompleted;
        public GameEvent cauldronExploded;

        // live ops
        public LiveConfigEvent configLoaded;
        public ColorEvent roomMood;
        public TextAsset builtInLiveConfig;

        public bool HasAnimations => library != null && library.clips.Count > 0;
    }
}
