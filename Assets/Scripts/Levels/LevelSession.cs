using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// Starts and finishes levels. Starting one clears the lab (the held ingredient, the cauldron, the vial), loads its
    /// recipes into the book and raises Level Started, so the shelf, the laws, the tutorial and the book set themselves
    /// up. When the book's last recipe is brewed, the level is marked complete and Level Completed is raised.
    /// </summary>
    public class LevelSession : MonoBehaviour
    {
        [Tooltip("Every level, easiest first. The level menu shows them in this order.")]
        [SerializeField] LevelData[] levels = new LevelData[0];

        [Header("The lab")]
        [SerializeField] RecipeBook recipeBook;
        [SerializeField] Workbench workbench;
        [SerializeField] Cauldron cauldron;
        [SerializeField] PotionVial vial;
        [SerializeField] ActionRunner runner;

        [Header("Events")]
        [SerializeField] LevelEvent levelStarted;
        [SerializeField] LevelEvent levelCompleted;
        [SerializeField] TextEvent journal;
        [Tooltip("{0} = level name, {1} = difficulty.")]
        [SerializeField] string journalLine = "--- {1}: {0} ---";

        public IReadOnlyList<LevelData> Levels => levels;
        public LevelData Current { get; private set; }
        // Multiplayer uses the same lab, but must not unlock or change single-player levels.
        public bool IsRaceActive { get; private set; }

        /// <summary>The live event's special level while an event runs, otherwise null. Set by LiveEventDirector.</summary>
        public LevelData EventLevel { get; private set; }

        /// <summary>Raised when the list of levels changes (a live event's level arrived), so an open menu can refresh.</summary>
        public event System.Action LevelsChanged;

        /// <summary>A level can't start while an action (a pour, a spell...) is still playing.</summary>
        public bool CanStart => !runner.IsBusy;

        public void SetEventLevel(LevelData level)
        {
            EventLevel = level;
            LevelsChanged?.Invoke();
        }

        /// <summary>The level after the current one, or null after the last (and after the event's level).</summary>
        public LevelData Next
        {
            get
            {
                int index = System.Array.IndexOf(levels, Current);
                return index >= 0 && index + 1 < levels.Length ? levels[index + 1] : null;
            }
        }

        void OnEnable()
        {
            recipeBook.Finished += OnBookFinished;
        }

        void OnDisable()
        {
            recipeBook.Finished -= OnBookFinished;
        }

        /// <summary>Starts (or restarts) a level. Returns false while an action is still playing.</summary>
        public bool Begin(LevelData level)
        {
            if (IsRaceActive) return false;
            return BeginInternal(level);
        }

        // Only the race controller calls this, after both players have joined the room.
        public bool BeginRace(LevelData level)
        {
            if (IsRaceActive || level == null || !CanStart) return false;
            IsRaceActive = true;
            return BeginInternal(level);
        }

        // Discard the race lab after the current animation has safely ended.
        public bool EndRace()
        {
            if (!IsRaceActive) return true;
            if (!CanStart) return false;
            StopAllCoroutines();
            ClearLab();
            Current = null;
            recipeBook.Load(System.Array.Empty<RecipeData>());
            IsRaceActive = false;
            return true;
        }

        bool BeginInternal(LevelData level)
        {
            if (level == null || !CanStart) return false;
            StopAllCoroutines();
            ClearLab();
            Current = level;
            recipeBook.Load(level.recipes);
            journal.Raise(string.Format(journalLine, level.levelName, level.difficulty));
            levelStarted.Raise(level);
            return true;
        }

        void ClearLab()
        {
            HeldIngredient held = workbench.Release();
            if (held != null) Destroy(held.gameObject);
            cauldron.Empty();
            vial.Clear();
        }

        void OnBookFinished()
        {
            // The Fusion race state declares the winner, not the solo completion panel.
            if (Current != null && !IsRaceActive) StartCoroutine(Complete(Current));
        }

        /// <summary>Waits for SERVE's celebration to end, so the level complete panel doesn't cut it short.</summary>
        IEnumerator Complete(LevelData level)
        {
            while (runner.IsBusy) yield return null;
            LevelProgress.MarkCompleted(level);
            levelCompleted.Raise(level);
        }
    }
}
