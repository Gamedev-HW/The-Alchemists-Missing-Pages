using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// Q5: Is the tutorial really forced? A player who clicks at random must still finish it, with no failed potion and
    /// no explosion - and how long does that take, next to a player who follows the arrow?
    /// Target: the random clicker always finishes with zero failures; the arrow-follower within about 1.5 minutes.
    /// The parameters behind it are the guided pour's speed and how many steps the tutorial recipe has.
    ///
    /// The RandomBot clicks anything at random; only the clicks the tutorial allows (ClickGate) get through.
    /// The ApprenticeBot does exactly what the recipe (and so the arrow) asks.
    /// </summary>
    public class Q5_TutorialTests : PlaytestFixture
    {
        const int RandomRuns = 5;
        const int ApprenticeRuns = 3;
        const float SecondsLimit = 20f * 60f;

        [UnityTest, Timeout(OneHour), Category("Playtest")]
        public IEnumerator Tutorial_IsForcedEvenForRandomClicks()
        {
            var report = new PlaytestReport("Q5 - The forced tutorial",
                "Does a player who clicks at random always finish the tutorial with no failure, and how long does it take next to one who follows the arrow?");
            report.Table("Player", "Finished", "Time in s: avg (min-max)", "Clicks: avg", "Refused by the tutorial: avg",
                "Failed potions", "Explosions");

            var problems = new List<string>();

            var randomSeconds = new List<float>();
            var randomClicks = new List<int>();
            var randomRefused = new List<int>();
            int randomFinished = 0, randomFailed = 0, randomExplosions = 0;
            for (int run = 0; run < RandomRuns; run++)
            {
                yield return StartFresh("Tutorial");
                var bot = new RandomBot(lab, hands, recorder, 600 + run);
                yield return bot.PlayLevel(SecondsLimit);
                Collect(recorder.LevelCompleted, randomSeconds, randomClicks, randomRefused);
                if (recorder.LevelCompleted) randomFinished++;
                else problems.Add($"RandomBot run {run} didn't finish the tutorial in {SecondsLimit / 60f:0} minutes.");
                randomFailed += recorder.Failed;
                randomExplosions += recorder.Explosions;
            }
            report.Row("RandomBot", $"{randomFinished}/{RandomRuns}", PlaytestReport.Spread(randomSeconds),
                Average(randomClicks), Average(randomRefused), randomFailed, randomExplosions);
            if (randomFailed > 0) problems.Add($"Random clicks failed {randomFailed} potions in the tutorial: it isn't fully forced.");

            var followerSeconds = new List<float>();
            var followerClicks = new List<int>();
            var followerRefused = new List<int>();
            int followerFinished = 0, followerFailed = 0, followerExplosions = 0;
            for (int run = 0; run < ApprenticeRuns; run++)
            {
                yield return StartFresh("Tutorial");
                var bot = new ApprenticeBot(lab, hands, recorder, HumanTiming.Focused(700 + run), true, 800 + run);
                yield return bot.PlayLevel(SecondsLimit);
                Collect(recorder.LevelCompleted, followerSeconds, followerClicks, followerRefused);
                if (recorder.LevelCompleted) followerFinished++;
                else problems.Add($"ApprenticeBot run {run} didn't finish the tutorial: {bot.GaveUpReason}");
                followerFailed += recorder.Failed;
                followerExplosions += recorder.Explosions;
            }
            report.Row("ApprenticeBot (follows the arrow)", $"{followerFinished}/{ApprenticeRuns}", PlaytestReport.Spread(followerSeconds),
                Average(followerClicks), Average(followerRefused), followerFailed, followerExplosions);

            report.Line();
            report.Line($"**First answer:** random clicking finished {randomFinished}/{RandomRuns} runs with {randomFailed} failed potions and " +
                        $"{randomExplosions} explosions; it took {Minutes(randomSeconds)} against {Minutes(followerSeconds)} for the arrow-follower.");
            report.Line("- Every refused click is one the tutorial blocked: the arrow shakes and the student says to follow it.");
            foreach (string problem in problems) report.Line("- PROBLEM: " + problem);
            report.Save("Q5_Tutorial.md");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        void Collect(bool finished, List<float> seconds, List<int> clicks, List<int> refused)
        {
            if (finished) seconds.Add(recorder.LevelSeconds);
            clicks.Add(hands.Clicks);
            refused.Add(recorder.RefusedClicks);
        }

        static string Average(List<int> values)
        {
            return values.Count > 0 ? PlaytestReport.Format((float)values.Average()) : "-";
        }

        static string Minutes(List<float> seconds)
        {
            return seconds.Count > 0 ? PlaytestReport.Format(seconds.Average() / 60f) + " min" : "-";
        }
    }
}
