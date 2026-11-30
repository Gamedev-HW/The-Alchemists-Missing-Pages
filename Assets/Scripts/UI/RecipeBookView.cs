using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PotionLab
{
    /// <summary>
    /// The recipe book that opens from the lectern: the current recipe and the level's Laws of the Cauldron on the
    /// left (the journal is on the right). Closes with X, a click outside it, or Back / Esc.
    /// </summary>
    public class RecipeBookView : MonoBehaviour, IBackHandler
    {
        [SerializeField] RecipeBook recipeBook;
        [Tooltip("Raised by the lectern.")]
        [SerializeField] GameEvent toggleRequested;
        [SerializeField] LevelEvent levelStarted;
        [Tooltip("The open book (dark backdrop + pages). This component sits on its parent, which stays active.")]
        [SerializeField] GameObject openBook;
        [SerializeField] Text title;
        [SerializeField] Text recipeText;
        [SerializeField] Text hint;
        [SerializeField] string desktopHint = "Click outside the book or press Esc to close it";
        [SerializeField] string mobileHint = "Tap outside the book or press Back to close it";

        [Header("Laws of the Cauldron")]
        [SerializeField] string lawsHeader = "Laws of the Cauldron - break one and it explodes:";
        [Tooltip("{0} = the law's number, {1} = the law, e.g. 'Nightbell Leaves before Moonstone'.")]
        [SerializeField] string lawLine = "  {0}. {1}";

        Coroutine opening;
        LevelData level;

        public bool IsOpen => openBook.activeSelf;

        void Awake()
        {
            openBook.SetActive(false);
            hint.text = Application.isMobilePlatform ? mobileHint : desktopHint;
        }

        void OnEnable()
        {
            recipeBook.Changed += ShowRecipe;
            toggleRequested.Raised += Toggle;
            if (levelStarted != null) levelStarted.Raised += OnLevelStarted;
            ShowRecipe();
        }

        void OnDisable()
        {
            recipeBook.Changed -= ShowRecipe;
            toggleRequested.Raised -= Toggle;
            if (levelStarted != null) levelStarted.Raised -= OnLevelStarted;
        }

        void OnLevelStarted(LevelData started)
        {
            level = started;
            Close();
            ShowRecipe();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else if (opening == null) opening = StartCoroutine(OpenNextFrame());
        }

        public void Close()
        {
            openBook.SetActive(false);
        }

        public bool TryHandleBack()
        {
            if (!IsOpen) return false;
            Close();
            return true;
        }

        /// <summary>Opens one frame later, so the tap that opened the book can't also land on the backdrop and close it.</summary>
        IEnumerator OpenNextFrame()
        {
            yield return null;
            openBook.SetActive(true);
            opening = null;
        }

        void ShowRecipe()
        {
            RecipeData recipe = recipeBook.Current;
            title.text = recipe != null ? recipe.potionName : "";
            recipeText.text = (recipe != null ? recipe.bookText : "") + LawsText();
        }

        string LawsText()
        {
            if (level == null || level.laws.Count == 0) return "";
            var text = new System.Text.StringBuilder("\n\n").Append(lawsHeader);
            for (int i = 0; i < level.laws.Count; i++)
            {
                if (level.laws[i] != null) text.Append('\n').Append(string.Format(lawLine, i + 1, level.laws[i].Describe()));
            }
            return text.ToString();
        }
    }
}
