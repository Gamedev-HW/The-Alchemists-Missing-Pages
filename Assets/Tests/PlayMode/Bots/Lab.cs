using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// The bots' eyes: the parts of the loaded scene a player can see - the level being played, the recipe book, the
    /// cauldron and its gauge, what is held, the shelf, the action bar. Bots only read from here; they act only through
    /// BotHands, like a player who can look at everything but can only click.
    /// The game doesn't know this class: it finds the game's components, never the other way round.
    /// </summary>
    public class Lab
    {
        public LevelSession Session { get; }
        public RecipeBook Book { get; }
        public RecipeBookView BookView { get; }
        public LevelMenuView Menu { get; }
        public Cauldron Cauldron { get; }
        public Workbench Workbench { get; }
        public ActionRunner Runner { get; }
        public PourBaseLiquid Pour { get; }
        public ActionBarView Bar { get; }
        public ClickGate Gate { get; }
        public Shelf Shelf { get; }
        public ClickTarget Lectern { get; }
        public ClickTarget CauldronTarget { get; }

        public Lab()
        {
            Session = Find<LevelSession>();
            Book = Find<RecipeBook>();
            BookView = Find<RecipeBookView>();
            Menu = Find<LevelMenuView>();
            Cauldron = Find<Cauldron>();
            Workbench = Find<Workbench>();
            Runner = Find<ActionRunner>();
            Pour = Find<PourBaseLiquid>();
            Bar = Find<ActionBarView>();
            Gate = Find<ClickGate>();
            Shelf = Find<Shelf>();

            foreach (ClickTarget target in Object.FindObjectsByType<ClickTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (target.Click.Kind == ClickKind.Lectern) Lectern = target;
                else if (target.Click.Kind == ClickKind.Cauldron) CauldronTarget = target;
            }
            Assert.IsNotNull(Lectern, "The scene has no lectern to click (a ClickTarget of kind Lectern).");
            Assert.IsNotNull(CauldronTarget, "The scene has no clickable cauldron (a ClickTarget of kind Cauldron).");
        }

        /// <summary>The level being played, or null before one starts.</summary>
        public LevelData Level => Session.Current;

        /// <summary>The level whose difficulty is this ("Tutorial", "Easy", "Medium", "Hard").</summary>
        public LevelData LevelOf(string difficulty)
        {
            foreach (LevelData level in Session.Levels)
            {
                if (level != null && level.difficulty == difficulty) return level;
            }
            Assert.Fail($"No level with difficulty '{difficulty}' in the LevelSession's list.");
            return null;
        }

        /// <summary>Every ingredient on the shelf, locked or not.</summary>
        public ShelfItem[] ShelfItems => Shelf.GetComponentsInChildren<ShelfItem>(true);

        /// <summary>The ingredients the current level unlocked: the only ones a player can click.</summary>
        public List<ShelfItem> AvailableShelfItems()
        {
            var available = new List<ShelfItem>();
            foreach (ShelfItem item in ShelfItems)
            {
                if (item.IsAvailable && item.gameObject.activeInHierarchy) available.Add(item);
            }
            return available;
        }

        static T Find<T>() where T : Object
        {
            T found = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            Assert.IsNotNull(found, $"The scene has no {typeof(T).Name}. Rebuild it with 'Potion Lab > 2 - Build the Level Scene'.");
            return found;
        }
    }
}
