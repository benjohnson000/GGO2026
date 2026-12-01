# Events

`Assets/Scripts/Events/`: the Events scene, loaded after the reward screen closes. It shows a card for every event in
the `EventPoolSO` (for now **Rest** and **Shop**). The player can do each event once, in any order. Once none are
left, the **Fight** card appears and starts the next fight. Rest is only shown while the player is below max health.
Everything resets each time the scene loads.

| Type | Role |
|---|---|
| `EventDataSO` | Base asset for one event: `displayName`, `icon`, `colour` (the card button's normal colour), `description`. `CanOffer(context)` (events that can't are left out), `Run(context, onFinished)` |
| `EventPoolSO` | **Create › GGO2026 › Events › Event Pool**. `events` (offered in card order) and `fightEvent` (shown on its own once no event is left). The project's pool is `Assets/EventData/_EventPool.asset` |
| `EventContext` | What an event may use: `Deck`, `DeckView`, `Coins`, `Charms`, `Health`, the four screens, `Rng`, `Origin` (card position). Any may be null |
| `EventPicker` | On the Events scene's `EventPicker`. Makes an `EventView` under `layoutRoot` per event not done yet whose `CanOffer` is true (or only Fight when there are none), with `title` on `titleText`. Lays the cards out with `layoutRoot`'s layout group, then turns the group off so cards stay put as others leave. Keeps `panel` shown while an event runs, so the event's screen slides over the cards |
| `EventView` | One card (on the `EventView` prefab): `button`, `titleText`, optional `icon` and `descriptionText`. Sets the button's normal colour to the event's `colour`; hover, pressed and disabled keep the prefab's colours. `SlideIn(offset, duration, curve)` slides and fades the card in to where it was laid out; `SlideAway(offset, duration, curve)` slides and fades it out, then destroys it (adds a `CanvasGroup` and `LayoutElement` if missing) |
| `EventMessageScreen` | Title, body, icon, Continue. Used by Rest and Treasure to say what happened |
| `DeckPickerScreen` | Every deck copy (sorted like the deck menu, optionally filtered) as a `DeckPickerItemView`; select up to N; Confirm returns deck positions, Cancel returns null. At the limit, a new click drops the oldest selection |
| `DeckPickerItemView` | One copy (on the `DeckPickerItem` prefab): `button`, `tileImage`, `selectedMark` |
| `ColourPickerScreen` | One button per colour (`colourButtons`: colour + button), and Cancel |
| `ShopScreen` | One `ShopItemView` per item on sale; Leave closes it. Buying spends coins, adds tiles to the deck (flying to the deck icon) or gives the charm. Unaffordable items are greyed out and update as coins change. Animated open and close; see [Shop animation](#shop-animation) |
| `ShopItemView` | One item (on the `ShopItem` prefab): `button`, `tileView` (a `TileCountView`: the tile and its copies), `charmView` (a `CharmIconView`, which shows the charm's tooltip), `priceText`, optional `soldRoot`. Only the view matching the item is shown. `Price` is what it costs here, set by the shop (`Bind`, `SetPrice`) |
| `ShopItemSO` | **Create › GGO2026 › Events › Shop Item**. A `tile` (× `tileCount`) **or** a `charm`, and a `price` |

## Events

Each is an asset made from **Create › GGO2026 › Events › …**. Only Rest and Shop are in the pool for now;
Purge, Recolor and Treasure still work and can be added back to `events`.

| Event | Asset | Tuning | What it does |
|---|---|---|---|
| Rest | `RestEventSO` | `healPercent` (0.3), `resultFormat` | Heals that share of max health (rounded up), plus held charms' bonuses (`PlayerCharms.GetRestHeal`, e.g. Rest Heal), through `PlayerHealth`, then shows the result. Only offered below max health |
| Shop | `ShopEventSO` (`Assets/EventData/Shop.asset`) | `items` (`ShopItemSO`s, tiles and charms mixed), `tileCount` (4), `charmCount` (2) | Stocks up to `tileCount` different random tile items, then up to `charmCount` different random charm items (fewer if the list runs out). Charms the player holds aren't stocked, and a charm is never stocked twice. Not offered if it would stock nothing |
| Purge | `PurgeEventSO` | `maxTiles` (3), titles | Deck picker; the selected copies are removed |
| Recolor | `RecolorEventSO` | `maxTiles` (5), titles | Colour picker, then deck picker (coloured tiles not already that colour); the selected copies are recoloured |
| Treasure | `TreasureEventSO` | `charms` | Gives a random charm from the list that the player doesn't have. Not offered once they have them all |
| Fight | `FightEventSO` | `fightScene` (`Game`) | Loads the next fight. Put it in the pool's `fightEvent`, not in `events` |

- **Done once:** an event that finishes is gone until the next visit. Leaving the shop counts, even with nothing
  bought. Cancelling the deck picker (Purge) or the colour picker (Recolor) keeps the event available. Cancelling
  Recolor's tile picker goes back to its colour picker.
- **Shop prices** are each item's `price` after held charms' discounts (`PlayerCharms.GetShopPrice`, e.g. Shop
  Discount). Buying a charm re-prices the unsold items, so a discount charm bought in the shop applies at once.
- **Rest at full health:** not shown. Its `CanOffer` is checked each time the cards are shown.
- **Recoloured tiles** are runtime copies of the original asset (`TileDataSO.CreateRecoloured(colour)`), one per
  tile and colour, so the deck menu still groups them. `Original` gives back the asset. They are not saved assets,
  so saving the deck will need to store the original and the colour. Colourless tiles can't be recoloured.
- **Player health** carries over between fights through `PlayerHealth` (UI scene); see
  [Combat › Player health](Combat.md#player-health).

## Flow

1. `EventPicker.Awake` hides `panel` and removes whatever is under `layoutRoot` (placeholder cards).
2. `Start` shows the panel, makes a card per event in `events` whose `CanOffer` is true (only Fight if none), lays
   them out with the layout group, then **turns the layout group off**.
3. Clicking a card calls `Run` straight away. The cards stay shown behind the event's screen (shown later, so it
   is the top `MenuPanel` and the only one taking clicks), and further card clicks are ignored until the event
   finishes. When the event calls back with `true` it is marked done.
4. Either way, after `slideAwayDelay` (0.15 s), each card whose
   event is done or can't be offered any more slides away. It moves by `slideAwayOffset` (0, −3) and fades out over
   `slideAwayDuration` (0.4 s) along `slideAwayCurve`, then is destroyed (`EventView.SlideAway`). The layout group
   is off, so the other cards stay where they are. Such a card stops taking clicks as soon as the event finishes
   (`EventView.StopClicks`), not just when it starts sliding.
5. When the last event's card has gone, the Fight card is made: the layout group is turned on for one rebuild
   (placing it in the middle) and off again. The card then slides into that place from `slideInOffset` (0, −3)
   while fading in, over `slideInDuration` (0.4 s) along `slideInCurve` (`EventView.SlideIn`). It can't be clicked
   until it arrives. Cards made at the start just come in with the panel.
6. Clicking Fight loads the fight scene.

## Shop animation

`ShopScreen` plays its pieces in order with [`UISlide`](Utilities.md#misc) for the items and a
[`MenuPanel`](Utilities.md#menu-panels) on the Leave button:

1. **Open:** the panel slides in (its `MenuPanel`). The items are laid out by `layoutRoot`'s layout group, which is
   then turned off so it doesn't fight the slides. Once the panel has arrived, each item slides in from `itemOffset`
   (0, −2) while fading in, over `itemDuration` (0.25 s), `itemInterval` (0.06 s) apart. Once the last item starts,
   the Leave button's `MenuPanel` is shown: it waits its **Show Delay** (e.g. 0.2 s) and slides in from its
   **Slide From** edge. Without a `MenuPanel` the button just stays in place.
2. **Buy:** the bought item slides away to `soldOffset` (0, −2) while fading out, over `itemDuration` along
   `outCurve`. The layout group is off, so the other items keep their places and leave a gap. The item stays in the
   list (sold) until the shop closes.
3. **Close (Leave):** the reverse. The Leave button slides out (the sequence waits for it), then the unsold items last to first, then the
   panel. The event finishes once the panel has gone.
4. Pieces take clicks only once they have arrived. Leaving mid-open turns everything round from where it is.

The slides' `CanvasGroup` fade doesn't reach particles, so an item's particle systems are handled separately: they
are cleared (`ShopItemView.ClearParticles`) when the shop opens, started (`PlayParticles`) once that item has slid
into place, and cleared again as it starts sliding out, when bought or on Leave. Leaving before an item has
arrived leaves its particles off.

`inCurve` eases out and `outCurve` eases in (the items' slides). The Leave button rests where it sits in the editor, so
it must not be under a layout group. Its `MenuPanel` needs **Is Menu** off. Don't set Leave as the panel
`MenuPanel`'s **Close Button** (it would hide the panel at once, skipping the sequence).

## Adding an event

1. Subclass `EventDataSO` with a `[CreateAssetMenu]`, keep tuning values in fields, and implement `Run`. Call
   `onFinished(true)` when done or `onFinished(false)` if the player backed out, exactly once.
2. Override `CanOffer` if it sometimes has nothing to offer.
3. If it needs a new screen, add it to `EventContext` and an `EventPicker` field, and fill it in
   `EventPicker.CreateContext`.

## Scene setup

Run state lives in the UI scene. Add **`PlayerHealth`** to an object there that stays active (e.g. next to
`PlayerDeck`), and give it the same player `CombatantDataSO` as the Game scene's `EncounterView`.

In the Events scene, every screen script goes on an object that **stays active**, and its `panel` is a child
that gets shown and hidden. Add a `MenuPanel` to each panel to make it slide.

1. **Card prefab:** turn the scene's `EventView` into a prefab. On its root add `EventView`: `button` (the root's
   Button), `titleText` (TextBox (Normal)'s text), `icon` (`icon`). Delete the instance from the scene (or leave
   it: the picker clears `layoutRoot` on Awake).
2. **Picker:** add `EventPicker` to `EventPicker` and assign:
   - `pool`: the Event Pool asset
   - `panel` and `layoutRoot`: `Layout Root`
   - `itemPrefab`: the `EventView` prefab
   - `titleText`: optional, a TMP text above the cards
   - the four screens below
3. **Message screen:** an object with `EventMessageScreen`, and a child panel with title, body, icon and a
   Continue button.
4. **Deck picker:** a `DeckPickerItem` prefab: a Button root with a `TileImage` child (Palette and
   `GGO2026/UI Tile Outline` shader set, like `TileRewardItem`), a `selectedMark` child (e.g. a highlight
   frame, starting hidden), and `DeckPickerItemView`. Then an object with `DeckPickerScreen` and a child panel
   with a title, a scrollable grid (`layoutRoot`, with a Grid Layout Group), Confirm (with TMP label) and Cancel.
5. **Colour picker:** an object with `ColourPickerScreen`, and a child panel with a title, one button per colour
   (tint each with its palette colour) and Cancel. Add an entry to `colourButtons` for each.
6. **Shop:** a `ShopItem` prefab: a Button root with `ShopItemView`, an instance of the `TileView` prefab (with
   `TileCountView`; turn on its Hide Single Count if one copy shouldn't show a badge) as `tileView`, an instance of
   the charm bar's icon prefab (with `CharmIconView`) as `charmView`, a price text and an optional `Sold` overlay.
   Then an object with `ShopScreen` and a child panel with a layout group (`layoutRoot`) and a Leave button.
7. **Assets:** create one of each event (Rest, Shop, Purge, Recolor, Treasure, Fight), some Shop Items, and an
   Event Pool. Add the five events to `entries` and Fight to `fightEvent`.

## Not built yet

- Event art and descriptions, prices balanced against coin income, removal services in the shop.
- Showing the player's health outside fights (the Rest result shows it).
- A map; the next fight is the run's next encounter (see [Encounter › Run encounters](Encounter.md#run-encounters)).
