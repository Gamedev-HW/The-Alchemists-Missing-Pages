using System.Collections.Generic;

namespace PotionLab
{
    /// <summary>A recipe as plain data, for checking a level.</summary>
    public class RecipePlan
    {
        public readonly string Name;
        public readonly IReadOnlyList<IngredientStep> Steps;
        public readonly float PourMin;
        public readonly float PourMax;
        public readonly int MixTimes;

        public RecipePlan(string name, IReadOnlyList<IngredientStep> steps, float pourMin, float pourMax, int mixTimes)
        {
            Name = name;
            Steps = steps;
            PourMin = pourMin;
            PourMax = pourMax;
            MixTimes = mixTimes;
        }
    }

    /// <summary>A level as plain data: what's on the shelf, which spells each ingredient allows, its laws and recipes.</summary>
    public class LevelPlan
    {
        public readonly string Name;
        public readonly ICollection<string> Available;
        /// <summary>The spells each ingredient allows. Ingredients that aren't listed allow every spell.</summary>
        public readonly IReadOnlyDictionary<string, Prep> Allowed;
        public readonly IReadOnlyList<OrderLaw> Laws;
        public readonly IReadOnlyList<RecipePlan> Recipes;
        public readonly bool Guided;

        public LevelPlan(string name, ICollection<string> available, IReadOnlyDictionary<string, Prep> allowed,
            IReadOnlyList<OrderLaw> laws, IReadOnlyList<RecipePlan> recipes, bool guided)
        {
            Name = name;
            Available = available;
            Allowed = allowed;
            Laws = laws;
            Recipes = recipes;
            Guided = guided;
        }
    }

    /// <summary>
    /// Makes sure a level can be finished: every recipe uses ingredients that are on the shelf, preparations those
    /// ingredients allow, and an order that obeys the level's laws; and the laws themselves make sense.
    /// Used by "Potion Lab > Validate Levels", by the scene builder, and before a live event adds its recipe to a level.
    /// </summary>
    public static class LevelChecker
    {
        /// <summary>Every problem in the level; an empty list means it is playable.</summary>
        public static List<string> Check(LevelPlan level)
        {
            var problems = new List<string>();
            if (level.Recipes.Count == 0) problems.Add($"{level.Name}: there are no recipes.");
            if (level.Guided && level.Recipes.Count > 1) problems.Add($"{level.Name}: a guided level teaches only its first recipe.");
            CheckLaws(level, problems);
            foreach (RecipePlan recipe in level.Recipes) problems.AddRange(CheckRecipe(level, recipe));
            return problems;
        }

        /// <summary>The problems that stop this recipe from being brewed in this level; empty when it can be.</summary>
        public static List<string> CheckRecipe(LevelPlan level, RecipePlan recipe)
        {
            var problems = new List<string>();
            string name = recipe.Name;
            if (recipe.PourMin >= recipe.PourMax) problems.Add($"{name}: the silver band is empty (pour min must be below pour max).");
            if (recipe.MixTimes < 0) problems.Add($"{name}: the number of stirs can't be negative.");
            if (recipe.Steps.Count == 0) problems.Add($"{name}: there are no ingredients.");

            var order = new List<string>();
            foreach (IngredientStep step in recipe.Steps)
            {
                if (string.IsNullOrEmpty(step.Id))
                {
                    problems.Add($"{name}: a step has no ingredient.");
                    continue;
                }
                order.Add(step.Id);
                if (!level.Available.Contains(step.Id))
                    problems.Add($"{name}: {step.Name} isn't on the shelf in {level.Name}.");
                else if (level.Allowed != null && level.Allowed.TryGetValue(step.Id, out Prep allowed) && !allowed.Includes(step.Prep))
                    problems.Add($"{name}: {step.Name} can't be {step.Prep.Describe()}.");
            }

            int position = OrderLaws.FirstBreak(level.Laws, order, out int lawIndex);
            if (position >= 0)
            {
                OrderLaw law = level.Laws[lawIndex];
                problems.Add($"{name}: adding {recipe.Steps[position].Name} after {law.Second} breaks the law " +
                             $"'{law.First} before {law.Second}' - the right answer would explode.");
            }
            return problems;
        }

        static void CheckLaws(LevelPlan level, List<string> problems)
        {
            for (int i = 0; i < level.Laws.Count; i++)
            {
                OrderLaw law = level.Laws[i];
                string label = $"{level.Name}: law {i + 1} ({law.First} before {law.Second})";
                if (!law.IsValid)
                {
                    problems.Add($"{label} needs two different ingredients.");
                    continue;
                }
                if (!level.Available.Contains(law.First) || !level.Available.Contains(law.Second))
                    problems.Add($"{label} names an ingredient that isn't on the shelf, so it can never be broken.");
                for (int j = i + 1; j < level.Laws.Count; j++)
                {
                    OrderLaw other = level.Laws[j];
                    if (other.First == law.First && other.Second == law.Second) problems.Add($"{label} is listed twice (also law {j + 1}).");
                    else if (OrderLaws.Contradict(law, other)) problems.Add($"{label} contradicts law {j + 1}.");
                }
            }
        }
    }
}
