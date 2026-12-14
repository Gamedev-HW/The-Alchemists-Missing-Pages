using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// Q2: How many explosions does a player who skips the Laws of the Cauldron cause in each level (1, 3 and 6 laws)?
    /// Target: they grow step by step - about 0-1 in Easy, 1-2 in Medium, 2-4 in Hard - so the laws feel worth reading
    /// without the levels turning into a wall of explosions.
    ///
    /// The ApprenticeBot plays each level in full without reading the laws: for every pair the book writes side by side
    /// it guesses the order, and learns from each explosion (and from each perfect potion) until the level is done.
    /// </summary>
    public class Q2_LawsTests : PlaytestFixture
    {
        static readonly string[] Difficulties = { "Easy", "Medium", "Hard" };
        const int RunsPerLevel = 8;
        const float SecondsLimit = 20f * 60f;

        [UnityTest, Timeout(OneHour), Category("Playtest")]
        public IEnumerator Explosions_WhenThePlayerSkipsTheLaws()
        {
            var report = new PlaytestReport("Q2 - Laws of the Cauldron",
                "How many explosions does a player who skips the Laws of the Cauldron cause in each level?");
            report.Line($"Bot: ApprenticeBot that skips the laws (guesses each pair's order, learns from explosions), {RunsPerLevel} runs per level.");
            report.Table("Level", "Laws", "Recipes", "Explosions per level: avg (min-max)", "Brews per recipe: avg (min-max)",
                "Fizzled brews", "Completed");

            var averages = new List<string>();
            foreach (string difficulty in Difficulties)
            {
                var explosions = new List<int>();
                var brewsPerRecipe = new List<int>();
                int fizzles = 0;
                int completed = 0;
                LevelData level = null;
                for (int run = 0; run < RunsPerLevel; run++)
                {
                    yield return StartFresh(difficulty);
                    level = lab.Level;
                    var bot = new ApprenticeBot(lab, hands, recorder, HumanTiming.Focused(100 + run), false, 200 + run);
                    yield return bot.PlayLevel(SecondsLimit);

                    explosions.Add(recorder.Explosions);
                    fizzles += recorder.Fizzles;
                    brewsPerRecipe.AddRange(bot.Results.Select(result => result.Attempts));
                    if (recorder.LevelCompleted) completed++;
                    else UnityEngine.Debug.LogWarning($"[Playtest] {bot.Name} didn't finish {difficulty}: {bot.GaveUpReason}");
                }
                report.Row(difficulty, level.laws.Count, level.recipes.Count, PlaytestReport.Spread(explosions),
                    PlaytestReport.Spread(brewsPerRecipe), fizzles, $"{completed}/{RunsPerLevel}");
                averages.Add($"{difficulty} {PlaytestReport.Format((float)explosions.Average())}");
            }

            report.Line();
            report.Line("**First answer:** average explosions per level without reading the laws: " + string.Join(", ", averages) + ".");
            report.Line("- With the laws read there are none (Q3 checks it), so every explosion here is the price of skipping them.");
            report.Line("- A rise from level to level means the number of laws per level (1, 3, 6) makes the laws matter more as it should.");
            report.Save("Q2_Laws.md");
        }
    }
}
