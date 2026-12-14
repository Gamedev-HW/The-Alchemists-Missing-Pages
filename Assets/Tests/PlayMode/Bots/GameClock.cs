using UnityEngine;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// Runs the game faster than real time without changing how it plays. Every frame moves game time forward by the
    /// same small step (FrameSeconds), however fast the computer draws it: animations, pours and waits all see normal
    /// game seconds, but nothing waits for the real clock. All times the bots report are in game seconds.
    /// </summary>
    public static class GameClock
    {
        /// <summary>Game time per frame. Small enough that a pour stops within 0.01 of the gauge at the normal speed.</summary>
        public const float FrameSeconds = 1f / 30f;

        static bool runInBackgroundBefore;

        public static void FastForward()
        {
            runInBackgroundBefore = Application.runInBackground;
            Application.runInBackground = true;   // keeps playing while you use another window
            Time.timeScale = 1f;
            Time.captureDeltaTime = FrameSeconds;
        }

        public static void Restore()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            Application.runInBackground = runInBackgroundBefore;
        }
    }
}
