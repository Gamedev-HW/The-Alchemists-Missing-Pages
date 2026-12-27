#if POTIONLAB_FUSION
using Fusion;

// The first peer owns this single network object. Everyone reads the same race state;
// only that peer can change it, so the winner cannot differ between the two screens.
namespace PotionLab.Multiplayer
{
    public class PotionRaceState : NetworkBehaviour
    {
        public const int RequiredPotions = RaceRules.RequiredPotions;
        public static PotionRaceState Active { get; private set; }

        [Networked] public RacePhase Phase { get; private set; }
        [Networked] public PlayerRef First { get; private set; }
        [Networked] public PlayerRef Second { get; private set; }
        [Networked] public NetworkBool FirstReady { get; private set; }
        [Networked] public NetworkBool SecondReady { get; private set; }
        [Networked] public int FirstProgress { get; private set; }
        [Networked] public int SecondProgress { get; private set; }
        [Networked] public TickTimer Countdown { get; private set; }
        [Networked] public PlayerRef Winner { get; private set; }

        public override void Spawned()
        {
            Active = this;
            if (!Object.HasStateAuthority) return;
            First = Runner.LocalPlayer;
            Second = PlayerRef.None;
            Winner = PlayerRef.None;
            Phase = RacePhase.Waiting;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Active == this) Active = null;
        }

        public bool HasSeat(PlayerRef player) =>
            player != PlayerRef.None && (player == First || player == Second);

        public int Progress(PlayerRef player) =>
            player == First ? FirstProgress : player == Second ? SecondProgress : 0;

        public PlayerRef Opponent(PlayerRef player) => player == First ? Second : First;

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority || Phase == RacePhase.Finished || Phase == RacePhase.Aborted) return;

            bool firstPresent = false;
            bool secondPresent = false;
            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                if (player == First) firstPresent = true;
                else if (Second == PlayerRef.None)
                {
                    Second = player;
                    // The match is private and cannot accept a replacement during play.
                    Runner.SessionInfo.IsOpen = false;
                }

                if (Second != PlayerRef.None && player == Second) secondPresent = true;
            }

            if (!firstPresent || (Second != PlayerRef.None && !secondPresent))
            {
                Phase = RacePhase.Aborted;
                return;
            }

            // Start only once both clients actually loaded the same level.
            if (Phase == RacePhase.Waiting && RaceRules.CanStart(Second != PlayerRef.None, FirstReady, SecondReady))
            {
                Countdown = TickTimer.CreateFromSeconds(Runner, 3f);
                Phase = RacePhase.Countdown;
            }
            else if (Phase == RacePhase.Countdown && Countdown.Expired(Runner))
            {
                Phase = RacePhase.Running;
            }
        }

        // RPC sender identity is supplied by Fusion, never typed in by the client.
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_Ready(RpcInfo info = default)
        {
            if (Phase != RacePhase.Waiting) return;
            if (info.Source == First) FirstReady = true;
            else if (info.Source == Second && Second != PlayerRef.None) SecondReady = true;
        }

        // Local recipe validation still uses the original PotionJudge. The state owner
        // accepts only the next successful recipe and permanently records the first finisher.
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_PotionCompleted(int total, RpcInfo info = default)
        {
            if (!RaceRules.AcceptProgress(Phase, HasSeat(info.Source), Progress(info.Source), total)) return;

            if (info.Source == First) FirstProgress = total;
            else SecondProgress = total;

            if (RaceRules.IsWinner(total))
            {
                Winner = info.Source;
                Phase = RacePhase.Finished;
            }
        }
    }
}
#endif
