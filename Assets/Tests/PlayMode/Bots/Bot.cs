using System.Collections;
using UnityEngine;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// A simulated player. It looks at the lab (Lab), acts only with its hands (BotHands), and the recorder measures
    /// what happened by listening to the game's events. Every bot has its own random seed, so a run can be repeated.
    /// </summary>
    public abstract class Bot
    {
        protected readonly Lab lab;
        protected readonly BotHands hands;
        protected readonly PlaytestRecorder recorder;
        protected readonly System.Random random;

        protected Bot(Lab lab, BotHands hands, PlaytestRecorder recorder, int seed)
        {
            this.lab = lab;
            this.hands = hands;
            this.recorder = recorder;
            random = new System.Random(seed);
        }

        public abstract string Name { get; }

        /// <summary>Plays the level that is running until it is completed or `secondsLimit` game seconds have passed.</summary>
        public abstract IEnumerator PlayLevel(float secondsLimit);

        /// <summary>Waits until the action that was just started (a spell, a pour...) has finished playing.</summary>
        protected IEnumerator UntilIdle()
        {
            yield return null;   // the tutorial and the bar catch up a frame after a click
            while (lab.Runner.IsBusy) yield return null;
            yield return null;
        }
    }
}
