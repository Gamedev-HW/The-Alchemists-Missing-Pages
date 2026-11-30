using UnityEngine;

namespace PotionLab
{
    /// <summary>A level started or was completed. Listeners set themselves up for it (the shelf, the laws, the tutorial...).</summary>
    [CreateAssetMenu(menuName = "Potion Lab/Events/Level Event")]
    public class LevelEvent : EventChannel<LevelData>
    {
    }
}
