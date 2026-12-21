using System.Collections.Generic;
using System.Threading.Tasks;
using PotionLab;                    // LevelEvent, LevelData, LevelProgress
using Unity.Services.CloudSave;
using Unity.Services.Core;          // RequestFailedException
using UnityEngine;

/// <summary>
/// The player's progress in the cloud: the names of the levels they finished, under one key.
/// - LoadAsync (called by LoginScreen after the sign-in) reads the list and rewrites the level-menu ticks on this device.
/// - Every Level Completed event adds the level and saves the whole list again.
/// It lives in the Login scene and survives the move to the game scene (DontDestroyOnLoad), so the generated
/// PotionLab scene needs no changes: the game raises Level Completed as always and doesn't know this listens.
/// </summary>
public class CloudProgress : MonoBehaviour
{
    const string Key = "completedLevels";

    [SerializeField] LevelEvent levelCompleted;   // Assets/Data/Events/Level Completed
    [SerializeField] List<LevelData> levels;      // the four levels in Assets/Data/Levels

    readonly List<string> completed = new List<string>();

    void Awake()
    {
        DontDestroyOnLoad(gameObject);   // stays alive when the game scene loads
    }

    void OnEnable()
    {
        levelCompleted.Raised += OnLevelCompleted;
    }

    void OnDisable()
    {
        levelCompleted.Raised -= OnLevelCompleted;
    }

    /// <summary>Reads the player's list from the cloud and makes this device's ticks match it.</summary>
    public async Task LoadAsync()
    {
        completed.Clear();
        var data = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { Key });
        if (data.TryGetValue(Key, out var item))
        {
            completed.AddRange(item.Value.GetAs<List<string>>());
        }

        foreach (LevelData level in levels)
        {
            if (completed.Contains(level.name)) LevelProgress.MarkCompleted(level);
            else LevelProgress.Forget(level);
        }
        Debug.Log("Loaded from the cloud: " + string.Join(", ", completed));
    }

    async void OnLevelCompleted(LevelData level)
    {
        if (completed.Contains(level.name)) return;   // already saved
        completed.Add(level.name);
        try
        {
            var data = new Dictionary<string, object> { { Key, completed } };
            await CloudSaveService.Instance.Data.Player.SaveAsync(data);
            Debug.Log("Saved to the cloud: " + string.Join(", ", completed));
        }
        catch (RequestFailedException e)
        {
            Debug.LogWarning("Cloud save failed: " + e.Message);   // the next save sends the whole list again
        }
    }
}
