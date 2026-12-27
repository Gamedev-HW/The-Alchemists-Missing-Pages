#if POTIONLAB_FUSION
using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PotionLab.Multiplayer
{
    // Installs into the existing generated PotionLab scene, including when reached from Login.
    // No scene YAML changes or networked copies of the single-player lab are needed.
    public class PotionRaceController : MonoBehaviour
    {
        const string PrefabPath = "PotionRaceState";
        const string RoomPrefix = "potion-race-v1-";
        const float CoordinatorTimeout = 20f;

        LevelSession session;
        RecipeBook book;
        LevelMenuView menu;
        RecipeBookView bookView;
        JournalView journal;
        BackButton backButton;
        LevelData raceLevel;
        PotionRaceUI ui;
        NetworkRunner runner;
        bool connecting, leaving, prepared, ended, sawState, destroyed;
        int reported;
        int localFinal, remoteFinal;
        float connectedAt;
        string roomCode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        static void Install(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "PotionLab" || FindFirstObjectByType<PotionRaceController>() != null) return;
            if (FindFirstObjectByType<LevelSession>() != null)
                new GameObject("Potion Race").AddComponent<PotionRaceController>();
        }

        void Awake()
        {
            session = FindFirstObjectByType<LevelSession>();
            book = FindFirstObjectByType<RecipeBook>();
            menu = FindFirstObjectByType<LevelMenuView>();
            bookView = FindFirstObjectByType<RecipeBookView>();
            journal = FindFirstObjectByType<JournalView>();
            backButton = FindFirstObjectByType<BackButton>();
            raceLevel = session.Levels.FirstOrDefault(level => level != null && level.name == "1_Easy");
            ui = new PotionRaceUI(transform, OpenLobby, Connect, Leave);
            Application.runInBackground = true;
        }

        void OpenLobby()
        {
            if (runner != null || connecting || leaving || !session.CanStart) return;
            ui.ShowLobby("Brew both Easy recipes before your opponent. Enter the same room code on both devices.");
            BlockBack(true);
        }

        async void Connect(string input)
        {
            if (connecting || leaving || runner != null) return;
            string code = input.Trim().ToUpperInvariant();
            if (code.Length < 4 || code.Length > 12 || code.Any(c => !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9')))
            {
                ui.ShowLobby("Use 4-12 English letters or digits for the room code.");
                return;
            }

            var prefab = Resources.Load<NetworkObject>(PrefabPath);
            if (prefab == null || raceLevel == null || raceLevel.recipes.Count != PotionRaceState.RequiredPotions ||
                raceLevel.recipes.Any(recipe => recipe == null) || raceLevel.guided)
            {
                ui.ShowLobby("Multiplayer setup is incomplete. Generate the Fusion prefab and check the Easy level.");
                return;
            }

            connecting = true;
            roomCode = code;
            ui.ShowMessage("Connecting", "Room: " + code + "\nConnecting to Photon Cloud...", false);
            var go = new GameObject("Fusion Race Runner");
            runner = go.AddComponent<NetworkRunner>();
            runner.ProvideInput = false;
            var sceneManager = go.AddComponent<NetworkSceneManagerDefault>();

            try
            {
                // The lab is a local Unity scene. Fusion only replicates the race coordinator.
                var result = await runner.StartGame(new StartGameArgs
                {
                    GameMode = GameMode.Shared,
                    SessionName = RoomPrefix + code,
                    PlayerCount = 2,
                    IsVisible = false,
                    IsOpen = true,
                    EnableClientSessionCreation = true,
                    SceneManager = sceneManager
                });
                if (destroyed) return;
                if (!result.Ok)
                {
                    await ReleaseRunner();
                    ui.ShowLobby("Could not join the room: " + result.ShutdownReason + ". Check the App ID, region or room code.");
                    return;
                }

                connectedAt = Time.unscaledTime;
                // The first player in the private room creates the replicated race object.
                if (runner.IsSharedModeMasterClient && runner.Spawn(prefab, Vector3.zero, Quaternion.identity) == null)
                    throw new InvalidOperationException("Race prefab did not spawn. Rebuild the Fusion Object Table.");
                ui.ShowMessage("Waiting for opponent", "Room: " + code + "\nShare this code with the other player.", true);
            }
            catch (Exception e)
            {
                if (destroyed) return;
                Debug.LogWarning("[Potion Race] " + e);
                await ReleaseRunner();
                if (!destroyed) ui.ShowLobby("Connection failed. Check Photon setup and try again.");
            }
            finally { connecting = false; }
        }

        void Update()
        {
            if (destroyed) return;
            ui.SetLaunchVisible(!connecting && !leaving && runner == null && !ui.ModalOpen && menu.IsOpen && session.CanStart);
            if (connecting || leaving || ended || runner == null) return;
            if (!runner.IsRunning)
            {
                Finish("Disconnected", "The connection was lost. This match has no winner.");
                return;
            }

            var state = PotionRaceState.Active;
            if (state == null || state.Runner != runner)
            {
                if (sawState || Time.unscaledTime - connectedAt > CoordinatorTimeout)
                    Finish("Match unavailable", "The race coordinator disappeared or did not load. Return to levels and try a new room.");
                return;
            }

            sawState = true;
            if (prepared && runner.ActivePlayers.Count() < 2 && state.Phase != RacePhase.Finished)
            {
                Finish("Match cancelled", "Your opponent left. No winner was declared.");
                return;
            }
            PlayerRef me = runner.LocalPlayer;
            if (state.HasSeat(me))
            {
                localFinal = state.Progress(me);
                remoteFinal = state.Progress(state.Opponent(me));
            }

            if (state.Phase == RacePhase.Aborted)
            {
                Finish("Match cancelled", "Your opponent left. No winner was declared.");
                return;
            }
            if (state.Phase == RacePhase.Finished)
            {
                Finish(state.Winner == me ? "You won!" : "Your opponent won!",
                    $"You: {localFinal}/2   Opponent: {remoteFinal}/2");
                return;
            }

            // Wait for a second player before touching the existing solo lab.
            if (state.Second == PlayerRef.None || !state.HasSeat(me))
            {
                ui.ShowMessage("Waiting for opponent", "Room: " + roomCode +
                    "\nShare this code with the other player.", true);
                return;
            }

            if (!prepared)
            {
                if (!session.CanStart) return;
                if (journal != null) journal.Clear();
                if (!session.BeginRace(raceLevel)) return;
                prepared = true;
                menu.Close();
                if (bookView != null) bookView.Close();
                // Both peers must be prepared before the shared countdown begins.
                state.RPC_Ready();
            }

            if (state.Phase == RacePhase.Waiting)
            {
                ui.ShowMessage("Preparing the lab", "Waiting for both players to be ready...", true);
                return;
            }
            if (state.Phase == RacePhase.Countdown)
            {
                float seconds = state.Countdown.RemainingTime(runner) ?? 0f;
                ui.ShowMessage("Get ready!", $"The potion race starts in {Mathf.Max(1, Mathf.CeilToInt(seconds))}...", true);
                return;
            }

            if (state.Phase != RacePhase.Running) return;

            // Book.Advance is called only after the existing recipe checker accepts a potion.
            // Send each completion once; Fusion reliably delivers it to the race state owner.
            while (reported < book.CompletedCount && reported < PotionRaceState.RequiredPotions)
            {
                reported++;
                state.RPC_PotionCompleted(reported);
            }
            if (reported == PotionRaceState.RequiredPotions)
            {
                ui.ShowMessage("Both potions brewed!", "Waiting for the official race result...", true);
                return;
            }

            BlockBack(false);
            ui.ShowRace(localFinal, remoteFinal);
        }

        void Finish(string title, string detail)
        {
            ended = true;
            BlockBack(true);
            ui.ShowMessage(title, detail, true, "Return to levels");
        }

        // The UI overlay blocks pointer input during countdown/results; this also blocks Esc.
        void BlockBack(bool block)
        {
            if (backButton != null) backButton.enabled = !block;
        }

        async void Leave()
        {
            if (connecting || leaving) return;
            leaving = true;
            ended = true;
            BlockBack(true);
            ui.ShowMessage("Leaving", "Returning to the level menu...", false);
            await ReleaseRunner();
            if (!destroyed) StartCoroutine(ReturnToMenu());
        }

        IEnumerator ReturnToMenu()
        {
            // An in-flight pour/spell finishes normally before the lab is cleared.
            while (!session.EndRace() || !session.CanStart) yield return null;
            if (prepared && journal != null) journal.Clear();
            if (bookView != null) bookView.Close();
            menu.Open();
            prepared = ended = sawState = leaving = false;
            reported = localFinal = remoteFinal = 0;
            BlockBack(false);
            ui.HideModal();
        }

        async Task ReleaseRunner()
        {
            var old = runner;
            runner = null;
            if (old == null) return;
            try { await old.Shutdown(); }
            catch (Exception e) { Debug.LogWarning("[Potion Race] Shutdown: " + e.Message); }
            finally { if (old != null) Destroy(old.gameObject); }
        }

        void OnDestroy()
        {
            destroyed = true;
            _ = ReleaseRunner();
        }
    }
}
#endif
