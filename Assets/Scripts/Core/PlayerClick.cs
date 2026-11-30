namespace PotionLab
{
    /// <summary>What a click or tap landed on, as far as the tutorial is concerned.</summary>
    public enum ClickKind
    {
        Other,
        Lectern,
        Cauldron,
        Ingredient,
        Button
    }

    /// <summary>A click described as plain data, so the tutorial can decide whether it's allowed.</summary>
    public readonly struct PlayerClick
    {
        public readonly ClickKind Kind;
        /// <summary>For an ingredient on the shelf.</summary>
        public readonly string IngredientId;
        /// <summary>For a bar button.</summary>
        public readonly BrewActionId Button;

        PlayerClick(ClickKind kind, string ingredientId, BrewActionId button)
        {
            Kind = kind;
            IngredientId = ingredientId;
            Button = button;
        }

        public static PlayerClick On(ClickKind kind)
        {
            return new PlayerClick(kind, null, default);
        }

        public static PlayerClick OnIngredient(string ingredientId)
        {
            return new PlayerClick(ClickKind.Ingredient, ingredientId, default);
        }

        public static PlayerClick OnButton(BrewActionId button)
        {
            return new PlayerClick(ClickKind.Button, null, button);
        }
    }
}
