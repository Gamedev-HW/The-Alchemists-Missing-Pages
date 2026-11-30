using System.Collections.Generic;

namespace PotionLab.Tests
{
    /// <summary>Small builders that keep the tests short and readable.</summary>
    static class TestData
    {
        public static IngredientStep Step(string id, Prep prep = Prep.Raw)
        {
            return new IngredientStep(id, Name(id), prep);
        }

        /// <summary>"silver_dew" becomes "Silver Dew".</summary>
        public static string Name(string id)
        {
            string[] words = id.Split('_');
            for (int i = 0; i < words.Length; i++) words[i] = char.ToUpperInvariant(words[i][0]) + words[i].Substring(1);
            return string.Join(" ", words);
        }

        public static List<IngredientStep> Steps(params IngredientStep[] steps)
        {
            return new List<IngredientStep>(steps);
        }

        public static List<OrderLaw> Laws(params string[] pairs)
        {
            // "a>b" means "a before b"
            var laws = new List<OrderLaw>();
            foreach (string pair in pairs)
            {
                string[] parts = pair.Split('>');
                laws.Add(new OrderLaw(parts[0], parts[1]));
            }
            return laws;
        }

        public static List<string> Ids(params string[] ids)
        {
            return new List<string>(ids);
        }
    }
}
