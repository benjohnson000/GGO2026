# Run End (end screen and run stats)

`Assets/Scripts/Run/`: the screen that closes out a run and the stats it shows. A run ends when the player dies or
wins the last encounter. A victory or defeat card slides in from the top, then a panel of stats from the run and
the **Main Menu** and **New Run** buttons.

| Type | Role |
|---|---|
| `RunStat` | Enum of every stat kept. Serialized in the config: **only append** new values. |
| `RunStats` | Plain C#. Counts the stats from board events, fight events and coin changes. `Get(stat, now)`, `Format(stat, now)`, `Finish(...)`, `Resume(now)` (New Game+). |
| `PlayerRunStats` | Singleton in the UI scene that owns the `RunStats`. Fed by `BoardView` and `EncounterView`; listens to the run's `CoinPurse`. |
| `EndScreenConfigSO` | Which stats are listed, in order, with labels and when they show, plus the row reveal timing. **Create › GGO2026 › End Screen Config**. |
| `EndScreenStatLine` | One line of the config: `stat`, `label` (empty uses the default), `showOn` (Always, VictoryOnly, DefeatOnly). |
| `EndScreen` | Singleton in the UI scene. `Show(playerWon)` ends the run and slides everything in; the buttons leave. |
| `EndScreenStatRow` | One row (label and value text), copied from the screen's row template. |

## Stats

| Stat | Counts |
|---|---|
| Swaps Completed | Accepted swaps. Bounced swaps don't count. |
| Tiles Matched | Tiles in every match group, cascades included. |
| Tiles Triggered | Tiles whose effects fired. A tile with several effects counts once each time it fires. Charm-fired effects don't count. |
| Damage Dealt | Every hit on an enemy, block and overkill included (poison, Thorns and charm hits too). |
| Damage Taken | Health the player lost. Damage absorbed by block is **Damage Blocked** instead. |
| Charm Triggers | Every `CharmTriggeredEvent`. |
| Run Time | Real time (unscaled) from the first fight's start to the end screen. Shown as m:ss, h:mm:ss past an hour. |
| Tiles Destroyed | Tiles that left the board for any reason, the victory finale included. |
| Matches Made | Match groups, cascades included. |
| Biggest Match | Most tiles in one match group. |
| Longest Cascade | Most cascades after one swap. |
| Combos Created | Combo tiles made. |
| Highest Hit | Biggest single hit on an enemy. |
| Damage Blocked | Damage the player's block absorbed. |
| Health Healed | Health the player healed in fights (Rest isn't counted). |
| Block Gained | Block the player gained. |
| Statuses Applied | Statuses newly applied to enemies. |
| Turns Taken | Player turns started. |
| Enemies Defeated | Enemies killed. |
| Coins Earned / Coins Spent | Every change to the run's purse (starting coins don't count). |
| Deck Size / Charms Collected | Read when the run ends. |

Where they come from:

- **Board:** `BoardView` passes each list the `Board` returns (`Fill`, `TrySwap`, `ResolveFinale`) to
  `PlayerRunStats.RecordBoard` as it is returned, so it is counted once.
- **Fight:** `EncounterView.Show` passes each `CombatEvent` to `PlayerRunStats.RecordCombat` as it is shown. Every
  fight event, from tiles, charms, statuses or intents, is shown exactly once, so it is counted once.
- **Coins:** `PlayerRunStats` listens to `CoinsView.Purse.Changed`.
- **Clock:** `EncounterView.Start` calls `PlayerRunStats.StartClock()`; only the first fight starts it.
  `EndScreen.Show` calls `PlayerRunStats.Finish(won)`, which stops the clock, reads the deck size and charm count,
  and freezes the stats.

To add a stat: append it to `RunStat`, count it in `RunStats`, give it a label in `RunStats.DefaultLabel`, and
add it to the config's lines.

## Flow

1. A `CombatantDiedEvent` is shown in `EncounterView`. The run ends if the UI scene has an `EndScreen` and either
   the player died or `RunEncounters.IsFinalEncounter` (the last enemy was beaten). The fight's own
   `victoryRoot`/`defeatRoot` are then not shown.
2. At the next `Settle()` (the board's whole playback, finale included, is over) `EncounterView` records the
   player's health, moves `RunEncounters` on after a win, waits `endScreenDelay` (1 s) and calls
   `EndScreen.Show(won)`. **The last win skips the reward screen.**
3. `EndScreen.Show` stops the stats, slides the top bar out (`TopBar.HideForRunEnd`, if assigned), shows the victory
   or defeat card, builds a row for each config line that shows for this result (leaving out zeros if
   `hideZeroValues`), and shows the stats panel, the buttons panel and any button with its own `MenuPanel`. Each panel's `MenuPanel` sets its slide
   direction, speed and `showDelay`, which is how the panels follow the card in.
4. Once the stats panel has stopped moving, the rows pop in one by one (`firstRowDelay`, `rowInterval`,
   `rowPopDuration`, `rowPopScale`, optional `rowSound`).
5. **Main Menu** loads `mainMenuScene` and **New Run** loads `newRunScene` with
   `SceneController.LoadEnvironmentReloading`, which reloads the end screen's own scene (the UI scene) while the
   screen is covered. That resets everything the UI scene owns: health, deck, coins, charms, encounters, stats and
   the top bar. Both buttons are disabled once one is clicked.
6. **New Game+:** if the run was won and `RunEncounters.CanStartNewGamePlus` (the first victory), `Show` sets the
   New Run button's label to `newGamePlusLabel` ("New Game+"; the label is `newRunLabel`, or the first TMP text
   under the button). Clicking it calls `RunEncounters.StartNewGamePlus()`, `PlayerHealth.ResetToFull()` (full heal,
   max health kept) and `PlayerRunStats.Resume()` (counting
   restarts; the clock skips the time spent on the end screen), slides the screen out and loads `newRunScene` with
   `SceneController.LoadEnvironment`, **without** reloading the UI scene, so the run carries on. The top bar comes
   back by itself when the Game scene shows. The second victory, or any loss, shows the normal New Run label.

Without an `EndScreen`, fights behave as before: the defeat root shows and health resets to full, and the last
win opens the rewards.

## Setup (UI scene)

1. Create the config: **Assets › Create › GGO2026 › End Screen Config**. It starts with Swaps Completed, Tiles
   Matched, Tiles Triggered, Damage Dealt, Damage Taken, Charm Triggers and Run Time; add, remove, reorder or
   relabel lines as you like.
2. Add `PlayerRunStats` to an object that stays active, next to `PlayerHealth`.
3. Under `Canvas`, build the screen:
   - **Victory card** and **Defeat card**: each with a `MenuPanel`, **Slide From** Top, **Is Menu** off.
   - **Stats panel**: `MenuPanel` with Slide From of your choice, **Is Menu** on (blocks the board), no Close
     Button, and a **Show Delay** (e.g. 0.3) so it follows the card. Inside it, an object with a Vertical Layout
     Group holding one **row template**: an object with `EndScreenStatRow` (adds a `CanvasGroup`) and two TMP texts
     for the label and value.
   - **Buttons**: either inside the stats panel, or their own panel with a `MenuPanel` (**Is Menu** off, a longer
     Show Delay, e.g. 0.6). Leave the buttons' OnClick empty. To make a button slide up on its own, add a
     `MenuPanel` to the button itself (**Slide From** Bottom, **Is Menu** off, a Show Delay such as 0.6 and 0.7 to
     stagger them); `EndScreen` hides it on Awake and shows it with the rest. A button without one just shows with
     its panel. **In a layout group**, put each button inside an empty slot object and make the slot the layout
     group's child. The layout group places the slot, and the button slides inside it. A `MenuPanel` directly on a
     layout group's child doesn't work: the group keeps moving it back, and hiding it collapses the layout.
   Keep everything active in the scene; `EndScreen` hides it on Awake. Panels must sit where they should rest.
4. Add `EndScreen` to `Canvas` (an object that stays active, not one of the panels) and assign the config, cards,
   panels, row template (and row parent if the rows go somewhere else), both buttons and the `TopBar`. Check
   `mainMenuScene` (`MainMenu`) and `newRunScene` (`Game`).
5. Optionally tune `endScreenDelay` on the Game scene's `EncounterView`.
