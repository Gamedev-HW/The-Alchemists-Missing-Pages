using UnityEngine;

namespace PotionLab
{
    /// <summary>The student's first words when a level starts: the level's intro, or a general hint.</summary>
    public class WelcomeMessage : MonoBehaviour
    {
        [SerializeField] TextEvent speech;
        [SerializeField] LevelEvent levelStarted;
        [Tooltip("Said when the level has no intro of its own.")]
        [SerializeField] string desktopText = "Click the recipe book on the lectern to read the recipe, then start with POUR.";
        [SerializeField] string mobileText = "Tap the recipe book on the lectern to read the recipe, then start with POUR.";

        void OnEnable()
        {
            levelStarted.Raised += Greet;
        }

        void OnDisable()
        {
            levelStarted.Raised -= Greet;
        }

        void Greet(LevelData level)
        {
            bool mobile = Application.isMobilePlatform;
            if (string.IsNullOrEmpty(level.intro)) speech.Raise(mobile ? mobileText : desktopText);
            else speech.Raise(mobile ? level.intro.Replace("Click", "Tap").Replace("click", "tap") : level.intro);
        }
    }
}
