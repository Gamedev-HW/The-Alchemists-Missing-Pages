using UnityEngine;
using UnityEngine.UI;

namespace PotionLab
{
    /// <summary>The line at the top left that says which recipe is being brewed.</summary>
    public class GoalLabel : MonoBehaviour
    {
        [SerializeField] RecipeBook recipeBook;
        [SerializeField] Text label;
        [Tooltip("{0} = recipe number, {1} = number of recipes, {2} = potion name.")]
        [SerializeField] string format = "Recipe {0}/{1}:  {2}";
        [SerializeField] string finishedText = "Every potion in the book is brewed!";

        void OnEnable()
        {
            recipeBook.Changed += Show;
            Show();
        }

        void OnDisable()
        {
            recipeBook.Changed -= Show;
        }

        void Show()
        {
            RecipeData recipe = recipeBook.Current;
            if (recipeBook.IsFinished) label.text = finishedText;
            else label.text = recipe != null ? string.Format(format, recipeBook.Number, recipeBook.Count, recipe.potionName) : "";
        }
    }
}
