using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// Q1: What pour speed (PourBaseLiquid.pourSpeed, now 0.3 of the gauge per second) lets a player with a normal
    /// reaction time stop inside the silver band 85-95% of the time - a skill to watch, not a coin toss and not a gift?
    ///
    /// The ApprenticeBot pours again and again in the Easy level, at five speeds, as two kinds of player (focused on a
    /// PC, casual on a phone). It presses STOP a reaction time after the liquid reaches the band. The test counts how
    /// many pours end inside the band.
    /// </summary>
    public class Q1_PourSpeedTests : PlaytestFixture
    {
        static readonly float[] Speeds = { 0.3f, 0.45f, 0.6f, 0.75f, 0.9f };
        const int PoursPerSetting = 20;
        const float TargetHitRate = 0.9f;

        [UnityTest, Timeout(OneHour), Category("Playtest")]
        public IEnumerator PourSpeed_ForTheSilverBand()
        {
            LevelData easy = lab.LevelOf("Easy");
            RecipeData recipe = easy.recipes[0];
            float current = Tuning.Get(lab.Pour, "pourSpeed");

            var report = new PlaytestReport("Q1 - Pour speed",
                "What pourSpeed lets a player with a normal reaction time stop inside the silver band 85-95% of the time?");
            report.Line($"Silver band: {PlaytestReport.Format(recipe.pourMin)} to {PlaytestReport.Format(recipe.pourMax)} of the gauge. " +
                        $"The game's pourSpeed now: {PlaytestReport.Format(current)}. Bot: ApprenticeBot, {PoursPerSetting} pours per row; " +
                        "it presses STOP one reaction time after the liquid reaches the band.");
            report.Table("Player", "Reaction time (s)", "pourSpeed", "In the band", "Too much", "Level reached: avg (min-max)");

            HumanTiming[] players = { HumanTiming.Focused(11), HumanTiming.Casual(12) };
            var answers = new List<string>();
            foreach (HumanTiming player in players)
            {
                float fastestGood = -1f;
                bool allGoodSoFar = true;
                foreach (float speed in Speeds)
                {
                    Tuning.Set(lab.Pour, "pourSpeed", speed);
                    var bot = new ApprenticeBot(lab, hands, recorder, player, true, 21);
                    var levels = new List<float>();
                    int inBand = 0;
                    int tooMuch = 0;
                    for (int i = 0; i < PoursPerSetting; i++)
                    {
                        yield return StartLevel(easy);   // restarting the level empties the cauldron
                        yield return bot.PourIntoBand(recipe);
                        Assert.IsFalse(bot.GaveUp, bot.GaveUpReason);
                        float level = lab.Cauldron.Level;
                        levels.Add(level);
                        if (level > recipe.pourMax) tooMuch++;
                        else if (level >= recipe.pourMin) inBand++;
                    }
                    report.Row(player.Name, $"{PlaytestReport.Format(player.ReactionMean)} ± {PlaytestReport.Format(player.ReactionSpread)}",
                        speed, PlaytestReport.Percent(inBand, PoursPerSetting), PlaytestReport.Percent(tooMuch, PoursPerSetting),
                        PlaytestReport.Spread(levels));
                    allGoodSoFar &= inBand >= TargetHitRate * PoursPerSetting;
                    if (allGoodSoFar) fastestGood = speed;
                }
                answers.Add(fastestGood > 0f
                    ? $"- {player.Name}: up to pourSpeed {PlaytestReport.Format(fastestGood)} it stays at least {TargetHitRate:P0} in the band."
                    : $"- {player.Name}: even the slowest speed tried misses the band more than {1f - TargetHitRate:P0} of the time.");
            }
            Tuning.Set(lab.Pour, "pourSpeed", current);

            report.Line();
            report.Line("**First answer:**");
            foreach (string answer in answers) report.Line(answer);
            report.Line("- A speed where the focused player always hits but the casual one sometimes misses keeps the pour a small skill.");
            report.Save("Q1_PourSpeed.md");
        }
    }
}
