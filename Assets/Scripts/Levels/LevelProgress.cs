using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// Remembers which levels the player has finished, on this device (PlayerPrefs), so the level menu can tick them.
    /// Every level can be played at any time; finishing one only adds the tick.
    /// Static because PlayerPrefs is global anyway; it keeps no state of its own.
    /// After a sign-in, CloudProgress rewrites these ticks from the player's cloud save.
    /// </summary>
    public static class LevelProgress
    {
        const string KeyPrefix = "PotionLab.Completed.";

        public static bool IsCompleted(LevelData level)
        {
            return level != null && PlayerPrefs.GetInt(KeyPrefix + level.name, 0) == 1;
        }

        public static void MarkCompleted(LevelData level)
        {
            if (level == null) return;
            PlayerPrefs.SetInt(KeyPrefix + level.name, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Removes the level's tick on this device (another player signed in).</summary>
        public static void Forget(LevelData level)
        {
            if (level == null) return;
            PlayerPrefs.DeleteKey(KeyPrefix + level.name);
            PlayerPrefs.Save();
        }
    }
}
