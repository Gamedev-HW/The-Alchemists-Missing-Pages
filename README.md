# The Alchemist's Missing Pages — 2D Puzzle Game

Explore the secrets of potion-making through an ancient spellbook with missing pages. Experiment with magical ingredients, observe their reactions, and reconstruct the correct brewing sequences through deduction and trial and error.

**Team:** Itay Alexandrov (איתי אלכסנדרוב) and Lior Shulman (ליאור שולמן).

[Play on itch.io](https://gamedev-hw.itch.io/the-alchemists-missing-pages) · [Interactive Twine story](https://gamedev-hw.github.io/The-Alchemists-Missing-Pages/story.html) · [Gameplay video](https://youtu.be/koTAmfx9TD0)

## Multiplayer assignment — Potion Race

The competitive multiplayer extension uses Photon Fusion 2 Shared Mode. Two players join a private room, brew the same two Easy-level recipes and race to finish first. Both clients see the shared countdown, scores and winner. Solo gameplay remains available.

[Multiplayer design, setup, testing and submission instructions](Multiplayer_Assignment.md)

[GitHub multiplayer branch (after push)](https://github.com/Gamedev-HW/The-Alchemists-Missing-Pages/tree/multiplayer) · **Multiplayer itch.io build: add the published URL here.**

The separately distributed Fusion SDK and a Fusion App ID are required before enabling this mode. Follow the setup steps in the linked document.

## 1. Game concept and core loop

The player is an alchemy student learning to brew potions from a damaged recipe book. Missing preparation instructions, ingredient ordering clues and stirring counts turn brewing into a deduction puzzle. The journal records feedback from experiments, allowing the player to refine subsequent attempts.

1. Choose a level and read the recipe and Laws of the Cauldron.
2. Pour base liquid to the silver band on the gauge.
3. Select ingredients from the shelf and prepare them using SLICE and/or HEAT.
4. Send ingredients TO THE POT in the correct order.
5. MIX the potion the required number of times and SERVE it.
6. Learn from mistakes or advance to the next recipe on success.
7. Complete all recipes in the selected level to earn its completion mark.

The tutorial explicitly guides the player; the remaining levels require independent experimentation. All regular levels are selectable without unlocking them sequentially.

## 2. Requirements and setup

- Unity **6000.3.25f1** (recorded in ProjectSettings/ProjectVersion.txt).
- Universal Render Pipeline 17.3.0, Input System 1.20.0 and Unity Test Framework 1.6.0; dependencies are declared in `Packages/manifest.json`.
- Install the Unity build support module for the desired target (WebGL, desktop or Android).

Open the repository folder in Unity Hub, wait for imports, open `Assets/Scenes/PotionLab.unity`, and press Play.

### Rebuilding the scene

The custom **Potion Lab** editor menu provides these commands:

1. **1 - Set Up Assets**: import art, slice sprite sheets, create tutorial icons, build animation data and create missing ingredient/recipe/level assets.
2. **2 - Build the Level Scene**: construct the laboratory scene and wire its components.
3. **3 - Configure Player Settings (PC + Android)**: configure desktop and landscape Android settings.
4. **Validate Levels**: check level definitions for configuration errors.
5. **Add Live Ops to the Open Scene**: add the live configuration system to an existing scene.


## 3. Controls

| Input | Action |
|---|---|
| Left click / touch | Select ingredients, interact with world objects and UI |
| Recipe book / lectern | Read recipe instructions and ingredient-order laws |
| SLICE / HEAT | Prepare the held ingredient when supported |
| TO THE POT | Add the held ingredient to the cauldron |
| POUR / STOP | Start and stop pouring base liquid |
| MIX | Stir once |
| SERVE | Evaluate the current potion |
| Esc / Back | Context-dependent back navigation |

The game is pointer-driven, with no WASD movement. The action bar changes according to the current selection and brewing state.

## 4. Walkthrough and level progression

All four regular levels share the same laboratory. Their data defines the available shelf ingredients, ordering laws, recipes and tutorial behavior.

| Level | Difficulty | Shelf items | Laws | Recipes |
|---|---|---:|---:|---|
| The First Spark | Tutorial | 2 | 0 | Silver Spark |
| The Key That Won't Shine | Easy | 4 | 1 | Keylight Potion; Dewdrop Tonic |
| Two Experiments, One Conclusion | Medium | 8 | 3 | Deep Blue Dye; Frostlight Draught |
| The Recipe on the Last Page | Hard | 12 | 6 | Last Page Elixir; Dragonfire Seal |

These are the default definitions in `SampleLevels.cs`: seven regular recipes in total. Existing ScriptableObject assets can be customized in the Inspector.

### Tutorial walkthrough (spoiler)

The First Spark teaches the controls using arrows and a click gate. Open and close the book, pour to the silver band (the guided pour stops automatically), heat Silver Dew and add it, slice Moonstone and add it, mix twice and serve. Later levels hide parts of the recipe and remove the forced guidance.

### Laws of the Cauldron

A law such as `nightbell > moonstone` means Nightbell Leaves must precede Moonstone when both are used. Adding the pair in the forbidden order causes an immediate mishap/explosion rather than waiting for SERVE. These laws provide clues for reconstructing missing recipe order. The final judge separately checks the complete recipe order.

### Success and failure

`PotionJudge` reports the first detected error: liquid quantity, missing ingredient, preparation, extra ingredient, repetition, order or stirring count. A failed serving attempt clears the cauldron after feedback; a successful one fills the vial, celebrates and advances the recipe book. Completing its last recipe triggers the level-complete flow. Completion is saved locally using `PlayerPrefs`; it does not lock other levels.

## 5. Physics and interaction

The game uses 2D collision queries rather than a physics-driven movement puzzle. `GameInput` abstracts mouse/touch input; `WorldPointer` converts screen coordinates to world coordinates and uses `Physics2D.OverlapPoint` to locate clickable colliders. UI clicks are kept separate from world interactions. `IClickable` and `IHoverable` allow different objects to respond to the same pointer system.

Ingredient motion, pouring, spell beams and character reactions use scripted animations/coroutines. They are not a 3D Rigidbody or Terrain simulation.

## 6. Project structure

```text
Assets/
  Art/                     # Laboratory, ingredients, character and effects
  Editor/
    PotionLabMenu.cs        # Editor commands
    Data/                  # Game assets, sample levels, validation
    Import/                # Art import and sprite slicing
    Scene/                 # Scene construction and wiring
    Build/                 # Platform settings
  Scenes/PotionLab.unity
  Scripts/
    Actions/               # Brewing commands and action runner
    Animation/             # Frame-based animation
    Cauldron/              # Liquid, kettle, vial, gauge, ordering laws
    Core/                  # Pure recipe, law, tutorial and validation logic
    Effects/               # Spell beams, explosions, camera shake, room mood
    Events/                # ScriptableObject event channels
    Game/                  # Workbench and welcome message
    Ingredients/           # Ingredient data and held/shelf objects
    Input/                 # Mouse, touch and back navigation
    Levels/                # Level data, session, shelf and progress
    LiveOps/               # Remote configuration and event factories
    Platform/              # Display, cursor and mobile behavior
    Recipes/               # Recipe assets, book and checker
    Student/               # Character animation
    Tutorial/              # Guided tutorial, arrow and click gate
    UI/                    # Menus, journal, recipe book and action bar
  Tests/EditMode/           # Core logic tests
LiveOps/live-config.json
Packages/
ProjectSettings/
.github/workflows/linter.yml
story.html
The Alchemist_s Missing Pages.twee
formal-elements.md
dramatic-elements.md
Level_Design.md
Market_Research.md
```

## 7. Visual design and gameplay systems

### Data-driven brewing

`IngredientData`, `RecipeData` and `LevelData` are ScriptableObject assets. Ingredients define identity, sprites and permitted preparation; recipes define the liquid range, ordered ingredient steps, preparation flags, stirring count and potion color. Levels define their shelf, laws and recipe list. This allows content changes without rewriting the action scripts.

`Workbench` owns the held ingredient. `Prep` represents raw, sliced, heated or combined preparation. `Cauldron` stores liquid, ingredients and mixing state. `RecipeChecker` converts Unity-facing data into core representations for `PotionJudge`, a stateless validator that returns a typed verdict and message.

### Action execution and feedback

`BrewAction` provides the coroutine-based action abstraction. `ActionRunner` serializes actions to prevent simultaneous spells or pours. `PickUpIngredient`, `PutIngredientBack`, `PrepSpellAction`, `DropIntoCauldron`, `PourBaseLiquid`, `MixPotion` and `ServePotion` implement the individual operations. Character animations, potion colors, spell effects, explosions, speech and journal entries communicate results.

### Tutorial and level management

`TutorialPlanner` derives guide steps from the first recipe. `TutorialProgress` uses a `BrewSnapshot` to track actual progress. `GuidedTutorial` updates the arrow and `ClickGate`, restricts clicks and controls guided pouring. `LevelSession` resets the laboratory, loads recipes and raises level events. `LevelProgress` stores completion marks, and the level menu and completion panel display progression.

### Live Ops — dynamic configuration

`LiveConfigLoader` requests the JSON at the repository's raw GitHub URL on startup using `UnityWebRequest` (five-second timeout by default). A valid online response is cached in `PlayerPrefs`. If downloading or parsing fails, it tries the saved copy, then the built-in configuration, then an empty default. `LiveEventDirector` selects the first active event using UTC dates (exclusive end time). `LiveLevelFactory` and `LiveRecipeFactory` construct the special level and recipe, which appear in the level menu. The event can change the shelf, laws, recipe, room tint and success message without a new build.

The supplied version-3 configuration contains:

| Event | UTC availability | Potion |
|---|---|---|
| Winter Solstice | 21 Dec 2026 – 23 Dec 2026 (exclusive) | Solstice Ember Brew |
| Full Moon Night | 23 Nov 2026 – 15 Jan 2027 (exclusive) | Silver Moon Draught |

The dates overlap; the first matching entry wins, so Winter Solstice takes precedence during its window. To test an event, set `pretendDate` on `LiveEventDirector` in the Inspector, for example `2026-12-21`. Clear it afterward. Edit and publish `LiveOps/live-config.json` to change the online event; restart the game to fetch it. The configuration is fetched at startup, not continuously polled.

## 8. Architecture and class relationships (UML)

```mermaid
classDiagram
    BrewAction <|-- ButtonAction
    BrewAction <|-- PickUpIngredient
    BrewAction <|-- DropIntoCauldron
    ButtonAction <|-- PrepSpellAction
    ButtonAction <|-- PourBaseLiquid
    ButtonAction <|-- MixPotion
    ButtonAction <|-- ServePotion
    ActionRunner --> BrewAction : executes
    WorldPointer --> IClickable : dispatches
    Workbench --> HeldIngredient
    HeldIngredient --> IngredientData
    LevelData --> RecipeData
    LevelData --> IngredientData
    LevelSession --> LevelData
    LevelSession --> RecipeBook
    LevelSession --> LevelProgress
    RecipeBook --> RecipeData
    ServePotion --> RecipeChecker
    ServePotion --> Cauldron
    RecipeChecker --> PotionJudge
    DropIntoCauldron --> CauldronLaws
    CauldronLaws --> OrderLaws
    GuidedTutorial --> TutorialPlanner
    GuidedTutorial --> TutorialProgress
    GuidedTutorial --> ClickGate
    LiveConfigLoader --> LiveConfig
    LiveEventDirector --> LiveLevelFactory
    LiveLevelFactory --> LiveRecipeFactory
    LiveEventDirector --> LevelSession
```

The diagram emphasizes the main relationships rather than every field or event subscription. ScriptableObject event channels decouple UI, gameplay, tutorial and live-event listeners. Components subscribe in `OnEnable` and unsubscribe in `OnDisable`.

```mermaid
flowchart TD
    A[Choose level] --> B[Load recipes, shelf and laws]
    B --> C[Read book and brew]
    C --> D{Ordering law broken?}
    D -->|Yes| E[Mishap and feedback]
    E --> C
    D -->|No| F[Serve potion]
    F --> G{PotionJudge verdict}
    G -->|Incorrect| H[Journal feedback and reset]
    H --> C
    G -->|Perfect| I{More recipes?}
    I -->|Yes| C
    I -->|No| J[Save completion and show results]
```

## 12. Links

- [GitHub repository](https://github.com/Gamedev-HW/The-Alchemists-Missing-Pages)
- [Play the game on itch.io](https://gamedev-hw.itch.io/the-alchemists-missing-pages)
- [Play the interactive Twine story](https://gamedev-hw.github.io/The-Alchemists-Missing-Pages/story.html)
- [Twine HTML source](story.html)
- [Twine editable source](The%20Alchemist_s%20Missing%20Pages.twee)
- [Gameplay video](https://youtu.be/koTAmfx9TD0)
- [Formal elements](formal-elements.md)
- [Dramatic elements](dramatic-elements.md)
- [Level design](Level_Design.md)
- [Market research](Market_Research.md)
- [Live Ops configuration](LiveOps/live-config.json)

The public links are retained from the supplied repository; their current availability and whether the published build matches this source revision should be verified before submission.
