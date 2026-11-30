using System.Collections.Generic;

namespace PotionLab
{
    /// <summary>
    /// The state of the lab at one moment, as plain data. The tutorial decides which step the player is on from this
    /// alone, so it never has to know which button was pressed.
    /// </summary>
    public struct BrewSnapshot
    {
        public bool BookOpen;
        /// <summary>An action (pour, a spell, a flight...) is still playing.</summary>
        public bool Busy;
        public bool Pouring;
        public float Level;
        /// <summary>The bottom of the silver band for the current recipe.</summary>
        public float PourMin;
        /// <summary>The ingredient floating over the cauldron, or null.</summary>
        public string HeldId;
        public Prep HeldPrep;
        /// <summary>The ids of the ingredients in the cauldron, in the order they went in.</summary>
        public IReadOnlyList<string> InPot;
        public int Mixes;
        /// <summary>Potions brewed correctly since the tutorial started.</summary>
        public int Brewed;
    }
}
