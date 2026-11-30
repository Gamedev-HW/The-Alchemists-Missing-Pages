namespace PotionLab
{
    /// <summary>The kinds of step in the guided tutorial.</summary>
    public enum GuideKind
    {
        OpenBook,
        CloseBook,
        Pour,
        PickIngredient,
        Spell,
        DropInPot,
        Mix,
        Serve
    }

    /// <summary>One step of the guided tutorial, e.g. "SLICE the Moonstone" or "MIX (2 times)".</summary>
    public readonly struct GuideStep
    {
        public readonly GuideKind Kind;
        /// <summary>For PickIngredient, Spell and DropInPot.</summary>
        public readonly string IngredientId;
        public readonly string IngredientName;
        /// <summary>For Spell: Sliced or Heated.</summary>
        public readonly Prep Spell;
        /// <summary>
        /// DropInPot: how many of this ingredient are in the cauldron once the step is done.
        /// Mix: how many stirs in total. Serve: how many potions brewed.
        /// </summary>
        public readonly int Count;

        GuideStep(GuideKind kind, string ingredientId, string ingredientName, Prep spell, int count)
        {
            Kind = kind;
            IngredientId = ingredientId;
            IngredientName = ingredientName;
            Spell = spell;
            Count = count;
        }

        public static GuideStep Simple(GuideKind kind)
        {
            return new GuideStep(kind, null, null, Prep.Raw, 0);
        }

        public static GuideStep Pick(IngredientStep ingredient)
        {
            return new GuideStep(GuideKind.PickIngredient, ingredient.Id, ingredient.Name, Prep.Raw, 0);
        }

        public static GuideStep Cast(IngredientStep ingredient, Prep spell)
        {
            return new GuideStep(GuideKind.Spell, ingredient.Id, ingredient.Name, spell, 0);
        }

        public static GuideStep Drop(IngredientStep ingredient, int countInPot)
        {
            return new GuideStep(GuideKind.DropInPot, ingredient.Id, ingredient.Name, Prep.Raw, countInPot);
        }

        public static GuideStep Stir(int times)
        {
            return new GuideStep(GuideKind.Mix, null, null, Prep.Raw, times);
        }

        public static GuideStep ServeAfter(int potions)
        {
            return new GuideStep(GuideKind.Serve, null, null, Prep.Raw, potions);
        }

        /// <summary>The bar button this step is about, if any.</summary>
        public BrewActionId? Button
        {
            get
            {
                switch (Kind)
                {
                    case GuideKind.Pour: return BrewActionId.Pour;
                    case GuideKind.Spell: return Spell == Prep.Heated ? BrewActionId.Heat : BrewActionId.Slice;
                    case GuideKind.DropInPot: return BrewActionId.DropInPot;
                    case GuideKind.Mix: return BrewActionId.Mix;
                    case GuideKind.Serve: return BrewActionId.Serve;
                    default: return null;
                }
            }
        }
    }
}
