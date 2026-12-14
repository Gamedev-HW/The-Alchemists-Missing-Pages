using System;
using UnityEngine;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// How fast a simulated player is, in game seconds: the reaction time between seeing something (the liquid reaching
    /// the silver band) and pressing, and the thinking time before each click. Values are drawn at random, from a seed,
    /// so every run is different but a run can be repeated exactly.
    /// </summary>
    public class HumanTiming
    {
        readonly System.Random random;

        public HumanTiming(string name, int seed, float reactionMean, float reactionSpread, float thinkMin, float thinkMax)
        {
            Name = name;
            random = new System.Random(seed);
            ReactionMean = reactionMean;
            ReactionSpread = reactionSpread;
            ThinkMin = thinkMin;
            ThinkMax = thinkMax;
        }

        public string Name { get; }
        /// <summary>Average and spread (standard deviation) of the reaction time.</summary>
        public float ReactionMean { get; }
        public float ReactionSpread { get; }
        /// <summary>Nobody reacts faster than this.</summary>
        public float ReactionMin { get; set; } = 0.12f;
        /// <summary>Time before each click: deciding, then moving the mouse or finger.</summary>
        public float ThinkMin { get; }
        public float ThinkMax { get; }
        /// <summary>Time spent reading a recipe in the book.</summary>
        public float ReadingMin { get; set; } = 2f;
        public float ReadingMax { get; set; } = 5f;

        /// <summary>A player at a PC who watches the gauge closely.</summary>
        public static HumanTiming Focused(int seed) => new HumanTiming("focused (PC)", seed, 0.25f, 0.05f, 0.4f, 1.0f);

        /// <summary>A relaxed player on a phone: slower and less steady (touch adds delay too).</summary>
        public static HumanTiming Casual(int seed) => new HumanTiming("casual (phone)", seed, 0.35f, 0.10f, 0.6f, 1.6f);

        public float Reaction() => Mathf.Max(ReactionMin, Normal(ReactionMean, ReactionSpread));

        public float Think() => Uniform(ThinkMin, ThinkMax);

        public float Reading() => Uniform(ReadingMin, ReadingMax);

        float Uniform(float min, float max) => min + (float)random.NextDouble() * (max - min);

        /// <summary>A normally distributed value (Box-Muller).</summary>
        float Normal(float mean, float spread)
        {
            double u1 = 1.0 - random.NextDouble();   // in (0, 1], so the log is defined
            double u2 = random.NextDouble();
            double standard = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
            return mean + spread * (float)standard;
        }
    }
}
