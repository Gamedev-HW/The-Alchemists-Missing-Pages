using System.Collections.Generic;
using System.Threading.Tasks;
using PotionLab;                    // LevelEvent, GameEvent, LevelData, LevelProgress
using Unity.Services.CloudSave;
using Unity.Services.Core;          // RequestFailedException
using UnityEngine;

/// <summary>
/// The player's data in the cloud, under three keys:
/// - "completedLevels": the names of the levels they finished. LoadAsync rewrites the level-menu ticks from it.
/// - "levelStats": how each level went for them (starts, wrong potions, explosions, time), so the team can compare
///   new players with themselves in the Unity Dashboard (Player Management > a player > State).
/// - "username": the name they signed in with, so the Dashboard shows whose data it is.
/// Saved at checkpoints: when a level starts (so a level left halfway still counts) and when a level is completed.
/// It lives in the Login scene and survives the move to the game scene (DontDestroyOnLoad), so the generated
/// PotionLab scene needs no changes: the game raises its events as always and doesn't know this listens.
/// </summary>
public class CloudProgress : MonoBehaviour
{
    const string CompletedKey = "completedLevels";
    const string StatsKey = "levelStats";
    const string UsernameKey = "username";

    [Header("Events (Assets/Data/Events)")]
    [SerializeField] LevelEvent levelStarted;      // Level Started
    [SerializeField] LevelEvent levelCompleted;    // Level Completed
    [SerializeField] GameEvent potionFailed;       // Potion Failed
    [SerializeField] GameEvent cauldronExploded;   // Cauldron Exploded

    [Tooltip("The four levels in Assets/Data/Levels.")]
    [SerializeField] List<LevelData> levels;

    readonly List<string> completed = new List<string>();
    Dictionary<string, LevelStats> stats = new Dictionary<string, LevelStats>();

    LevelStats current;    // the level being played now, or null between levels
    float clockStart;      // when the current level's clock last started (Time.unscaledTime)

    void Awake()
    {
        DontDestroyOnLoad(gameObject);   // stays alive when the game scene loads
    }

    void OnEnable()
    {
        levelStarted.Raised += OnLevelStarted;
        levelCompleted.Raised += OnLevelCompleted;
        potionFailed.Raised += OnPotionFailed;
        cauldronExploded.Raised += OnCauldronExploded;
    }

    void OnDisable()
    {
        levelStarted.Raised -= OnLevelStarted;
        levelCompleted.Raised -= OnLevelCompleted;
        potionFailed.Raised -= OnPotionFailed;
        cauldronExploded.Raised -= OnCauldronExploded;
    }

    /// <summary>
    /// Called by LoginScreen after the sign-in: reads the player's data, makes this device's ticks match it,
    /// and saves the username next to the data.
    /// </summary>
    public async Task LoadAsync(string username)
    {
        var keys = new HashSet<string> { CompletedKey, StatsKey };
        var data = await CloudSaveService.Instance.Data.Player.LoadAsync(keys);

        completed.Clear();
        if (data.TryGetValue(CompletedKey, out var completedItem))
        {
            completed.AddRange(completedItem.Value.GetAs<List<string>>());
        }
        stats = data.TryGetValue(StatsKey, out var statsItem)
            ? statsItem.Value.GetAs<Dictionary<string, LevelStats>>()
            : new Dictionary<string, LevelStats>();

        foreach (LevelData level in levels)
        {
            if (completed.Contains(level.name)) LevelProgress.MarkCompleted(level);
            else LevelProgress.Forget(level);
        }
        Debug.Log("Loaded from the cloud: " + string.Join(", ", completed));

        await Save(new Dictionary<string, object> { { UsernameKey, username } });
    }

    async void OnLevelStarted(LevelData level)
    {
        StopClock();                       // a level left halfway keeps the time spent in it
        // Multiplayer results are separate from the single-player playtest metrics.
        var session = FindFirstObjectByType<LevelSession>();
        if (session != null && session.IsRaceActive)
        {
            current = null;
            await Save(new Dictionary<string, object> { { StatsKey, stats } });
            return;
        }
        current = StatsOf(level);
        current.starts++;
        clockStart = Time.unscaledTime;
        await Save(new Dictionary<string, object> { { StatsKey, stats } });
    }

    void OnPotionFailed()
    {
        if (current != null) current.failedPotions++;
    }

    void OnCauldronExploded()
    {
        if (current != null) current.explosions++;
    }

    async void OnLevelCompleted(LevelData level)
    {
        StopClock();
        LevelStats s = StatsOf(level);
        s.completions++;
        if (s.completions == 1)
        {
            // How hard the level was the first time: everything it took until the first win.
            s.firstWinSeconds = s.secondsPlayed;
            s.firstWinStarts = s.starts;
            s.firstWinFailedPotions = s.failedPotions;
            s.firstWinExplosions = s.explosions;
        }
        current = null;                    // the clock waits for the next Level Started

        var data = new Dictionary<string, object> { { StatsKey, stats } };
        if (!completed.Contains(level.name))
        {
            completed.Add(level.name);
            data[CompletedKey] = completed;
        }
        await Save(data);
    }

    /// <summary>Adds the time since the clock started to the level being played.</summary>
    void StopClock()
    {
        if (current == null) return;
        float seconds = current.secondsPlayed + (Time.unscaledTime - clockStart);
        current.secondsPlayed = Mathf.Round(seconds * 10f) / 10f;   // one decimal is enough
        clockStart = Time.unscaledTime;
    }

    LevelStats StatsOf(LevelData level)
    {
        if (!stats.TryGetValue(level.name, out LevelStats s))
        {
            s = new LevelStats();
            stats[level.name] = s;
        }
        return s;
    }

    async Task Save(Dictionary<string, object> data)
    {
        try
        {
            await CloudSaveService.Instance.Data.Player.SaveAsync(data);
            Debug.Log("Saved to the cloud: " + string.Join(", ", data.Keys));
        }
        catch (RequestFailedException e)
        {
            Debug.LogWarning("Cloud save failed: " + e.Message);   // the next save sends everything again
        }
    }
}

/// <summary>
/// One level's numbers for one player. Public fields, so Cloud Save stores them as JSON
/// and the Unity Dashboard shows them as they are.
/// </summary>
[System.Serializable]
public class LevelStats
{
    public int starts;            // times the level was started, restarts included
    public int completions;       // times it was finished
    public int failedPotions;     // wrong potions served
    public int explosions;        // cauldron explosions (a Law of the Cauldron broken)
    public float secondsPlayed;   // all the time spent in the level

    // The same numbers at the moment of the first win (all 0 until the level is finished once).
    public float firstWinSeconds;
    public int firstWinStarts;
    public int firstWinFailedPotions;
    public int firstWinExplosions;
}
