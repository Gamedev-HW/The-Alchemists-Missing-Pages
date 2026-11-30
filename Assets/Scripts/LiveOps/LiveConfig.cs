using System;
using System.Globalization;
using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// The shape of live-config.json. The game downloads this file when it starts, so editing it on GitHub
    /// changes the game for every player without a new build. Field names must match the JSON keys exactly.
    /// </summary>
    [Serializable]
    public class LiveConfig
    {
        public int version;
        public LiveEvent[] events = new LiveEvent[0];
    }

    /// <summary>
    /// A time-limited event, played as a special level in the level menu: when it runs, what the student says, the
    /// room's colour, the recipe, and the level's shelf and laws.
    /// </summary>
    [Serializable]
    public class LiveEvent
    {
        public string id;
        public string title;
        [Tooltip("UTC, e.g. 2026-12-01T00:00:00Z")]
        public string startUtc;
        public string endUtc;
        public string startMessage;
        public string successMessage;
        [Tooltip("Hex colour that tints the room in the event's level, e.g. #B8C4FF. Empty = no change.")]
        public string roomTint;
        public LiveRecipe recipe;
        [Tooltip("The event level's shelf: ingredient ids. Empty = only the recipe's ingredients.")]
        public string[] shelf = new string[0];
        [Tooltip("The event level's Laws of the Cauldron, e.g. \"nightbell>moonstone\" (nightbell before moonstone).")]
        public string[] laws = new string[0];

        public bool IsActive(DateTime nowUtc)
        {
            return TryParseUtc(startUtc, out DateTime start) && TryParseUtc(endUtc, out DateTime end) && nowUtc >= start && nowUtc < end;
        }

        public static bool TryParseUtc(string text, out DateTime utc)
        {
            return DateTime.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out utc);
        }
    }

    /// <summary>A recipe written in the JSON. Ingredients are named by their id (moonstone, silver_dew...).</summary>
    [Serializable]
    public class LiveRecipe
    {
        public string potionName;
        public string bookText;
        public float pourMin = 0.40f;
        public float pourMax = 0.62f;
        public bool orderMatters = true;
        public int mixTimes = 2;
        public string color = "#FFFFFF";
        public LiveStep[] steps = new LiveStep[0];
    }

    [Serializable]
    public class LiveStep
    {
        public string ingredient;
        [Tooltip("Raw, Sliced, Heated or SlicedHeated")]
        public string prep = "Raw";
    }
}
