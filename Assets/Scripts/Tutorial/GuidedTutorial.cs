using System.Collections.Generic;
using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// The forced tutorial. On a guided level it turns the level's first recipe into steps (TutorialPlanner), points
    /// the arrow at the one thing to click for the current step, and locks every other click through the ClickGate.
    /// Each frame it reads the lab into a BrewSnapshot and lets TutorialProgress decide which step the player is on, so
    /// the tutorial follows what really happened (an ingredient put back with Esc sends it back to picking it up).
    /// Changing the tutorial level's recipe asset changes the whole tutorial, with no code.
    /// </summary>
    public class GuidedTutorial : MonoBehaviour
    {
        [SerializeField] LevelEvent levelStarted;
        [SerializeField] GameEvent potionBrewed;
        [SerializeField] TextEvent speech;
        [SerializeField] ClickGate gate;
        [SerializeField] GuideArrow arrow;

        [Header("What the tutorial watches")]
        [SerializeField] RecipeBookView book;
        [SerializeField] ActionRunner runner;
        [SerializeField] Workbench workbench;
        [SerializeField] Cauldron cauldron;
        [SerializeField] PourBaseLiquid pour;

        [Header("What the arrow points at")]
        [SerializeField] ClickTarget lectern;
        [SerializeField] RectTransform bookCloseButton;
        [SerializeField] ActionBarView actionBar;
        [SerializeField] Shelf shelf;

        [Header("Steps")]
        [Tooltip("Start by opening and closing the recipe book.")]
        [SerializeField] bool readBookFirst = true;
        [Tooltip("Where the guided pour stops by itself: 0 = bottom of the silver band, 1 = top.")]
        [SerializeField, Range(0f, 1f)] float autoStopInBand = 0.5f;

        [Header("Captions ({0} = the ingredient, {1} = how many to go)")]
        [SerializeField] string openBookCaption = "Open the recipe book";
        [SerializeField] string closeBookCaption = "Close the book";
        [SerializeField] string pourCaption = "POUR the base liquid - it stops at the silver band";
        [SerializeField] string pourAgainCaption = "Not enough yet - POUR again";
        [SerializeField] string pickCaption = "Take the {0}";
        [SerializeField] string sliceCaption = "SLICE the {0}";
        [SerializeField] string heatCaption = "HEAT the {0}";
        [SerializeField] string dropCaption = "Send the {0} TO THE POT";
        [SerializeField] string mixCaption = "MIX the potion ({1} to go)";
        [SerializeField] string serveCaption = "SERVE the potion";

        [Header("The student")]
        [SerializeField] string followArrowMessage = "Follow the arrow - in this lesson only that works.";
        [SerializeField] float secondsBetweenReminders = 3f;
        [SerializeField] string doneMessage = "You've got it! Next level: the Laws of the Cauldron - mix up their order and... BOOM.";

        readonly List<string> inPot = new List<string>();
        TutorialProgress progress;
        RecipeData recipe;
        int brewed;
        int shownStep = -1;
        string shownCaption;
        float nextReminder;

        public bool IsRunning => progress != null;

        void OnEnable()
        {
            levelStarted.Raised += OnLevelStarted;
            potionBrewed.Raised += OnPotionBrewed;
            gate.Refused += OnRefused;
        }

        void OnDisable()
        {
            levelStarted.Raised -= OnLevelStarted;
            potionBrewed.Raised -= OnPotionBrewed;
            gate.Refused -= OnRefused;
            Stop();
        }

        void OnLevelStarted(LevelData level)
        {
            Stop();
            if (!level.guided || level.recipes.Count == 0 || level.recipes[0] == null) return;

            recipe = level.recipes[0];
            progress = new TutorialProgress(TutorialPlanner.Plan(recipe.steps.ToSteps(), recipe.mixTimes, readBookFirst));
            brewed = 0;
            pour.SetAutoStop(Mathf.Lerp(recipe.pourMin, recipe.pourMax, autoStopInBand));
            gate.Lock(progress.Allows);
        }

        void Stop()
        {
            if (progress == null) return;
            progress = null;
            shownStep = -1;
            shownCaption = null;
            // the checks matter when the scene closes and these may already be destroyed
            if (gate != null) gate.Unlock();
            if (arrow != null) arrow.Hide();
            if (pour != null) pour.SetAutoStop(null);
        }

        void OnPotionBrewed()
        {
            if (IsRunning) brewed++;
        }

        void OnRefused(PlayerClick click)
        {
            if (!IsRunning) return;
            arrow.Nudge();
            if (Time.time < nextReminder) return;
            speech.Raise(followArrowMessage);
            nextReminder = Time.time + secondsBetweenReminders;
        }

        void Update()
        {
            if (!IsRunning) return;
            BrewSnapshot lab = Snapshot();
            if (progress.Update(lab)) gate.Refresh();
            if (progress.IsFinished)
            {
                Stop();
                speech.Raise(doneMessage);
                return;
            }
            Show(progress.Current, lab);
        }

        BrewSnapshot Snapshot()
        {
            inPot.Clear();
            foreach (RecipeStep step in cauldron.Ingredients)
            {
                if (step.ingredient != null) inPot.Add(step.ingredient.Id);
            }
            HeldIngredient held = workbench.Held;
            return new BrewSnapshot
            {
                BookOpen = book.IsOpen,
                Busy = runner.IsBusy,
                Pouring = pour.IsPouring,
                Level = cauldron.Level,
                PourMin = recipe.pourMin,
                HeldId = held != null ? held.Data.Id : null,
                HeldPrep = held != null ? held.Prep : Prep.Raw,
                InPot = inPot,
                Mixes = cauldron.MixCount,
                Brewed = brewed
            };
        }

        /// <summary>Points at the step's target (every frame: a bar button can move to another slot) and updates the caption.</summary>
        void Show(GuideStep step, BrewSnapshot lab)
        {
            PointAt(step);
            if (progress.Index == shownStep && !CaptionChanges(step)) return;
            string text = Caption(step, lab);
            shownStep = progress.Index;
            if (text == shownCaption) return;
            shownCaption = text;
            arrow.SetCaption(text);
        }

        /// <summary>Captions with a count or the pour level in them are rebuilt every frame; the others only once.</summary>
        static bool CaptionChanges(GuideStep step)
        {
            return step.Kind == GuideKind.Mix || step.Kind == GuideKind.Pour;
        }

        void PointAt(GuideStep step)
        {
            switch (step.Kind)
            {
                case GuideKind.OpenBook:
                    arrow.PointAt(lectern.GetComponent<Collider2D>());
                    break;
                case GuideKind.CloseBook:
                    arrow.PointAt(bookCloseButton);
                    break;
                case GuideKind.PickIngredient:
                    ShelfItem item = shelf.Find(step.IngredientId);
                    arrow.PointAt(item != null ? item.GetComponent<Collider2D>() : null);
                    break;
                default:
                    BrewActionId? button = step.Button;
                    if (button.HasValue) arrow.PointAt(actionBar.ButtonFor(button.Value), actionBar.LabelFor(button.Value));
                    else arrow.Hide();
                    break;
            }
        }

        string Caption(GuideStep step, BrewSnapshot lab)
        {
            switch (step.Kind)
            {
                case GuideKind.OpenBook: return openBookCaption;
                case GuideKind.CloseBook: return closeBookCaption;
                case GuideKind.Pour: return lab.Level > 0.01f && !lab.Busy ? pourAgainCaption : pourCaption;
                case GuideKind.PickIngredient: return string.Format(pickCaption, step.IngredientName);
                case GuideKind.Spell: return string.Format(step.Spell == Prep.Heated ? heatCaption : sliceCaption, step.IngredientName);
                case GuideKind.DropInPot: return string.Format(dropCaption, step.IngredientName);
                case GuideKind.Mix: return string.Format(mixCaption, "", Mathf.Max(0, step.Count - lab.Mixes));
                case GuideKind.Serve: return serveCaption;
                default: return "";
            }
        }
    }
}