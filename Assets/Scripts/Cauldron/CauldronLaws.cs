using System.Collections.Generic;
using UnityEngine;

namespace PotionLab
{
    /// <summary>
    /// The Laws of the Cauldron for the level being played: pairs of ingredients that explode when they go in in the
    /// wrong order. TO THE POT asks it before an ingredient lands. The rule itself is OrderLaws (Scripts/Core, tested).
    /// </summary>
    public class CauldronLaws : MonoBehaviour
    {
        [SerializeField] Cauldron cauldron;
        [SerializeField] LevelEvent levelStarted;

        readonly List<OrderRule> rules = new List<OrderRule>();
        readonly List<OrderLaw> laws = new List<OrderLaw>();
        readonly List<string> inPot = new List<string>();

        public IReadOnlyList<OrderRule> Rules => rules;

        void OnEnable()
        {
            levelStarted.Raised += OnLevelStarted;
        }

        void OnDisable()
        {
            levelStarted.Raised -= OnLevelStarted;
        }

        void OnLevelStarted(LevelData level)
        {
            Set(level.laws);
        }

        public void Set(IEnumerable<OrderRule> levelLaws)
        {
            rules.Clear();
            laws.Clear();
            foreach (OrderRule rule in levelLaws)
            {
                if (rule == null) continue;
                rules.Add(rule);
                laws.Add(rule.ToLaw());
            }
        }

        /// <summary>The law that adding this ingredient to the cauldron now would break, or null if it is safe.</summary>
        public OrderRule BrokenBy(IngredientData adding)
        {
            if (adding == null) return null;
            inPot.Clear();
            foreach (RecipeStep step in cauldron.Ingredients)
            {
                if (step.ingredient != null) inPot.Add(step.ingredient.Id);
            }
            int broken = OrderLaws.FindBroken(laws, inPot, adding.Id);
            return broken >= 0 ? rules[broken] : null;
        }
    }
}
