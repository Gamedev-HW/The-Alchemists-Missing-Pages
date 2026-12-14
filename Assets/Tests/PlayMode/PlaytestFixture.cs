using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// What every playtest shares: it loads the real game scene (PotionLab, from the build settings), runs it in
    /// fast-forward, and gives the test the bots' eyes (Lab), hands (BotHands) and the event recorder.
    /// Each run starts from a freshly loaded scene - a new player opening the game - so runs can't affect each other.
    /// Afterwards it puts the clock back and removes the level-menu ticks the bots earned.
    /// </summary>
    public abstract class PlaytestFixture
    {
        protected const string SceneName = "PotionLab";
        /// <summary>A generous NUnit timeout (real milliseconds) for the long playtests.</summary>
        protected const int OneHour = 60 * 60 * 1000;
        /// <summary>The key LevelProgress keeps its ticks under (PlayerPrefs), so the bots' wins can be removed.</summary>
        const string TickKeyPrefix = "PotionLab.Completed.";

        protected Lab lab;
        protected BotHands hands;
        protected PlaytestRecorder recorder;

        readonly Dictionary<string, bool> ticksBefore = new Dictionary<string, bool>();

        [UnitySetUp]
        public IEnumerator SetUpGame()
        {
            GameClock.FastForward();
            yield return LoadGame();
            ticksBefore.Clear();
            foreach (LevelData level in lab.Session.Levels)
            {
                if (level != null) ticksBefore[level.name] = LevelProgress.IsCompleted(level);
            }
        }

        [UnityTearDown]
        public IEnumerator TearDownGame()
        {
            recorder?.Dispose();
            recorder = null;
            foreach (KeyValuePair<string, bool> tick in ticksBefore)
            {
                if (!tick.Value) PlayerPrefs.DeleteKey(TickKeyPrefix + tick.Key);
            }
            PlayerPrefs.Save();
            GameClock.Restore();
            yield return null;
        }

        /// <summary>Loads a fresh copy of the game, as a new player opens it (the level menu is showing).</summary>
        protected IEnumerator LoadGame()
        {
            recorder?.Dispose();
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;   // Start() runs: the level menu opens
            lab = new Lab();
            hands = new BotHands(lab);
            recorder = new PlaytestRecorder(lab);
        }

        /// <summary>A fresh game with the level of this difficulty picked in the menu.</summary>
        protected IEnumerator StartFresh(string difficulty)
        {
            yield return LoadGame();
            yield return StartLevel(lab.LevelOf(difficulty));
        }

        /// <summary>Picks the level in the menu (also how to restart it: the lab is cleared) and resets the counters.</summary>
        protected IEnumerator StartLevel(LevelData level)
        {
            recorder.Reset();
            hands.ResetCount();
            Assert.IsTrue(hands.StartLevel(level), $"Couldn't start '{level.levelName}': an action is still playing.");
            yield return null;
        }
    }
}
