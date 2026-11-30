namespace PotionLab
{
    /// <summary>
    /// One ingredient in a recipe or in the cauldron, as plain data: its id, the name the player sees, and how it was
    /// prepared. The Core rules work on these instead of Unity assets, so they can be unit tested without Unity.
    /// </summary>
    public readonly struct IngredientStep
    {
        public readonly string Id;
        public readonly string Name;
        public readonly Prep Prep;

        public IngredientStep(string id, string name, Prep prep)
        {
            Id = id;
            Name = name;
            Prep = prep;
        }
    }
}
