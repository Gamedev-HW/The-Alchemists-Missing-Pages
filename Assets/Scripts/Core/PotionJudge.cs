using System.Collections.Generic;

namespace PotionLab
{
    /// <summary>What SERVE found: a perfect potion, or the first mistake.</summary>
    public enum VerdictKind
    {
        Perfect,
        TooLittleLiquid,
        TooMuchLiquid,
        Missing,
        WrongPrep,
        DoesNotBelong,
        Repeated,
        WrongOrder,
        TooFewMixes,
        TooManyMixes
    }

    public readonly struct Verdict
    {
        public readonly VerdictKind Kind;
        /// <summary>One sentence for the player, e.g. "It needed more stirring." Empty for a perfect potion.</summary>
        public readonly string Message;

        public Verdict(VerdictKind kind, string message)
        {
            Kind = kind;
            Message = message;
        }

        public bool IsPerfect => Kind == VerdictKind.Perfect;
    }

    /// <summary>The right answer for a potion: the silver band, the ingredients and the number of stirs.</summary>
    public class BrewTarget
    {
        public readonly string PotionName;
        public readonly float PourMin;
        public readonly float PourMax;
        public readonly IReadOnlyList<IngredientStep> Steps;
        public readonly bool OrderMatters;
        public readonly int MixTimes;

        public BrewTarget(string potionName, float pourMin, float pourMax, IReadOnlyList<IngredientStep> steps, bool orderMatters, int mixTimes)
        {
            PotionName = potionName;
            PourMin = pourMin;
            PourMax = pourMax;
            Steps = steps;
            OrderMatters = orderMatters;
            MixTimes = mixTimes;
        }
    }

    /// <summary>What the player put in the cauldron.</summary>
    public class BrewAttempt
    {
        public readonly float Level;
        public readonly IReadOnlyList<IngredientStep> Added;
        public readonly int Mixes;

        public BrewAttempt(float level, IReadOnlyList<IngredientStep> added, int mixes)
        {
            Level = level;
            Added = added;
            Mixes = mixes;
        }
    }

    /// <summary>
    /// Compares a brew with the right answer and names the first thing that is wrong, so every failed attempt teaches
    /// the player something. The checks run in a fixed order: liquid, ingredients, preparation, extras, repeats, order,
    /// stirring. Pure calculation (no state), so it is a static class.
    /// </summary>
    public static class PotionJudge
    {
        static readonly string[] Ordinals = { "first", "second", "third", "fourth", "fifth", "sixth" };

        public static Verdict Judge(BrewTarget target, BrewAttempt attempt)
        {
            if (attempt.Level < target.PourMin)
                return new Verdict(VerdictKind.TooLittleLiquid, "Not enough base liquid - fill it up to the silver band.");
            if (attempt.Level > target.PourMax)
                return new Verdict(VerdictKind.TooMuchLiquid, "Too much base liquid - it went past the silver band.");
            Verdict ingredients = JudgeIngredients(target, attempt.Added);
            return ingredients.IsPerfect ? JudgeMixing(target, attempt.Mixes) : ingredients;
        }

        static Verdict JudgeIngredients(BrewTarget target, IReadOnlyList<IngredientStep> added)
        {
            foreach (IngredientStep step in target.Steps)
            {
                int match = IndexOf(added, step.Id);
                if (match < 0) return new Verdict(VerdictKind.Missing, $"Something is missing: {step.Name}.");
                Prep made = added[match].Prep;
                if (made != step.Prep)
                    return new Verdict(VerdictKind.WrongPrep, $"{step.Name} should be {step.Prep.Describe()}, not {made.Describe()}.");
            }
            foreach (IngredientStep step in added)
            {
                if (IndexOf(target.Steps, step.Id) < 0)
                    return new Verdict(VerdictKind.DoesNotBelong, $"{step.Name} doesn't belong in {target.PotionName}.");
            }
            if (added.Count != target.Steps.Count) return new Verdict(VerdictKind.Repeated, "An ingredient went in more than once.");
            if (!target.OrderMatters) return Perfect;
            for (int i = 0; i < target.Steps.Count; i++)
            {
                IngredientStep expected = target.Steps[i];
                if (added[i].Id != expected.Id)
                    return new Verdict(VerdictKind.WrongOrder, $"Right ingredients, wrong order: {expected.Name} goes in {Ordinal(i)}.");
            }
            return Perfect;
        }

        static Verdict JudgeMixing(BrewTarget target, int mixes)
        {
            if (mixes < target.MixTimes) return new Verdict(VerdictKind.TooFewMixes, "It needed more stirring.");
            if (mixes > target.MixTimes) return new Verdict(VerdictKind.TooManyMixes, "It was stirred too much.");
            return Perfect;
        }

        static Verdict Perfect => new Verdict(VerdictKind.Perfect, "");

        static int IndexOf(IReadOnlyList<IngredientStep> steps, string id)
        {
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].Id == id) return i;
            }
            return -1;
        }

        static string Ordinal(int index)
        {
            return index < Ordinals.Length ? Ordinals[index] : "#" + (index + 1);
        }
    }
}
