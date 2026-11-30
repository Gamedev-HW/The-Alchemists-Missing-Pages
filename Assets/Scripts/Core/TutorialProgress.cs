using System.Collections.Generic;

namespace PotionLab
{
    /// <summary>
    /// Where the player is in a guided tutorial, and which clicks are allowed right now.
    /// Progress is read from the state of the lab (a BrewSnapshot), not from button presses, so it can't get out of step:
    /// a step is done when the lab shows it done. Putting the held ingredient back sends the tutorial back to picking it up.
    /// </summary>
    public class TutorialProgress
    {
        readonly List<GuideStep> steps;

        public TutorialProgress(IEnumerable<GuideStep> plan)
        {
            steps = new List<GuideStep>(plan);
        }

        public IReadOnlyList<GuideStep> Steps => steps;
        public int Index { get; private set; }
        public bool IsFinished => Index >= steps.Count;

        /// <summary>The step the player is on. Only valid while the tutorial isn't finished.</summary>
        public GuideStep Current => steps[Index];

        /// <summary>Moves past every step the snapshot shows as done. Returns true when the current step changed.</summary>
        public bool Update(BrewSnapshot lab)
        {
            int before = Index;
            RewindIfIngredientWasPutBack(lab);
            while (!IsFinished && IsDone(steps[Index], lab)) Index++;
            return Index != before;
        }

        /// <summary>Only the click the current step asks for is allowed. Once the tutorial is over, everything is.</summary>
        public bool Allows(PlayerClick click)
        {
            if (IsFinished) return true;
            GuideStep step = steps[Index];
            switch (step.Kind)
            {
                case GuideKind.OpenBook:
                    return click.Kind == ClickKind.Lectern;
                case GuideKind.PickIngredient:
                    return click.Kind == ClickKind.Ingredient && click.IngredientId == step.IngredientId;
                case GuideKind.Pour:
                    return click.Kind == ClickKind.Button && (click.Button == BrewActionId.Pour || click.Button == BrewActionId.StopPour);
                default:
                    BrewActionId? button = step.Button;
                    return click.Kind == ClickKind.Button && button.HasValue && click.Button == button.Value;
            }
        }

        public static bool IsDone(GuideStep step, BrewSnapshot lab)
        {
            switch (step.Kind)
            {
                case GuideKind.OpenBook: return lab.BookOpen;
                case GuideKind.CloseBook: return !lab.BookOpen;
                case GuideKind.Pour: return !lab.Busy && lab.Level >= lab.PourMin;
                case GuideKind.PickIngredient: return !lab.Busy && lab.HeldId == step.IngredientId;
                case GuideKind.Spell: return !lab.Busy && lab.HeldId == step.IngredientId && lab.HeldPrep.Includes(step.Spell);
                case GuideKind.DropInPot: return !lab.Busy && CountOf(lab.InPot, step.IngredientId) >= step.Count;
                case GuideKind.Mix: return !lab.Busy && lab.Mixes >= step.Count;
                case GuideKind.Serve: return lab.Brewed >= step.Count;
                default: return false;
            }
        }

        /// <summary>A spell or a drop needs the ingredient in hand; if it was put back, go back to picking it up.</summary>
        void RewindIfIngredientWasPutBack(BrewSnapshot lab)
        {
            if (IsFinished || lab.Busy) return;
            GuideStep step = steps[Index];
            if (step.Kind != GuideKind.Spell && step.Kind != GuideKind.DropInPot) return;
            // a finished drop has let go of the ingredient on purpose
            if (lab.HeldId == step.IngredientId || IsDone(step, lab)) return;
            for (int i = Index - 1; i >= 0; i--)
            {
                if (steps[i].Kind == GuideKind.PickIngredient && steps[i].IngredientId == step.IngredientId)
                {
                    Index = i;
                    return;
                }
            }
        }

        static int CountOf(IReadOnlyList<string> ids, string id)
        {
            if (ids == null) return 0;
            int count = 0;
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id) count++;
            }
            return count;
        }
    }
}
