using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PotionLab.EditorTools
{
    /// <summary>
    /// The four levels and their recipes. All levels use the same lab; they grow by recipe complexity:
    /// more ingredients on the shelf (2, 4, 8, 12), more Laws of the Cauldron (0, 1, 3, 6) and longer recipes.
    /// Only missing files are created, so levels and recipes you edit in the Inspector are kept.
    /// </summary>
    public static class SampleLevels
    {
        static readonly string[] TutorialShelf = { "silver_dew", "moonstone" };
        static readonly string[] EasyShelf = { "silver_dew", "moonstone", "nightbell", "sun_honey" };
        static readonly string[] MediumShelf = { "silver_dew", "moonstone", "nightbell", "sun_honey", "star_essence", "frost_lily", "glowcap", "ember_root" };
        static readonly string[] HardShelf =
        {
            "star_essence", "silver_dew", "frost_lily", "griffin_feather", "nightbell", "moonstone",
            "amber", "ember_root", "glowcap", "dragon_scale", "bog_berries", "sun_honey"
        };

        // "a>b" = a must go into the cauldron before b
        static readonly string[] EasyLaws = { "nightbell>moonstone" };
        static readonly string[] MediumLaws = { "nightbell>moonstone", "star_essence>ember_root", "frost_lily>glowcap" };
        static readonly string[] HardLaws =
        {
            "nightbell>moonstone", "star_essence>ember_root", "frost_lily>glowcap",
            "dragon_scale>amber", "griffin_feather>star_essence", "bog_berries>sun_honey"
        };

        public static void CreateMissing(string dataFolder, Dictionary<string, IngredientData> ingredients)
        {
            if (ingredients.Count == 0)
            {
                Debug.LogWarning("[Potion Lab] No ingredients yet, so the levels weren't created. Run 'Potion Lab > 1 - Set Up Assets'.");
                return;
            }
            var maker = new Maker(dataFolder + "/Recipes/Levels", ingredients);
            string levels = dataFolder + "/Levels/";

            maker.Level(levels + "0_Tutorial.asset", "The First Spark", "Tutorial", true,
                "My first potion lesson! Follow the arrows - one step of the recipe at a time.",
                TutorialShelf, new string[0],
                maker.Recipe("0_SilverSpark", "Silver Spark", 2, "#CFE3FF",
                    "1. POUR the base liquid up to the silver band on the gauge.\n" +
                    "2. Silver Dew - HEAT it, then send it TO THE POT.\n" +
                    "3. Moonstone - SLICE it, then TO THE POT.\n" +
                    "4. MIX twice.\n" +
                    "5. SERVE.",
                    ("silver_dew", Prep.Heated), ("moonstone", Prep.Sliced)));

            maker.Level(levels + "1_Easy.asset", "The Key That Won't Shine", "Easy", false,
                "New today: the Laws of the Cauldron. They're in the recipe book - put a pair in the wrong order and it explodes!",
                EasyShelf, EasyLaws,
                maker.Recipe("1_KeylightPotion", "Keylight Potion", 2, "#E8D8FF",
                    "1. POUR to the silver band.\n" +
                    "2. Moonstone and Nightbell Leaves, both SLICED. (The corner is torn off just where it said which goes in first.)\n" +
                    "3. A spoon of Sun Honey, just as it is.\n" +
                    "4. MIX twice and SERVE.\n\n" +
                    "The order matters!",
                    ("nightbell", Prep.Sliced), ("moonstone", Prep.Sliced), ("sun_honey", Prep.Raw)),
                maker.Recipe("1_DewdropTonic", "Dewdrop Tonic", 1, "#BFEFFF",
                    "1. POUR to the silver band.\n" +
                    "2. Silver Dew, HEATED.\n" +
                    "3. Nightbell Leaves - ~~~~~~ (a drop of ink hides how).\n" +
                    "4. Moonstone, warmed with a HEAT spell.\n" +
                    "5. MIX just once, then SERVE.\n\n" +
                    "The order matters!",
                    ("silver_dew", Prep.Heated), ("nightbell", Prep.Raw), ("moonstone", Prep.Heated)));

            maker.Level(levels + "2_Medium.asset", "Two Experiments, One Conclusion", "Medium", false,
                "More ingredients, more laws. Where the book is smudged, experiment - the journal remembers every try.",
                MediumShelf, MediumLaws,
                maker.Recipe("2_DeepBlueDye", "Deep Blue Dye", 3, "#2F4FD8",
                    "1. POUR to the silver band.\n" +
                    "2. Star Essence and Ember Root, both HEATED.\n" +
                    "3. Frost Lily, SLICED, and Glowcap Mushrooms, ~~~~~~ (smudged).\n" +
                    "4. MIX three times, then SERVE.\n\n" +
                    "The pairs are written side by side - the Laws of the Cauldron tell which goes first.",
                    ("star_essence", Prep.Heated), ("ember_root", Prep.Heated), ("frost_lily", Prep.Sliced), ("glowcap", Prep.Raw)),
                maker.Recipe("2_FrostlightDraught", "Frostlight Draught", 2, "#9FE8FF",
                    "1. POUR to the silver band.\n" +
                    "2. Frost Lily, SLICED.\n" +
                    "3. Nightbell Leaves (SLICED) and Moonstone (SLICED and HEATED) - mind the Laws!\n" +
                    "4. Glowcap Mushrooms, HEATED.\n" +
                    "5. MIX ~~ times (an ink blot) and SERVE.",
                    ("frost_lily", Prep.Sliced), ("nightbell", Prep.Sliced), ("moonstone", Prep.SlicedHeated), ("glowcap", Prep.Heated)));

            maker.Level(levels + "3_Hard.asset", "The Recipe on the Last Page", "Hard", false,
                "The last torn page: all twelve ingredients and six laws. Plan the order in the book before you pour.",
                HardShelf, HardLaws,
                maker.Recipe("3_LastPageElixir", "Last Page Elixir", 3, "#FFD27A",
                    "1. POUR to the silver band.\n" +
                    "2. Griffin Feather, Star Essence and Ember Root - the Feather SLICED, the Essence HEATED, the Root ~~~~~~~~ (torn).\n" +
                    "3. Then Nightbell Leaves, raw, and a SLICED Moonstone.\n" +
                    "4. MIX three times and SERVE.\n\n" +
                    "Only the Laws of the Cauldron remember the right order.",
                    ("griffin_feather", Prep.Sliced), ("star_essence", Prep.Heated), ("ember_root", Prep.SlicedHeated),
                    ("nightbell", Prep.Raw), ("moonstone", Prep.Sliced)),
                maker.Recipe("3_DragonfireSeal", "Dragonfire Seal", 4, "#FF7A3A",
                    "1. POUR to the silver band.\n" +
                    "2. Bog Berries, HEATED, and Sun Honey as it is.\n" +
                    "3. Dragon Scale, SLICED and HEATED; Amber Resin, HEATED.\n" +
                    "4. Frost Lily, SLICED; Glowcap Mushrooms, HEATED.\n" +
                    "5. MIX four times and SERVE.\n\n" +
                    "Every pair here has a Law - break one and the seal blows up.",
                    ("bog_berries", Prep.Heated), ("sun_honey", Prep.Raw), ("dragon_scale", Prep.SlicedHeated),
                    ("amber", Prep.Heated), ("frost_lily", Prep.Sliced), ("glowcap", Prep.Heated)));

            AssetDatabase.SaveAssets();
        }

        /// <summary>Creates recipe and level assets that don't exist yet; existing ones are loaded and left as they are.</summary>
        class Maker
        {
            readonly string recipeFolder;
            readonly Dictionary<string, IngredientData> ingredients;

            public Maker(string recipeFolder, Dictionary<string, IngredientData> ingredients)
            {
                this.recipeFolder = recipeFolder;
                this.ingredients = ingredients;
            }

            public RecipeData Recipe(string file, string potionName, int mixTimes, string color, string bookText,
                params (string id, Prep prep)[] steps)
            {
                var recipe = AssetFiles.LoadOrCreate<RecipeData>(recipeFolder + "/" + file + ".asset", out bool created);
                if (!created) return recipe;
                recipe.potionName = potionName;
                recipe.bookText = bookText;
                recipe.mixTimes = mixTimes;
                recipe.orderMatters = true;
                if (ColorUtility.TryParseHtmlString(color, out Color potionColor)) recipe.potionColor = potionColor;
                recipe.steps = new List<RecipeStep>();
                foreach ((string id, Prep prep) in steps) recipe.steps.Add(new RecipeStep { ingredient = Find(id), prep = prep });
                EditorUtility.SetDirty(recipe);
                return recipe;
            }

            public void Level(string path, string levelName, string difficulty, bool guided, string intro,
                string[] shelf, string[] laws, params RecipeData[] recipes)
            {
                var level = AssetFiles.LoadOrCreate<LevelData>(path, out bool created);
                if (!created) return;
                level.levelName = levelName;
                level.difficulty = difficulty;
                level.guided = guided;
                level.intro = intro;
                level.shelf = new List<IngredientData>();
                foreach (string id in shelf) level.shelf.Add(Find(id));
                level.laws = new List<OrderRule>();
                foreach (string law in laws)
                {
                    string[] pair = law.Split('>');
                    level.laws.Add(new OrderRule { first = Find(pair[0]), second = Find(pair[1]) });
                }
                level.recipes = new List<RecipeData>(recipes);
                EditorUtility.SetDirty(level);
            }

            IngredientData Find(string id)
            {
                if (ingredients.TryGetValue(id, out IngredientData ingredient)) return ingredient;
                Debug.LogWarning("[Potion Lab] Unknown ingredient '" + id + "' in the sample levels.");
                return null;
            }
        }
    }
}
