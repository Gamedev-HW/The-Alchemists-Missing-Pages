using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// Q3: How long does each level take a player who knows what to do, and does it grow from level to level?
    /// Target: the tutorial within about 1.5 minutes, then longer each level, the Hard level within about 5 minutes -
    /// the parameters behind it are the number of recipes and ingredients per level and the length of each action.
    ///
    /// The ApprenticeBot reads the recipe and the laws and plays every level to the end with a focused player's timing.
    /// It is also a check: someone who follows the book and the laws must never see an explosion.
    /// </summary>
    public class Q3_LevelLengthTests : PlaytestFixture
    {
        static readonly string[] Difficulties = { "Tutorial", "Easy", "Medium", "Hard" };
        const int RunsPerLevel = 4;
        const float SecondsLimit = 15f * 60f;

        [UnityTest, Timeout(OneHour), Category("Playtest")]
        public IEnumerator LevelLength_ForAPlayerWhoKnowsWhatToDo()
        {
            var report = new PlaytestReport("Q3 - Level length",
                "How long does each level take a player who knows what to do, and does it grow from level to level?");
            report.Line($"Bot: ApprenticeBot that reads the recipe and the laws, focused timing, {RunsPerLevel} runs per level.");
            report.Table("Level", "Recipes", "Ingredients", "Time in s: avg (min-max)", "Button presses: avg", "Pours past the band",
                "Explosions", "Completed");

            var averages = new List<string>();
            var problems = new List<string>();
            foreach (string difficulty in Difficulties)
            {
                var seconds = new List<float>();
                var presses = new List<int>();
                int pourMisses = 0;
                int explosions = 0;
                int completed = 0;
                LevelData level = null;
                for (int run = 0; run < RunsPerLevel; run++)
                {
                    yield return StartFresh(difficulty);
                    level = lab.Level;
                    var bot = new ApprenticeBot(lab, hands, recorder, HumanTiming.Focused(300 + run), true, 400 + run);
                    yield return bot.PlayLevel(SecondsLimit);

                    pourMisses += bot.Results.Sum(result => result.PourMisses);
                    explosions += recorder.Explosions;
                    if (!recorder.LevelCompleted)
                    {
                        problems.Add($"{bot.Name} couldn't finish {difficulty}: {bot.GaveUpReason}");
                        continue;
                    }
                    seconds.Add(recorder.LevelSeconds);
                    presses.Add(recorder.ButtonPresses);
                    completed++;
                }
                int ingredients = level.recipes.Sum(recipe => recipe.steps.Count);
                report.Row(difficulty, level.recipes.Count, ingredients, PlaytestReport.Spread(seconds),
                    presses.Count > 0 ? PlaytestReport.Format((float)presses.Average()) : "-", pourMisses, explosions,
                    $"{completed}/{RunsPerLevel}");
                if (seconds.Count > 0) averages.Add($"{difficulty} {PlaytestReport.Format(seconds.Average() / 60f)} min");
                if (explosions > 0) problems.Add($"Following the book and the laws, {difficulty} still exploded {explosions} times.");
            }

            report.Line();
            report.Line("**First answer:** average time per level for a player who knows what to do: " + string.Join(", ", averages) + ".");
            report.Line("- A new player needs longer (reading, experimenting): Q2 shows what skipping the laws adds.");
            foreach (string problem in problems) report.Line("- PROBLEM: " + problem);
            report.Save("Q3_LevelLength.md");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
