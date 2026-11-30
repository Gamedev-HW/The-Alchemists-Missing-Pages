using System;
using System.Globalization;
using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// Runs the live event that is on today (if any) as a special level: builds it from the live config (its recipe,
    /// its shelf, its laws) and puts it in the level menu through LevelSession. While that level is played the room
    /// takes the event's colour, and brewing its potion gets the event's success line. Everything about the event comes
    /// from the live config, so a new event needs no new code.
    /// </summary>
    public class LiveEventDirector : MonoBehaviour
    {
        [SerializeField] LiveConfigEvent configLoaded;
        [SerializeField] LevelEvent levelStarted;
        [SerializeField] LevelSession session;
        [Tooltip("Every ingredient, so the config can name them by id.")]
        [SerializeField] IngredientData[] ingredients = new IngredientData[0];

        [Header("The event's level")]
        [Tooltip("Shown on its button before the event's title.")]
        [SerializeField] string difficulty = "Live Event";
        [Tooltip("Added to its button; {0} = the last day of the event.")]
        [SerializeField] string lastDayFormat = "until {0:d MMM}";
        [Tooltip("The room's colour in every other level.")]
        [SerializeField] Color normalRoom = Color.white;

        [Header("Events")]
        [SerializeField] TextEvent speech;
        [SerializeField] TextEvent journal;
        [SerializeField] GameEvent potionBrewed;
        [SerializeField] ColorEvent roomMood;

        [Header("Testing")]
        [Tooltip("Pretend today is this date (UTC), e.g. 2026-12-21, to try an event before it starts. Empty = really today.")]
        [SerializeField] string pretendDate = "";

        LiveEvent running;
        LevelData eventLevel;
        bool roomTinted;

        void OnEnable()
        {
            configLoaded.Raised += OnConfigLoaded;
            potionBrewed.Raised += OnPotionBrewed;
            levelStarted.Raised += OnLevelStarted;
        }

        void OnDisable()
        {
            configLoaded.Raised -= OnConfigLoaded;
            potionBrewed.Raised -= OnPotionBrewed;
            levelStarted.Raised -= OnLevelStarted;
        }

        void OnConfigLoaded(LiveConfig config)
        {
            running = FindRunningEvent(config, Today());
            if (running == null) return;

            eventLevel = LiveLevelFactory.Create(running, ingredients, difficulty, LastDay(running), out string problem);
            if (eventLevel == null)
            {
                Debug.LogWarning($"[Potion Lab] Live event '{running.id}' has no level: {problem}.");
                return;
            }
            session.SetEventLevel(eventLevel);
            journal.Raise($"LIVE EVENT: {running.title} - a special level is open in the level menu");
        }

        /// <summary>The room takes the event's colour in the event's level, and its normal colour everywhere else.</summary>
        void OnLevelStarted(LevelData level)
        {
            bool isEventLevel = eventLevel != null && level == eventLevel;
            if (isEventLevel && !string.IsNullOrEmpty(running.roomTint) && ColorUtility.TryParseHtmlString(running.roomTint, out Color tint))
            {
                roomMood.Raise(tint);
                roomTinted = true;
            }
            else if (!isEventLevel && roomTinted)
            {
                roomMood.Raise(normalRoom);
                roomTinted = false;
            }
        }

        void OnPotionBrewed()
        {
            bool inEventLevel = eventLevel != null && session.Current == eventLevel;
            if (inEventLevel && !string.IsNullOrEmpty(running.successMessage)) speech.Raise(running.successMessage);
        }

        /// <summary>"until 14 Jan" - the end time is exclusive, so the last day is the one before it.</summary>
        string LastDay(LiveEvent liveEvent)
        {
            if (!LiveEvent.TryParseUtc(liveEvent.endUtc, out DateTime end)) return "";
            return string.Format(CultureInfo.InvariantCulture, lastDayFormat, end.AddSeconds(-1));
        }

        DateTime Today()
        {
            return LiveEvent.TryParseUtc(pretendDate, out DateTime pretend) ? pretend : DateTime.UtcNow;
        }

        /// <summary>The first event in the list whose dates include 'now'.</summary>
        static LiveEvent FindRunningEvent(LiveConfig config, DateTime now)
        {
            if (config.events == null) return null;
            foreach (LiveEvent liveEvent in config.events)
            {
                if (liveEvent != null && liveEvent.IsActive(now)) return liveEvent;
            }
            return null;
        }
    }
}
