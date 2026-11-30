using System.Collections.Generic;

namespace PotionLab
{
    /// <summary>
    /// Turns any recipe into the steps of a guided tutorial: (read the book,) pour, then for every ingredient
    /// pick it up, cast its spells and drop it in, then mix and serve. Because the steps come from the recipe,
    /// changing the tutorial's recipe asset changes the tutorial with no code.
    /// </summary>
    public static class TutorialPlanner
    {
        /// <summary>The order spells are cast on an ingredient that needs both.</summary>
        static readonly Prep[] SpellOrder = { Prep.Sliced, Prep.Heated };

        public static List<GuideStep> Plan(IReadOnlyList<IngredientStep> recipe, int mixTimes, bool readBookFirst)
        {
            var steps = new List<GuideStep>();
            if (readBookFirst)
            {
                steps.Add(GuideStep.Simple(GuideKind.OpenBook));
                steps.Add(GuideStep.Simple(GuideKind.CloseBook));
            }
            steps.Add(GuideStep.Simple(GuideKind.Pour));

            var inPot = new Dictionary<string, int>();
            foreach (IngredientStep ingredient in recipe)
            {
                if (string.IsNullOrEmpty(ingredient.Id)) continue;
                steps.Add(GuideStep.Pick(ingredient));
                foreach (Prep spell in SpellOrder)
                {
                    if (ingredient.Prep.Includes(spell)) steps.Add(GuideStep.Cast(ingredient, spell));
                }
                inPot.TryGetValue(ingredient.Id, out int alreadyIn);
                inPot[ingredient.Id] = alreadyIn + 1;
                steps.Add(GuideStep.Drop(ingredient, alreadyIn + 1));
            }

            if (mixTimes > 0) steps.Add(GuideStep.Stir(mixTimes));
            steps.Add(GuideStep.ServeAfter(1));
            return steps;
        }
    }
}
