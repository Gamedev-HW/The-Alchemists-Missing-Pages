# Multiplayer Assignment — The Alchemist's Missing Pages

**Team:** Itay Alexandrov and Lior Shulman

## 1. Type of multiplayer interaction

We chose a competitive online mode, **Potion Race**, using Photon Fusion 2 Shared Mode. Two players enter the same private room and compete to finish the same potion-making level. The first player to correctly brew both potions wins.

The competition is based on the game's existing core mechanics: reading incomplete recipes, deducing preparation instructions and ingredient order, pouring the correct amount of base liquid and mixing the required number of times. There is no combat, interference with the other player's cauldron or change to the original puzzles.

## 2. Gameplay

1. From the level selection menu, select **MULTIPLAYER**.
2. Both players enter the same unique room code (4–12 letters or digits) and select **CREATE / JOIN**.
3. The two players enter the same Photon room. The game waits until both local laboratories are ready.
4. A synchronized three-second countdown starts. Each player then plays the existing Easy level, *The Key That Won't Shine*, in their own laboratory.
5. Each player must correctly brew **Keylight Potion** and **Dewdrop Tonic**, in that order. Wrong potions and explosions still use the original feedback and do not increase the score.
6. The race panel shows the number of correctly brewed potions for both players (0/2, 1/2 or 2/2).
7. The first player whose second completion is accepted by the race coordinator wins. Both players receive the same winner announcement from the replicated race state.
8. Players return to the level menu. To play again, enter a fresh room code. If an opponent leaves before the result is decided, the match is cancelled rather than awarding a win.

The original single-player mode, tutorial, levels, live events and login integration remain available. Multiplayer races do not mark single-player levels as completed or add race results to the single-player Cloud Save statistics.

## 3. Technical implementation

Photon Fusion runs in **Shared Mode**, so each device connects to Photon Cloud rather than a separate dedicated server. Each player keeps their own laboratory, animations, ingredient state and potion judge. There is no need to synchronize every click, ingredient sprite or animation because the participants are solving independent copies of the same puzzle.

There is one replicated `PotionRaceState` NetworkObject in each room. The first player (Shared Mode master client) spawns it and has State Authority over the match data. Both clients send reliable RPCs to that authority.

| Script | Purpose |
|---|---|
| `Assets/Multiplayer/PotionRaceController.cs` | Connects to a private Fusion session, starts the local level, displays match state, sends recipe completion messages and cleans up the runner. |
| `Assets/Multiplayer/PotionRaceState.cs` | NetworkBehaviour with replicated seats, ready flags, countdown, phase, recipe counts and winner. State authority accepts progress and decides a single result. |
| `Assets/Multiplayer/PotionRaceUI.cs` | Builds the room dialog, countdown, two-player score, and result overlay at runtime. |
| `Assets/Scripts/Core/RaceRules.cs` | Independent rules enforcing ready state, valid progress and the winning count. |
| `Assets/Editor/Multiplayer/PotionRaceSetup.cs` | Enables the optional Fusion integration and generates its NetworkObject prefab. |
| `Assets/Scripts/Levels/LevelSession.cs` | Reuses the existing level start/reset logic but separates race play from single-player completion. |
| `Assets/Scripts/Recipes/RecipeBook.cs` | Exposes the successful recipe count; only a successful serving advances the book. |
| `Assets/Login/CloudProgress.cs` | Excludes races from previous single-player playtest statistics. |

```mermaid
flowchart TD
    A[Player 1 local lab] -->|Ready and recipe completion RPC| C[Photon Fusion race coordinator]
    B[Player 2 local lab] -->|Ready and recipe completion RPC| C
    C -->|Replicated countdown, scores and winner| A
    C -->|Replicated countdown, scores and winner| B
```

The race tracks `Waiting → Countdown → Running → Finished`, or `Aborted` if the match cannot continue. The countdown uses Fusion's tick-based timer. Once the winner is stored, additional completion messages cannot change the result. The race code checks that a sender occupies a seat and reports the next expected recipe number; repeated or skipped counts are rejected.

This is a classroom competitive prototype for trusted players, not an anti-cheat tournament service. Each client judges the actual potion locally; a modified client could fabricate completion RPCs. Close finishes are resolved by the first valid finishing message processed by the state authority, so network latency can influence a very close result. An interrupted room is not migrated into a continuing competition.

## 4. Installing and configuring Photon Fusion

The supplied project uses Unity **6000.3.25f1**. The uploaded ZIP does not currently contain the separately distributed Fusion SDK. The new game scripts are behind the `POTIONLAB_FUSION` scripting define until you import it. This keeps the original project compilable while the prerequisite is missing.

1. Create the `multiplayer` Git branch before applying the patch (see section 6).
2. Download **Photon Fusion SDK 2.x** from [Photon's official SDK page](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download). Use a release that supports Unity 6.3 and WebGL. Sign in to Photon if required.
3. In Unity, import the downloaded `.unitypackage` via **Assets > Import Package > Custom Package**. Wait for the import and compilation.
4. On the [Photon Dashboard](https://dashboard.photonengine.com/), create a new app for **Fusion 2**, copy its App ID, and enter it in **Fusion Hub > Welcome** or **Tools > Fusion > Realtime Settings** (App Id Fusion). Both players must use the same App ID.
5. In **Tools > Fusion > Realtime Settings**, select the same Fixed Region on both builds (for example, `eu` if available for the app). Rooms are region-specific. In **Tools > Fusion > NetworkProjectConfig**, ensure **Peer Mode = Single** and that **Assembly-CSharp** is in Assemblies to Weave.
6. Run **Potion Lab > Multiplayer > 1 - Enable Fusion Integration**. Wait for Unity to recompile. This sets the scripting define for desktop and WebGL.
7. Run **Potion Lab > Multiplayer > 2 - Generate Race Prefab**. This creates `Assets/Multiplayer/Resources/PotionRaceState.prefab` with `NetworkObject` and `PotionRaceState`.
8. Inspect the generated prefab. Confirm the NetworkObject is spawnable; in its Shared Mode settings keep **Destroy When State Authority Leaves** enabled, **Allow State Authority Override** disabled and **Is Master Client Object** disabled. In the NetworkProjectConfig Inspector select **Rebuild Object Table** if the prefab is not automatically listed. Verify that `Assets/Multiplayer/Resources/PotionRaceState.prefab` is present in the network prefab list.
9. Open `Assets/Scenes/PotionLab.unity` and press Play. The Multiplayer button is added automatically when the level menu is visible. Do not rebuild the lab scene just for this assignment.
10. For WebGL, confirm the Web build target also has `POTIONLAB_FUSION` in its scripting define symbols. The patch enables Run In Background; keep it enabled. Use the same app settings and build revision for both players.

If a compiler error appears, first check that the actual Fusion **2.x** SDK is imported and that Assembly-CSharp is woven. If the Multiplayer button is missing, check the Console, the scripting define for the active target and that PotionLab is the active game scene. If the room does not connect, check the App ID, fixed region, matching code, available Photon capacity and whether the room is already full.

The existing Login scene may be kept in the build if you use Unity Authentication. The uploaded build settings start directly in PotionLab; for a login-first build, place Login before PotionLab in the build scene list and verify your existing Unity Services project configuration separately.

## 5. Testing checklist

The code and archive have been inspected, but a Unity/Fusion two-client test has not been run in this environment. Complete the following checks in Unity before submission. The additional `RaceRulesTests.cs` contains Edit Mode tests for ready gating, valid progress and the two-recipe winning threshold.

| Test | Expected result | Status |
|---|---|---|
| Open the project without enabling Fusion | The original single-player lab is available. | To verify |
| Launch two instances with the same room code and fixed region | First waits; second joins; no third player can enter a full match. | To verify |
| Both laboratories initialize | Both see a countdown and start the same Easy level. | To verify |
| Brew an incorrect potion or cause an explosion | Original feedback appears and the score stays unchanged. | To verify |
| Brew one correct potion | Both screens agree on that player's 1/2 score. | To verify |
| Brew the second correct potion | The coordinator declares that player the winner; both screens show matching results. | To verify |
| Leave while waiting, counting down or racing | No stuck match; the remaining player sees cancellation if the match was active. | To verify |
| Return to levels, then use a new room code | Lab, progress and network runner reset safely. | To verify |
| Play a regular solo level | No race rules or scoreboard affect solo gameplay; previously saved completion marks remain. | To verify |
| Build WebGL and play in two browsers | Multiplayer works from the hosted itch.io build, not just Unity Editor. | To verify |

For a local test, run the Unity Editor plus a standalone player built from the same branch, or run two separate desktop builds. For the final test, open the published WebGL build in two different browser profiles/devices. Keep both pages active so browser background-tab throttling does not distort the race.

## 6. GitHub and itch.io submission

The assignment requests a separate Git branch for multiplayer when the eventual game is single-player.

In the existing local repository (first commit or stash other work, if any):

```powershell
git switch main
git pull --ff-only origin main
git switch -c multiplayer
```

Extract the supplied patch ZIP into the Unity project root (the folder containing Assets, Packages and ProjectSettings); accept overwrites for its listed files. Import Fusion and generate the prefab using section 4. Verify that the changes, SDK, required project configuration, network prefab and .meta files are included in Git. Do not commit Library, Temp, builds, access tokens or account passwords.

```powershell
git status
git add Assets Packages ProjectSettings README.md Multiplayer_Assignment.md
git commit -m "Add Photon Fusion two-player potion race"
git push -u origin multiplayer
```

Build the **multiplayer** branch for WebGL, zip the built output (the root must contain index.html), and publish it on a separate itch.io project, rather than overwriting the existing single-player upload.

Add the actual multiplayer itch.io URL to the README in this branch and to this assignment document. Add the multiplayer branch URL to the itch.io description:

- Existing game: <https://gamedev-hw.itch.io/the-alchemists-missing-pages>
- GitHub multiplayer branch (planned, after push): <https://github.com/Gamedev-HW/The-Alchemists-Missing-Pages/tree/multiplayer>
- Multiplayer itch.io: **add the actual URL after publishing the new build**.

This ensures that the playable game and source code link to each other as required. The links to the new branch and build are submission steps; neither has been published by this patch.

## 7. Suggested itch.io description

**The Alchemist's Missing Pages — Potion Race**

Challenge a friend to a two-player alchemy race! Read the damaged recipe book, prepare magical ingredients and correctly brew two potions before your opponent. Wrong potions do not count, so deduction and accuracy matter as much as speed.

**Controls:** Click/tap to select ingredients and interact. Use the existing SLICE, HEAT, TO THE POT, POUR/STOP, MIX and SERVE actions. Open the book from the lectern. From the level menu, click Multiplayer, then enter the same room code as your friend.

**Source code:** https://github.com/Gamedev-HW/The-Alchemists-Missing-Pages/tree/multiplayer

## 8. References

- [Photon Fusion 2 SDK](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download)
- [Shared Mode setup](https://doc.photonengine.com/fusion/v2/tutorials/shared-mode-basics/1-getting-started)
- [NetworkRunner](https://doc.photonengine.com/fusion/v2/manual/network-runner)
- [NetworkObject and prefab registration](https://doc.photonengine.com/fusion/v2/manual/network-object)
- [Remote Procedure Calls](https://doc.photonengine.com/fusion/2-shared/manual/data-transfer/rpcs)
- [TickTimer](https://doc.photonengine.com/fusion/v2/manual/fusion-types/ticktimer)
- [WebGL Shared Mode sample](https://doc.photonengine.com/fusion/v2/technical-samples/fusion-webgl)
