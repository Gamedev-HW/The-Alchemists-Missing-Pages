using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// Q4: Can a player win by clicking at random? What is the chance to brew a correct potion within 3 minutes of
    /// random clicking, and how many explosions per minute does such play cause?
    /// Target: practically no lucky potions from Easy on (the shelf size and the recipe length make the puzzle matter),
    /// and explosions are an event, not a constant noise.
    ///
    /// The RandomBot clicks whatever can be clicked, at random, for 3 game minutes per run.
    /// </summary>
    public class Q4_RandomPlayTests : PlaytestFixture
    {
        static readonly string[] Difficulties = { "Easy", "Medium", "Hard" };
        const int RunsPerLevel = 5;
        const float SecondsPerRun = 3f * 60f;

        [UnityTest, Timeout(OneHour), Category("Playtest")]
        public IEnumerator RandomClicking_CanItWin()
        {
            var report = new PlaytestReport("Q4 - Random clicking",
                "What is the chance to brew a correct potion within 3 minutes of random clicking, and how often does the cauldron explode?");
            report.Line($"Bot: RandomBot (a click every 0.2-0.8 s on anything clickable), {RunsPerLevel} runs of {SecondsPerRun / 60f:0} game minutes per level.");
            report.Table("Level", "Ingredients on the shelf", "Runs with a correct potion", "Levels completed", "Clicks per minute",
                "Fizzles per minute", "Explosions per minute");

            var chances = new List<string>();
            foreach (string difficulty in Difficulties)
            {
                int luckyRuns = 0;
                int completed = 0;
                var clicks = new List<float>();
                var fizzles = new List<float>();
                var explosions = new List<float>();
                LevelData level = null;
                for (int run = 0; run < RunsPerLevel; run++)
                {
                    yield return StartFresh(difficulty);
                    level = lab.Level;
                    var bot = new RandomBot(lab, hands, recorder, 500 + run);
                    yield return bot.PlayLevel(SecondsPerRun);

                    float minutes = recorder.LevelSeconds / 60f;
                    if (recorder.Brewed > 0) luckyRuns++;
                    if (recorder.LevelCompleted) completed++;
                    clicks.Add(hands.Clicks / minutes);
                    fizzles.Add(recorder.Fizzles / minutes);
                    explosions.Add(recorder.Explosions / minutes);
                }
                report.Row(difficulty, level.shelf.Count, $"{luckyRuns}/{RunsPerLevel}", $"{completed}/{RunsPerLevel}",
                    PlaytestReport.Format(clicks.Average()), PlaytestReport.Format(fizzles.Average()), PlaytestReport.Spread(explosions));
                chances.Add($"{difficulty} {PlaytestReport.Percent(luckyRuns, RunsPerLevel)}");
            }

            report.Line();
            report.Line("**First answer:** chance of a correct potion within 3 minutes of random clicking: " + string.Join(", ", chances) + ".");
            report.Line("- The explosions per minute show how often a careless player meets the Laws of the Cauldron the hard way.");
            report.Save("Q4_RandomPlay.md");
        }
    }
}
