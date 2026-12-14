using System;
using NUnit.Framework;
using UnityEngine;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// Measures a play session by listening to the game's own events - the same event assets the game's components
    /// raise and hear (Data/Events). The game raises them as always and never knows the recorder is listening: the link
    /// goes one way only, from the tests to the game.
    /// Counts are kept per level run: Reset() before each run.
    /// </summary>
    public class PlaytestRecorder : IDisposable
    {
        readonly LevelEvent levelStarted;
        readonly LevelEvent levelCompleted;
        readonly GameEvent potionBrewed;
        readonly GameEvent potionFailed;
        readonly GameEvent cauldronExploded;
        readonly BrewActionEvent buttonPressed;
        readonly TextEvent studentSays;
        readonly ClickGate gate;

        public PlaytestRecorder(Lab lab)
        {
            levelStarted = FindEvent<LevelEvent>("Level Started");
            levelCompleted = FindEvent<LevelEvent>("Level Completed");
            potionBrewed = FindEvent<GameEvent>("Potion Brewed");
            potionFailed = FindEvent<GameEvent>("Potion Failed");
            cauldronExploded = FindEvent<GameEvent>("Cauldron Exploded");
            buttonPressed = FindEvent<BrewActionEvent>("Button Pressed");
            studentSays = FindEvent<TextEvent>("Student Says");
            gate = lab.Gate;

            levelStarted.Raised += OnLevelStarted;
            levelCompleted.Raised += OnLevelCompleted;
            potionBrewed.Raised += OnPotionBrewed;
            potionFailed.Raised += OnPotionFailed;
            cauldronExploded.Raised += OnCauldronExploded;
            buttonPressed.Raised += OnButtonPressed;
            studentSays.Raised += OnStudentSays;
            gate.Refused += OnClickRefused;
        }

        /// <summary>Potions served right (Potion Brewed).</summary>
        public int Brewed { get; private set; }
        /// <summary>Every failure: a bad potion served, or an explosion (both raise Potion Failed).</summary>
        public int Failed { get; private set; }
        public int Explosions { get; private set; }
        /// <summary>Potions served wrong (they fizzle): the failures that weren't explosions.</summary>
        public int Fizzles => Failed - Explosions;
        /// <summary>Bar buttons that really went through (Button Pressed is raised only for allowed presses).</summary>
        public int ButtonPresses { get; private set; }
        /// <summary>Clicks the forced tutorial refused.</summary>
        public int RefusedClicks { get; private set; }
        /// <summary>The student's last sentence (Student Says), e.g. what an explosion was about.</summary>
        public string LastSpeech { get; private set; } = "";

        public bool LevelCompleted { get; private set; }
        /// <summary>Game time (Time.time) when the level started and when it was completed.</summary>
        public float StartTime { get; private set; }
        public float CompleteTime { get; private set; }
        /// <summary>Game seconds from the level's start to its end (or to now, if it isn't over).</summary>
        public float LevelSeconds => (LevelCompleted ? CompleteTime : Time.time) - StartTime;

        public void Reset()
        {
            Brewed = 0;
            Failed = 0;
            Explosions = 0;
            ButtonPresses = 0;
            RefusedClicks = 0;
            LastSpeech = "";
            LevelCompleted = false;
            StartTime = Time.time;
            CompleteTime = 0f;
        }

        public void Dispose()
        {
            // the event assets outlive the scene, so the recorder must stop listening when the test ends
            levelStarted.Raised -= OnLevelStarted;
            levelCompleted.Raised -= OnLevelCompleted;
            potionBrewed.Raised -= OnPotionBrewed;
            potionFailed.Raised -= OnPotionFailed;
            cauldronExploded.Raised -= OnCauldronExploded;
            buttonPressed.Raised -= OnButtonPressed;
            studentSays.Raised -= OnStudentSays;
            if (gate != null) gate.Refused -= OnClickRefused;
        }

        void OnLevelStarted(LevelData level)
        {
            LevelCompleted = false;
            StartTime = Time.time;
        }

        void OnLevelCompleted(LevelData level)
        {
            LevelCompleted = true;
            CompleteTime = Time.time;
        }

        void OnPotionBrewed() => Brewed++;
        void OnPotionFailed() => Failed++;
        void OnCauldronExploded() => Explosions++;
        void OnButtonPressed(BrewActionId action) => ButtonPresses++;
        void OnClickRefused(PlayerClick click) => RefusedClicks++;
        void OnStudentSays(string line) => LastSpeech = line ?? "";

        /// <summary>
        /// The event asset with this name, as the loaded scene uses it. Assets referenced by the scene are in memory,
        /// so they can be found by type and name without any link from the game to the tests.
        /// </summary>
        static T FindEvent<T>(string assetName) where T : ScriptableObject
        {
            foreach (T found in Resources.FindObjectsOfTypeAll<T>())
            {
                if (found.name == assetName) return found;
            }
            Assert.Fail($"The event asset '{assetName}' ({typeof(T).Name}) isn't loaded. Run 'Potion Lab > 1 - Set Up Assets' and rebuild the scene.");
            return null;
        }
    }
}
