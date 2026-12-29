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

## Multiplayer Gameplay

[Watch the gameplay video](https://github.com/Gamedev-HW/The-Alchemists-Missing-Pages/blob/multiplayer/WhatsApp%20Video%202026-12-27%20at%2022.07.59.mp4)

## Itch.io Link

https://gamedev-hw.itch.io/the-alchemists-missing-pages-multiplayer
