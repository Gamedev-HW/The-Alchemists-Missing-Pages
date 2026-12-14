using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// The simple bot: a player who doesn't read anything and clicks whatever can be clicked, at random - an ingredient
    /// on the shelf, the cauldron, the lectern, or any bar button that isn't greyed out. It knows nothing about recipes
    /// or laws. It shows what the game does with careless play: can mashing win? how often does the cauldron explode?
    /// can it break the forced tutorial?
    /// </summary>
    public class RandomBot : Bot
    {
        readonly float thinkMin;
        readonly float thinkMax;

        public RandomBot(Lab lab, BotHands hands, PlaytestRecorder recorder, int seed, float thinkMin = 0.2f, float thinkMax = 0.8f)
            : base(lab, hands, recorder, seed)
        {
            this.thinkMin = thinkMin;
            this.thinkMax = thinkMax;
        }

        public override string Name => "RandomBot";

        public override IEnumerator PlayLevel(float secondsLimit)
        {
            float giveUp = Time.time + secondsLimit;
            while (!recorder.LevelCompleted && Time.time < giveUp)
            {
                yield return new WaitForSeconds(thinkMin + (float)random.NextDouble() * (thinkMax - thinkMin));
                List<Action> moves = PossibleMoves();
                if (moves.Count > 0) moves[random.Next(moves.Count)]();
                yield return null;
            }
        }

        /// <summary>Everything a player could click right now.</summary>
        List<Action> PossibleMoves()
        {
            var moves = new List<Action>();
            if (lab.BookView.IsOpen)
            {
                // the open book covers the lab: the only thing to click is its X
                moves.Add(() => hands.CloseBook());
                return moves;
            }
            if (lab.Runner.IsBusy)
            {
                // while a spell plays every button is greyed out, except STOP during a pour
                if (lab.Pour.IsPouring) moves.Add(() => hands.Press(BrewActionId.StopPour));
                return moves;
            }
            moves.Add(() => hands.Click(lab.Lectern));
            moves.Add(() => hands.Click(lab.CauldronTarget));
            foreach (ShelfItem item in lab.AvailableShelfItems()) moves.Add(() => hands.Click(item));
            foreach (BrewActionId action in hands.PressableButtons()) moves.Add(() => hands.Press(action));
            return moves;
        }
    }
}
