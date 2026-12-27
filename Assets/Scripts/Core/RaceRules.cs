namespace PotionLab
{
    public enum RacePhase { Waiting, Countdown, Running, Finished, Aborted }

    // Pure rules shared by the Fusion coordinator and Edit Mode tests.
    public static class RaceRules
    {
        public const int RequiredPotions = 2;

        public static bool CanStart(bool bothSeated, bool firstReady, bool secondReady) =>
            bothSeated && firstReady && secondReady;

        // Reject duplicate, skipped, out-of-range and post-match reports.
        public static bool AcceptProgress(RacePhase phase, bool hasSeat, int previous, int reported) =>
            phase == RacePhase.Running && hasSeat && previous >= 0 &&
            previous < RequiredPotions && reported == previous + 1;

        public static bool IsWinner(int progress) => progress == RequiredPotions;
    }
}
