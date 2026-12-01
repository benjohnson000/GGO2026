# Top Bar

The bar across the top of the screen in the `UI` scene (`Canvas › TopBarMenu`): player health, coins, the
deck button and the charm bar. It is hidden in the main menu and slides in from the top when a run starts, then
stays up through fights, rewards and events until the run ends.

| Type | Role |
|---|---|
| `TopBar` (`UI/TopBar.cs`) | Hides the bar outside a run and slides it in when a run scene is shown |
| `MenuPanel` (on `TopBarMenu`) | Does the slide. `slideFrom` Top, `isMenu` off |
| `PlayerHealthView`, `CoinsView`, `DeckScreen`, `CharmBarView` | The pieces in the bar; see [Combat](Combat.md#player-health), [Coins](Coins.md), [Tiles and Deck](TilesAndDeck.md#run-deck), [Charms](Charms.md) |

## How it works

- `TopBar.Start` hides the panel at once (`MenuPanel.HideImmediate`), which deactivates `TopBarMenu`. It runs in
  `Start` so the bar's children have all run `Awake` (their singletons exist) first. Their `Start` and
  `OnEnable` run when the bar is first shown.
- It listens to `SceneController.EnvironmentShown`, raised once a new environment scene has loaded **and** the
  transition has finished opening. When that scene is in `showInScenes` (default `Game`), the panel `Show`s, so
  the slide is seen rather than happening behind the curtains.
- Once in (`InRun`), later scene changes (Events, the next fight, a restarted fight) leave it alone.
- `HideForRunEnd()` slides it out and clears `InRun`; the next run scene shown brings it back. The
  [end screen](RunEnd.md) calls it as it comes in (when its `topBar` is assigned).
- Without a `SceneController` (a scene played on its own), it just shows.

While the bar is hidden (the main menu, and the moment between a fight scene loading and the curtains opening)
its pieces are inactive: e.g. `CharmBarView.Active` is null and `CoinsView` gains show at once.

## Setup

1. On `TopBarMenu`'s `MenuPanel`, set **Slide From** to Top and untick **Is Menu**. With Is Menu on, the bar
   would block board input (`blocksGameInput`), join the menu stack, and be hidden by the deck menu's
   **Hides Panels Below**.
2. Add `TopBar` to `Canvas` (or another object that stays active, **not** `TopBarMenu`) and assign `TopBarMenu`
   to **Panel**.
3. Keep `TopBarMenu` active in the scene; `TopBar` hides it on start.
