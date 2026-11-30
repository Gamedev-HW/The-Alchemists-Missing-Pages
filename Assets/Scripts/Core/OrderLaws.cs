using System.Collections.Generic;

namespace PotionLab
{
    /// <summary>A Law of the Cauldron: the First ingredient must go into the cauldron before the Second.</summary>
    public readonly struct OrderLaw
    {
        public readonly string First;
        public readonly string Second;

        public OrderLaw(string first, string second)
        {
            First = first;
            Second = second;
        }

        /// <summary>A law needs two different ingredients.</summary>
        public bool IsValid => !string.IsNullOrEmpty(First) && !string.IsNullOrEmpty(Second) && First != Second;
    }

    /// <summary>
    /// Checks the Laws of the Cauldron. A law (A before B) is broken at the moment A is added while B is already in the
    /// cauldron. Adding B without A, or A without B, is fine: only the two of them in the wrong order explode.
    /// </summary>
    public static class OrderLaws
    {
        /// <summary>
        /// The index of the first law broken by adding <paramref name="adding"/> to a cauldron that already holds
        /// <paramref name="inPot"/> (ingredient ids), or -1 when the addition is lawful.
        /// </summary>
        public static int FindBroken(IReadOnlyList<OrderLaw> laws, IReadOnlyList<string> inPot, string adding)
        {
            if (laws == null || inPot == null || string.IsNullOrEmpty(adding)) return -1;
            for (int i = 0; i < laws.Count; i++)
            {
                OrderLaw law = laws[i];
                if (law.IsValid && law.First == adding && Contains(inPot, law.Second)) return i;
            }
            return -1;
        }

        /// <summary>
        /// Adds the ingredients of <paramref name="order"/> one by one. Returns the position of the first one that breaks
        /// a law (and that law in <paramref name="lawIndex"/>), or -1 when the whole order is lawful.
        /// </summary>
        public static int FirstBreak(IReadOnlyList<OrderLaw> laws, IReadOnlyList<string> order, out int lawIndex)
        {
            var pot = new List<string>();
            for (int i = 0; i < order.Count; i++)
            {
                lawIndex = FindBroken(laws, pot, order[i]);
                if (lawIndex >= 0) return i;
                pot.Add(order[i]);
            }
            lawIndex = -1;
            return -1;
        }

        /// <summary>True for "A before B" and "B before A": no cauldron could hold both ingredients.</summary>
        public static bool Contradict(OrderLaw a, OrderLaw b)
        {
            return a.IsValid && b.IsValid && a.First == b.Second && a.Second == b.First;
        }

        static bool Contains(IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id) return true;
            }
            return false;
        }
    }
}
