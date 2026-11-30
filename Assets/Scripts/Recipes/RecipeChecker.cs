namespace PotionLab
{
    /// <summary>
    /// Compares a cauldron with a recipe and explains the first thing that is wrong, so every failed attempt teaches
    /// the player something. The rules are in PotionJudge (Scripts/Core, unit tested); this class only hands it the
    /// recipe asset and what is in the cauldron.
    /// </summary>
    public static class RecipeChecker
    {
        public static bool Check(RecipeData recipe, Cauldron cauldron, out string problem)
        {
            var attempt = new BrewAttempt(cauldron.Level, cauldron.Ingredients.ToSteps(), cauldron.MixCount);
            Verdict verdict = PotionJudge.Judge(recipe.ToTarget(), attempt);
            problem = verdict.IsPerfect ? null : verdict.Message;
            return verdict.IsPerfect;
        }
    }
}
