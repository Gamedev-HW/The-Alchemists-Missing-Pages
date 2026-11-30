using System;
using UnityEngine;
using UnityEngine.UI;

namespace PotionLab
{
    /// <summary>
    /// One level in the level menu: its name and difficulty, what it brings (ingredients, laws, recipes), an optional
    /// note (a live event's last day) and a tick once it's done. It can also show a greyed-out placeholder (no live event).
    /// </summary>
    public class LevelButtonView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Text title;
        [SerializeField] Text details;
        [SerializeField] Image completedTick;
        [Tooltip("{0} = difficulty, {1} = level name.")]
        [SerializeField] string titleFormat = "{0}:  {1}";
        [SerializeField] string guidedDetails = "Guided - the arrows show every step";

        LevelData level;

        public event Action<LevelData> Picked;

        void Awake()
        {
            button.onClick.AddListener(() =>
            {
                if (level != null) Picked?.Invoke(level);
            });
        }

        public void Show(LevelData shown)
        {
            level = shown;
            gameObject.SetActive(shown != null);
            if (shown == null) return;
            button.interactable = true;
            title.text = string.Format(titleFormat, shown.difficulty, shown.levelName);
            details.text = shown.guided ? guidedDetails : Details(shown);
            completedTick.enabled = LevelProgress.IsCompleted(shown);
        }

        /// <summary>A button that can't be pressed, e.g. the live event slot when no event is running.</summary>
        public void ShowPlaceholder(string titleText, string detailsText)
        {
            level = null;
            gameObject.SetActive(true);
            button.interactable = false;
            title.text = titleText;
            details.text = detailsText;
            completedTick.enabled = false;
        }

        static string Details(LevelData level)
        {
            string counts = $"{Count(level.shelf.Count, "ingredient")}  ·  {Count(level.laws.Count, "law")}  ·  {Count(level.recipes.Count, "recipe")}";
            return string.IsNullOrEmpty(level.buttonNote) ? counts : counts + "  ·  " + level.buttonNote;
        }

        static string Count(int count, string noun)
        {
            if (count == 0) return "no " + noun + "s";
            return count == 1 ? "1 " + noun : count + " " + noun + "s";
        }
    }
}
