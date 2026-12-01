# Rewards

`Assets/Scripts/Rewards/`: the list of rewards shown after a win. Each enemy lists what it gives (e.g. coins), and
a **global reward list** on `EncounterView` adds what every win gives (the tile choice). When the enemy dies,
the UI scene's `RewardScreen` fills its list with one row per reward, the enemy's first. Clicking a row collects it and removes the
row. The button under the list reads **Skip** while anything is left and **Continue** once everything is
collected. Either way it closes the screen and loads the Events scene (`EncounterView.afterRewardsScene`).

| Type | Role |
|---|---|
| `RewardSource` | Authoring data on `EnemyDataSO.rewards` and `RewardListSO.rewards` (`[SerializeReference]`, type picker like intent actions). `Create(rng)` rolls a fresh `Reward` for one win, or null. `CreateAll(sources, rng, into)` rolls a list |
| `RewardListSO` | **Create › GGO2026 › Reward List**. Rewards not tied to an enemy. Assigned to `EncounterView.globalRewards`, which adds them after every win |
| `CoinRewardSource` | `min`/`max` coins (default 10/10), optional `icon` |
| `TileChoiceRewardSource` | `choices` (default 3) offers rolled from a `TileRewardPoolSO` (`pool`), optional `icon` |
| `TileRewardPoolSO` | **Create › GGO2026 › Tile Reward Pool**. `entries` (`TileRewardEntry` list) and `plainTiles` (ideally one per colour). `Roll(count, rng)` returns offers from different entries |
| `TileRewardEntry` | One possible offer: `tile`, `count` (copies, default 1), `plainCount` (plain tiles added with it, default 2) |
| `TileRewardOffer` | Plain C#. One rolled option: `Tile` × `Count` and `PlainTile` × `PlainCount` (`HasPlainTiles`) |
| `Reward` | Plain C#. `Title`, `Icon`, `IsClaimed`, `Claim(context)`, `Claimed` event. Collected once |
| `CoinReward` | Adds `Amount` to the run's purse and flies the coins from the row to the counter |
| `TileChoiceReward` | Opens the tile choice screen with its `Options`; when an offer is picked (`PickedOffer`) adds its tiles and plain tiles to the [run deck](TilesAndDeck.md#run-deck), flies them from the card to the deck icon (`DeckScreen.ShowAdded`) and is collected. Can't be collected without a `PlayerDeck` |
| `RewardClaimContext` | What a reward may need when claimed: `Coins` (`CoinsView`), `Deck` (`PlayerDeck`'s), `DeckView` (`DeckScreen`), `TileChoice`, `Origin` (row's world position) |
| `ITileChoicePresenter` | Interface for the pick-a-tile screen: `Show(options, onPicked)` (`onPicked(null)` if closed without picking), `Hide()` (no callback) |
| `TileChoicePick` | What `onPicked` receives: the `Offer`, plus `TileOrigin` and `PlainOrigin` (world positions of the two tiles on the picked card) |
| `TileChoiceScreen` | The pick-3 screen. One card per offer under `layoutRoot`; Skip closes without picking. Hides `hideWhileOpen` (the reward list) while open |
| `TileRewardItemView` | One card (on the `TileRewardItem` prefab): reward tile and count, plain tile and count, button |
| `TileImage` | `Board/View/`. Draws a `TileDataSO` in UI: palette outline (its own layer, `GGO2026/UI Tile Outline` shader) behind the shape, the shape masking the pattern, icon on top; or the custom sprite. Hovering the shape shows the tile's [tooltip](Tooltips.md#tiles) (base numbers) unless `showTooltip` is off; clicks still reach the card's button |
| `RewardScreen` | Singleton in the UI scene. `Show(rewards, onFinished)`, `Hide()` (also hides the tile choice screen), `IsOpen`, `AllClaimed`. Panels slide if they have a `MenuPanel` |
| `RewardListItemView` | One row (on the `RewardListItem` prefab): title, optional icon, button |

## Tile offers

Each offer is a reward tile plus some **plain tiles** in one other colour, so taking a red tile doesn't tip the
deck towards red. These are ordinary deck tiles, not the board's [filler tiles](TilesAndDeck.md#filler-tiles).
When the reward is rolled (`TileRewardPoolSO.Roll`):

- `choices` different entries are picked at random (entries without a tile are skipped).
- For each, one tile is picked at random from `plainTiles`, considering one per matchable colour and never the
  reward tile's colour (a colourless reward tile can get any colour). All of an offer's plain tiles share it.
- With no plain tile available (or `plainCount` 0) the offer has none and the card hides its plain slot.

Offers are rolled once per reward, so closing and reopening the screen shows the same three.

## Flow

1. `EncounterView` shows the enemy's `CombatantDiedEvent` and `victoryRoot` if set. The winning swap
   still refills as usual, so the board is full. After it has played, `BoardView` plays the [victory finale](Board.md#victory-finale): every tile with effects fires
   one at a time, then the board cascades without refilling. The rewards wait for the `EncounterView.Settle()`
   that `BoardView` calls after all of that (every cascade, fall and hit), then `rewardDelay` (0.75 s).
2. It calls `EnemyDataSO.CreateRewards(rng)`, appends `globalRewards.CreateRewards(rng, …)` if assigned, and calls
   `RewardScreen.instance.Show(rewards, onFinished)`.
3. The player clicks rows. `RewardScreen` calls `reward.Claim(context)`; when the reward raises `Claimed` the
   row is destroyed and the button label is refreshed. A tile reward opens the `TileChoiceScreen` first and is
   only claimed when a card is picked; Skip there returns to the list with the reward still in it.
4. Skip/Continue hides the screen (uncollected rewards are lost) and calls `onFinished`, which runs
   loads `EncounterView.afterRewardsScene` (default `Events`) through `SceneController`, or
   `EncounterView.Restart()` if that field is empty.

Without a `RewardScreen` (UI scene not loaded) a warning is logged and the fight just ends.

## Adding a reward type

1. Subclass `Reward`: implement `Title` and `OnClaim(context)`, and call `MarkClaimed()` once it has actually been
   given (that may be later, e.g. after a choice screen).
2. Subclass `RewardSource` (`[Serializable]`, parameterless constructor, tuning fields only) and return the new
   reward from `Create`. It appears in the type picker on enemies and reward lists.
3. If it needs something new from the scene, add it to `RewardClaimContext` and fill it in
   `RewardScreen.OnItemClicked`.

## Scene setup (UI scene)

1. On the `RewardListItem` prefab root, add `RewardListItemView`. Assign `button` (the root's Button),
   `titleText` (`Text (Normal)`) and `icon` (`icon`).
2. Add `RewardScreen` to `Canvas › RewardScreen`. It must stay active, so the panel it toggles is a child:
   - `panel`: `RewardsList`
   - `listRoot`: `ListRoot`
   - `itemPrefab`: `RewardListItem`
   - `continueButton` and `continueLabel`: the Skip button and its TMP text
   - `tileChoiceScreen`: the `TileChoiceScreen` component (step 4)
3. On the `TileRewardItem` prefab:
   - Add a `Button` to the root (target graphic: the root's Image) and `TileRewardItemView`.
   - On `tile1` and `tile2`, remove the placeholder `Image` (or set its alpha to 0) and add `TileImage`, with the
     board's palette (`Assets/Art/Palette.asset`) and `outlineShader` set to `GGO2026/UI Tile Outline`
     (`Assets/Art/Shaders/UITileOutline.shader`).
   - Assign `button`, `rewardTile` (`tile1`), `rewardCount` (`tile1`'s TextBox (Small) text), `plainTile` (`tile2`)
     and `plainCount` (`tile2`'s text).
4. Add `TileChoiceScreen` to `Canvas › RewardScreen` (it must stay active, like `RewardScreen`):
   - `panel`: `Pick3Reward`
   - `layoutRoot`: `Pick3Reward › LayoutRoot`
   - `itemPrefab`: `TileRewardItem`
   - `skipButton`: `Pick3Reward`'s Skip button
   - `hideWhileOpen`: `RewardsList`
5. Create a **Tile Reward Pool** asset: fill `entries`, and `plainTiles` with one plain tile per colour.
6. Create a **Reward List** asset, add a `TileChoiceRewardSource` to it and assign the pool. In the Game scene,
   assign the list to `EncounterView`'s **Global Rewards**.
7. On each enemy asset, edit **Rewards** for what only that enemy gives. New enemies start with 10 coins. A
   `TileChoiceRewardSource` can still go here too, e.g. for an extra choice from a stronger enemy.
8. Clear `EncounterView.victoryRoot` in the Game scene if the old victory panel should no longer show.
9. To animate the screens, add a [`MenuPanel`](Utilities.md#menu-panels) to `RewardsList` and `Pick3Reward`. They
   then slide in from the bottom (or the edge set in its Slide From field) to show and back out to hide;
   without one they just appear and disappear.
   Opening the tile choice slides the reward list out while the cards slide in, and back again on pick or
   Skip. Rows and cards are removed once their panel has slid out. Leave `RewardsList`'s **Close Button** empty
   so Escape can't skip the rewards. `Pick3Reward`'s Skip only goes back to the list (the reward stays), so it
   can be its Close Button if Escape should back out of the tile choice.
10. To slide the Skip buttons in on their own after their panel, add a `MenuPanel` to each button object (the
    reward list's `continueButton` and `Pick3Reward`'s `skipButton`), with **Is Menu** off and a **Show Delay**
    (e.g. 0.25 s). Keep each button a child of its panel, so it hides with it when the tile choice or deck menu
    covers the panel. Each screen finds the button's `MenuPanel` itself: on `Show` it resets the button, shows
    the panel, then shows the button, which waits out of view for its delay and slides up; on close it slides
    out with the panel. When a covered panel comes back, its button comes with it, with no delay.

## Not built yet

- Plain tiles of the deck's least common colour (instead of a random one), now that a run deck exists.
- Tile names or effect descriptions on the cards.
- Charm rewards (a `Reward` that calls `PlayerCharms.Add`; see [Charms](Charms.md)), and a reward pool or rarity
  tiers (see DESIGN.md › Open Questions). The Events scene that follows is in [Events](Events.md); its Fight event
  starts the next fight.
