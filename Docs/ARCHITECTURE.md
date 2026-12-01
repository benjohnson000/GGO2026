# Architecture

How the project is put together: scenes, code layout, and how data flows from assets to the screen.
For what the game *is*, see [DESIGN.md](DESIGN.md). For coding conventions, see
[SCRIPTING_GUIDELINES.md](../Assets/Scripts/SCRIPTING_GUIDELINES.md).

## Code layout

| Folder | Namespace | Contents | Doc |
|---|---|---|---|
| `Assets/Scripts/Board/` | `ggo2026` | Grid rules: `Board`, `MatchFinder`, `MatchGroup`, `MatchShape`, `BoardConfigSO`; `Combos/` for combo rules | [Board](Systems/Board.md) |
| `Assets/Scripts/Board/Events/` | `ggo2026` | `BoardEvent` subclasses the board emits | [Board](Systems/Board.md#board-events) |
| `Assets/Scripts/Board/View/` | `ggo2026` | `BoardView`, `TileView`, `TileImage` (tiles in UI), view states, palette and view settings | [Board View](Systems/BoardView.md) |
| `Assets/Scripts/Tiles/` | `ggo2026` | `Tile`, `TilePool`, `TileDataSO`, `StartingDeckSO`, `TileColour`; `Effects/` for `TileEffect` and subclasses | [Tiles and Deck](Systems/TilesAndDeck.md) |
| `Assets/Scripts/Combat/` | `ggo2026` | `Combat`, `Combatant`, actions, events, listeners, statuses, `CombatantView`, `EncounterView`, `PlayerHealth` (owner, UI scene), `PlayerHealthView` (top bar text) | [Combat](Systems/Combat.md) |
| `Assets/Scripts/Encounter/` | `ggo2026` | `Encounter` turn flow, `EnemyDataSO`, `EnemyIntent`; `IntentActionEntry`; `EncounterPoolSO` and `RunEncounters` (owner, UI scene) for the run's enemies; `Intents/` for the `IntentActionSO` action assets | [Encounter](Systems/Encounter.md) |
| `Assets/Scripts/Deck/` | `ggo2026` | `Deck` (the run's deck), `PlayerDeck` (owner, UI scene), `DeckScreen` (deck menu) | [Tiles and Deck](Systems/TilesAndDeck.md#run-deck) |
| `Assets/Scripts/Charms/` | `ggo2026` | `CharmDataSO`, `Charm`, `PlayerCharms` (owner, UI scene), `CharmBarView`, `CharmIconView`; `Library/` for the charms | [Charms](Systems/Charms.md) |
| `Assets/Scripts/Coins/` | `ggo2026` | `CoinPurse` (rules), `CoinsView` (top bar counter, flying coins) | [Coins](Systems/Coins.md) |
| `Assets/Scripts/Run/` | `ggo2026` | `RunStat`, `RunStats` (rules), `PlayerRunStats` (owner, UI scene), `EndScreen`, `EndScreenConfigSO`, `EndScreenStatLine`, `EndScreenStatRow` | [Run End](Systems/RunEnd.md) |
| `Assets/Scripts/UI/` | `ggo2026` | `TopBar` (hides the top bar outside a run, slides it in for one) | [Top Bar](Systems/TopBar.md) |
| `Assets/Scripts/Rewards/` | `ggo2026` | `Reward` and subclasses, `RewardSource` and subclasses, `RewardScreen`, `RewardListItemView`, `RewardListSO` (global rewards), `TileRewardPoolSO`, `TileChoiceScreen`, `TileRewardItemView` | [Rewards](Systems/Rewards.md) |
| `Assets/Scripts/Events/` | `ggo2026` | The Events scene between fights: `EventDataSO` and the events in `Library/`, `EventPoolSO`, `EventPicker`, `EventView`, message, deck picker, colour picker and `Shop/` screens | [Events](Systems/Events.md) |
| `Assets/Scripts/Ambient/` | `ggo2026` | Background life: `Bird`, `BirdSpawner`, `BirdFlock` (charm hooks) | [Ambient Birds](Systems/AmbientBirds.md) |
| `Assets/Scripts/Editor/` | `ggo2026` | Tile inspector and Tile Editor window (editor-only assembly) | [Tile Editor](Systems/TileEditor.md) |
| `Assets/Scripts/Utilities/` | `benjohnson` | Game-agnostic infrastructure | [Utilities](Systems/Utilities.md) |
| `Assets/Scripts/Utilities/Tooltips/` | `benjohnson` | Hover tooltips: `TooltipController`, `TooltipTrigger`, `TooltipContent`, `ITooltipSource`, `ITooltipKeyword` | [Tooltips](Systems/Tooltips.md) |
| `Assets/Art/Shaders/` | â€“ | `GGO2026/Tile Outline` sprite shader, `GGO2026/UI Tile Outline` for tiles in UI (`TileImage`) | [Board View](Systems/BoardView.md#tile-outline-shader) |

`Utilities/` must never reference `ggo2026` code. Game code may use `benjohnson` freely.

## Logic / view split

The core rule of the codebase: **rules are plain C#, presentation is MonoBehaviour.**

```
 ScriptableObjects (data)           Plain C# (rules)              MonoBehaviours (view)
 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€            â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€              â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
 BoardConfigSO â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”
 StartingDeckSO â”€â–º TilePool â”€â–º Board â”€â”€ List<BoardEvent> â”€â”€â–º BoardView â”€â–º TileView
 TileDataSO â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜       â–²                              â”‚
 BoardViewSettingsSO, PaletteSO â”€â”¼â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”˜
                                 â””â”€â”€â”€â”€â”€â”€â”€â”€ TrySwap(a, b) â—„â”€â”€â”€â”€ InputManager (pointer drag)
```

- `Board` resolves every operation **instantly** and returns an ordered list of `BoardEvent`s describing
  what happened (swap, match, destroy, fall, spawn, shuffle).
- `BoardView` plays those events back as animations and ignores input while doing so.
- Because the board never waits on the view, game logic (future tile effects, charms, enemy intents)
  should hook into the **event list**, not into animations. This is the "clean events" hook that
  [DESIGN.md â€º Charms â€º Implementation notes](DESIGN.md#implementation-notes) asks for.

## Scenes and boot flow

All gameplay runs in additively loaded scenes. Build order (`ProjectSettings/EditorBuildSettings.asset`):

| # | Scene | Role | Key objects |
|---|---|---|---|
| 0 | `PersistentScene` | Always loaded. Boots everything else. | `SceneController`, `TransitionController` (canvas) |
| 1 | `Camera` | Utility scene | `Main Camera` |
| 2 | `GameUtilities` | Utility scene | `InputManager`, `EventSystem` |
| 3 | `Game` | Environment scene (swapped by transitions) | `Board` (`BoardView`), world-space `Canvas` |
| 4 | `UI` | Utility scene, loaded at startup; reloaded to start a new run | `Canvas` (world space, `TopBar`, `EndScreen`) with `TopBarMenu` (`CoinsView` on `Coins`, `PlayerHealthView` on `Health`); hidden in the main menu, see [Top Bar](Systems/TopBar.md) and [Run End](Systems/RunEnd.md) |
| – | `Events` | Environment scene, loaded after the reward screen | `EventPicker` and the event screens. See [Events](Systems/Events.md) |

Startup sequence:

1. `PersistentScene` loads. `SceneController.Start` additively loads each **utility scene** in its
   `startupUtilityScenes` list (`Camera`, `GameUtilities`).
2. It then calls `LoadEnvironment("Game", startClosed: true)`: the screen starts covered (the close
   animation is skipped), `Game` loads, then the curtains open.
3. In `Game`, `BoardView.Start` builds the pool and board and plays the initial fill.

Notes:

- **Press Play from `PersistentScene`**, or put the `PersistenceCheck` prefab
  (`Assets/Scripts/Utilities/PersistenceCheck.prefab`) in the scene you are editing. It reloads build
  index 0 when no `SceneController` exists, so Play works from any scene.
- Singletons in other scenes may wake after your object. Code that needs one should retry in `Start`
  (see `BoardView.TrySubscribe`) and cameras should be looked up lazily (see `CanvasCameraAssigner`).
- The `UI` scene is in `startupUtilityScenes`, so it stays loaded across environment changes. The run's coins
  live there for now (see [Coins](Systems/Coins.md)).

## Assets

| Asset | Type | Used by |
|---|---|---|
| `Assets/Board Config.asset` | `BoardConfigSO` | `BoardView` in `Game` â€” grid size, filler colours |
| `Assets/Board View Settings.asset` | `BoardViewSettingsSO` | `BoardView` â€” layout, timings, drag threshold, palette, material |
| `Assets/Art/Palette.asset` | `PaletteSO` | Board View Settings, tile inspector preview |
| `Assets/Tiles/Data/*.asset` | `TileDataSO` | Starting decks |
| `Assets/Art/tile_shapes.png`, `tile_patterns.png`, `tile_icons.png` | Sliced sprite sheets | Tile shapes, patterns and icons; read by the Tile Editor pickers |
| `Assets/Art/Shaders/TileOutline.shader` | Shader | Tile material |

Create new data assets from **Assets â€º Create â€º GGO2026 â€º â€¦** (Board Config, Board View Settings,
Palette, Tile, Starting Deck, Tile Reward Pool).

## What exists vs. what is planned

Built:

- Grid rules: drag-to-swap, invalid-swap bounce, matches incl. 2x2 squares and L/T merging, gravity, refill, cascades,
  no-match initial fill, reshuffle when no moves remain.
- Combo tiles: match-shape priority, temporary combo tiles (4-line → Striped) from `BoardConfigSO` combo rules.
- Tile effects: an ordered `[SerializeReference] List<TileEffect>` on `TileDataSO` (any number per tile, edited with Animancer's polymorphic drawer), fired by the board when a tile is destroyed. Board effects `LineClearEffect` (striped), `ColourBombEffect` (fires on swap), `LaserEffect` (shoots random tiles) and `ExplosionEffect` (clears a square around it); combat effects `DealDamageEffect`, `GainBlockEffect`, `HealEffect`, `ApplyStatusEffect`, which queue `CombatAction`s on the board's `Combat`.
- Deck-as-pool with filler tiles when the pool is empty.
- Placeholder visuals: outlined shape, pattern masked to the shape, and icon, each tinted from the palette by one shader.
- Tile authoring tools in the editor.
- Combat rules: health, block, damage pipeline, action queue, listener hooks, statuses (Poison), with
  placeholder views, status icons, and debug actions. See [Combat](Systems/Combat.md).
- Layered health bar: block icon and number, delayed damage underfill and a coloured band for each status's
  next turn-start damage.
  See [Health bar](Systems/Combat.md#health-bar).
- Encounter flow: random weighted enemy intents with per-intent countdowns ticked by each accepted swap,
  enemy and player turns, placeholder victory/defeat and restart. See [Encounter](Systems/Encounter.md).
- Coins: a purse and coin tiles (`GainCoinsEffect`), shown on the top bar counter with coins flying in from
  where they were earned. See [Coins](Systems/Coins.md).
- Reward screen after a win: reward sources listed on each enemy (coins, tile choice), collected from a list in
  the UI scene, with Skip/Continue, and a pick-3 screen for tile rewards (a reward tile plus plain tiles of
  another colour). See [Rewards](Systems/Rewards.md).
- Run deck that persists across fights, grows with tile rewards and is shown in the top bar's deck menu. See
  [Tiles and Deck](Systems/TilesAndDeck.md#run-deck).
- Tooltips: hover a status icon, a tile (on the board, on tile choice cards, in the deck screen) or the enemy's
  intent. Tile and intent text is generated from their effects, with live numbers in a fight, and applied statuses
  get their own keyword card. See [Tooltips](Systems/Tooltips.md).
- Charms: run charms owned by `PlayerCharms` in the UI scene, added to each fight as player listeners, with board
  triggers (match, tile destroyed), a fight-start trigger, a charm bar whose icons pulse when a charm triggers, and
  three sample charms. See [Charms](Systems/Charms.md).
- Events scene between fights: Rest (heal a share of max health, only when hurt) and Shop (tiles and charms for
  coins), each once, then Fight to move on. Purge, Recolor and Treasure are built but not in the pool. See
  [Events](Systems/Events.md).
- Player health carries over between fights (`PlayerHealth` in the UI scene). See
  [Combat](Systems/Combat.md#player-health).
- Run encounters: 5 levels, each a random enemy from that level's group in an `EncounterPoolSO`, rolled at the
  start by `RunEncounters` (UI scene). See [Encounter › Run encounters](Systems/Encounter.md#run-encounters).
- Run end: a loss or the last win opens the end screen (victory/defeat card, configurable run stats, Main Menu and
  New Run, which reload the UI scene to reset the run). After the first victory New Run becomes New Game+, which
  keeps the run and loads the Game scene against a second set of enemies. See [Run End](Systems/RunEnd.md).
- Infrastructure: scene loading, transitions, input, audio managers, save/load.

Not built yet (see [DESIGN.md â€º Open Questions](DESIGN.md#open-questions) before starting any of these):

- Passive tile effects. Combat effects fire on destruction like board effects for now; whether that is the final trigger rule is an open question.
- Stun and other statuses beyond Poison, enemy tiles, affixes.
- Charm rewards on the reward screen (shops and treasure events give charms).
- Run state beyond the deck, coins, charms, health and stats (all live in the UI scene for now; a new run reloads
  it), map.
- Audio is coded but `SFXManager` / `MusicManager` are not placed in any scene.
- Save data structures (the `SaveLoadSystem` is ready but unused).
