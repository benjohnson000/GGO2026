# Tiles and Deck

`Assets/Scripts/Tiles/` â€” tile definitions, runtime tiles, and the deck-as-pool.
Design background: [DESIGN.md â€º Tiles](../DESIGN.md#tiles) and [â€º Deck](../DESIGN.md#deck).

| Type | Kind | Role |
|---|---|---|
| `TileDataSO` | ScriptableObject | Definition of a deck tile: name, colour, effects, shape, pattern, icon |
| `Tile` | Plain C# | One physical tile, in the pool or on the board |
| `TilePool` | Plain C# | The deck. Draw / return, fillers when empty |
| `StartingDeckSO` | ScriptableObject | List of `DeckEntry` (tile + count) used to seed the run's `Deck` |
| `DeckEntry` | Serializable | One line of a deck asset |
| `TileColour` | Enum | Match colour |
| `TileColourUtils` | Static | `All`, `IsMatchable`, `PickRandom` |

## Definition vs. instance

- `TileDataSO` is the **design** of a tile. A deck can list it many times.
- `Tile` is a **physical copy**. `Deck.AddTo(pool)` creates one `new Tile(data)` per copy at the start of each fight.
- Tiles are compared **by reference**: three copies of "Red Plain" are three distinct tiles. `BoardView`
  relies on this to map each tile to its `TileView`.
- `Tile.Colour` is copied from the data at construction.

## Filler tiles

- Created when `TilePool.Draw()` is called on an empty pool: `Tile.CreateFiller(data)` with a random
  entry from `BoardConfigSO.FillerTiles`, so fillers use that tile's colour, shape, pattern and icon.
- If there are no valid filler tiles, `Tile.CreateFiller(colour)` makes a plain filler (`Data == null`,
  random colour) drawn with `BoardViewSettingsSO.FallbackSprite`. `BoardView` logs a warning.
- `IsFiller` is an explicit flag, not `Data == null`. Fillers should use tiles with no effect.
- **Never** part of the deck: `TilePool.Add` and `TilePool.Return` silently discard fillers.

## Combo tiles

- Made on the board by special match shapes with `Tile.CreateCombo(data)`. `IsCombo` is true; what it
  does is its data's effects. See [Board › Combos](Board.md#combos).
- Temporary, like fillers: `TilePool.Add` and `TilePool.Return` discard them, so they never join the deck.
- Their `TileDataSO`s live in `Assets/Tiles/Data/Combos/` (e.g. `4-line/<Colour>-Striped`) and are
  listed in `BoardConfigSO.comboRules`.
- `IsCombo` belongs to the copy, not the asset: a combo's `TileDataSO` listed in a starting deck (e.g. a
  colour bomb) makes normal deck tiles, which return to the pool when destroyed.

## TilePool

```
             Draw()  (random, O(1) swap-remove)
   â”Œâ”€â”€â”€â”€â”€â”€â” â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â–º â”Œâ”€â”€â”€â”€â”€â”€â”€â”
   â”‚ Pool â”‚                                   â”‚ Board â”‚
   â””â”€â”€â”€â”€â”€â”€â”˜ â—„â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€ â””â”€â”€â”€â”€â”€â”€â”€â”˜
             Return(tile)  (when destroyed; fillers dropped)
```

- `Count` is the number of tiles currently **in the pool**, not the deck size. Tiles on the board are
  not counted.
- There is no discard pile or reshuffle â€” destroyed tiles go straight back.
- Filler tiles are de-duplicated and filtered to matchable colours; `HasFillerTiles` is false when
  none are left, and fillers fall back to plain tiles of any of the five colours.

## Colours

```csharp
public enum TileColour { None = 0, Red = 1, Blue = 2, Green = 4, Yellow = 8, Purple = 16 }
```

- Values are non-contiguous because they used to be flags (multi-colour tiles were dropped by design).
  **Serialized in assets â€” append new values, never renumber.**
- `None` (colourless) never matches, but is allowed in decks (e.g. colour bombs). Such a tile only leaves
  the board when an effect destroys it or, if it activates on swap, when swapped.
- `Deck.Add` logs an error and skips tiles whose colour is neither `None` nor in
  `TileColourUtils.All` (e.g. a leftover multi-colour value). Fillers must still have a matchable colour.
- `TileColourUtils.All` is the authoritative list of matchable colours. If a colour is added (e.g. black
  enemy tiles, wild tiles), update `All` deliberately â€” it drives filler rolls and validation.

## StartingDeckSO

**Create â€º GGO2026 â€º Starting Deck**. A list of `{ tile, count }`.

```csharp
Deck deck = new Deck();
startingDeck.AddTo(deck);   // invalid colours are logged and skipped by Deck.Add
```

It only seeds the run's deck (below). `BoardView.startingDeck` is a fallback for when no `PlayerDeck` exists,
e.g. playing the Game scene without the UI scene.

## Run deck

`Assets/Scripts/Deck/`. The deck persists across encounters and grows with tile rewards.

| Type | Kind | Role |
|---|---|---|
| `Deck` | Plain C# | One `TileDataSO` per copy. `Tiles`, `Count`, `Add(data, count)` (validates colour), `RemoveAt(indices)`, `Replace(index, data)` (e.g. a recoloured copy), `AddTo(pool)` (fresh `Tile`s), `Changed` event (any change), `Removed(count)` event |
| `PlayerDeck` | `Singleton` in the UI scene | Owns the run's `Deck`, seeded from its `startingDeck` on Awake. The UI scene stays loaded, so the deck survives fight reloads |
| `DeckScreen` | `Singleton` in the UI scene | `ShowAdded(data, count, origin)` flies added tiles to the deck icon (see below). The deck menu: one `TileCountView` per different tile, with its count, sorted by colour then name. Toggled by the top bar's Deck button, whose text shows the deck size |
| `TileCountView` | MonoBehaviour (`Board/View/`) | On the `TileView` prefab: a `TileImage` and a count badge (`countFormat` `x{0}`, optional `hideSingleCount`). Hovering the tile shows its [tooltip](Tooltips.md#tiles) through the `TileImage` |

- The deck holds definitions, not `Tile`s: each fight's `BoardView.Start` calls `deck.AddTo(pool)`, so fillers,
  combos and board state never carry over.
- Tiles are added by the [tile choice reward](Rewards.md#tile-offers) when an offer is picked: the reward tile ×
  count and the plain tiles × plain count, and by buying tiles in the [shop](Events.md#events).
- The [Purge and Recolor events](Events.md#events) remove copies (`RemoveAt`) and replace them with recoloured
  copies (`Replace` with `TileDataSO.CreateRecoloured(colour)`, a runtime copy of the asset in the new colour).
  Removals lower the deck count at once (`DeckScreen` listens to `Removed`).
- `DeckScreen` rebuilds its grid when opened and whenever the deck changes while it is open.
- **Deck count follows playback**, like [coins](Coins.md#coinsview): the number on the Deck button is
  `shownCount`, not `Deck.Count`. Whoever adds tiles calls `DeckScreen.ShowAdded(data, count, origin)`, which
  flies up to `maxProjectilesPerAdd` (10) `tileProjectile`s, `launchInterval` (0.06 s) apart, from `origin` to
  `FlyTarget` (the deck icon). Each is tinted with the tile's shape colour (from `palette`) if the style's
  `tintWithTileColour` is on, and adds its share to the count, pulses the icon and plays `collectSound` when it
  lands. With no projectile style the count goes up at once. Every addition needs a `ShowAdded`, or the count
  falls behind. Projectiles are moved to the UI scene so they still land if the fight unloads.
- While the deck menu is open the board ignores input (`MenuPanel.IsInputBlocked`, see
  [Utilities](Utilities.md#menu-panels)).
- With **Hides Panels Below** on its `MenuPanel`, opening the deck menu slides out any screen already open (the
  reward list or tile choice) and closing it slides that screen back in.
- No run reset yet: losing reloads the fight with the same deck. Saving the deck between sessions isn't built
  (recoloured copies would need saving as original + colour).

### Scene setup (UI scene)

1. Add `PlayerDeck` to an object that stays active, e.g. `Canvas › TopBarMenu › Deck`, and assign the
   starting deck. Clear `BoardView.startingDeck` in the Game scene or leave it as the fallback.
2. On the `TileView` prefab root, add `TileCountView`: `tileImage` (the root's `TileImage`) and `countText` (the
   TextBox (Normal) text).
3. Add `DeckScreen` to an object that stays active (e.g. the same `Deck` button object):
   - `panel`: `DeckMenu` (it has a `MenuPanel`)
   - `layoutRoot`: `DeckMenu › panel › LayoutRoot`
   - `itemPrefab`: `TileView`
   - `toggleButton`: the Deck button
   - `closeButton`: optional, a button inside the menu. To slide it in on its own after the menu, add a
     [`MenuPanel`](Utilities.md#menu-panels) to the button with **Is Menu** off and a **Show Delay** (e.g.
     0.25 s): `Open` resets and shows it after the panel, `Close` slides it out with the panel
   - `deckCountText`: optional, the Deck button's text; shows the number of tiles in the deck (`deckCountFormat`,
     default `{0}`) and updates as tiles land
   - Flying tiles: `flyTarget` (the deck icon; defaults to the toggle button), `tileProjectile` (a
     **Projectile Style**, e.g. a white tile-shaped sprite with `tintWithTileColour` on; its renderers need a
     sorting layer/order above the UI canvas), `palette` (the board's), optional `pulseTarget` and `collectSound`
4. On `DeckMenu › panel`'s `MenuPanel`, tick **Hides Panels Below** so the deck replaces the reward screens
   while open instead of sitting over them, and set **Close Button** to the same close button, so Escape closes
   the deck.
5. Put `DeckMenu` after the other menus under `Canvas` so it draws on top. If it covers the top bar, give it a
   close button, since the Deck button can't be clicked through it.

## TileDataSO

**Create â€º GGO2026 â€º Tile**, or use the [Tile Editor](TileEditor.md). Assets live in `Assets/Tiles/Data/`.

| Field | Notes |
|---|---|
| `displayName` | Falls back to the asset name |
| `colour` | Renamed from `colours` (kept via `FormerlySerializedAs`) |
| `customSprite` | Optional hand-made sprite. When set, it replaces shape, pattern and icon (see below) |
| `shape` | A slice of `Assets/Art/tile_shapes.png` (white, tinted at runtime) |
| `shapeColorSource`, `shapeColor` | Shape tint source (default Secondary); `shapeColor` is used for Override |
| `pattern` | Optional slice of `Assets/Art/tile_patterns.png`, masked to the shape |
| `patternColorSource`, `patternColor` | Pattern tint source (default Primary) |
| `icon` | Optional slice of `Assets/Art/tile_icons.png` |
| `iconColorSource`, `iconColor` | Icon tint source (default Tertiary) |
| `effects` | Ordered `[SerializeReference]` list of `TileEffect`s, any number. Was the single `effect` field (combo assets migrated) |

`TileColourSource` is `Primary`, `Secondary`, `Tertiary` (palette colours 1â€“3 for the tile's `colour`),
`Highlight` (the palette's shared highlight colour, the same for every tile colour) or `Override` (the
layer's own colour field). It is serialized: append values, never renumber.

Visuals are composed at runtime (outlined shape, pattern masked to it, icon on top), so there is no baked
sprite per tile. `GetShapeColor`, `GetPatternColor` and `GetIconColor(palette)` resolve each layer's tint
through the static `ResolveColor`, which the editor preview also uses. Plain fillers with no data use
palette colour 2, matching the default shape source.

### Custom sprites

`customSprite` (`HasCustomSprite`) is for tiles that need hand-drawn art. When set, `TileView` draws only
that sprite, untinted (its own colours) and with the palette outline; shape, pattern, icon and their colour
sources are ignored but kept, so clearing it restores the generated look. `colour` still decides matching.
`customSpriteOutline` (`CustomSpriteOutline`, default on) turns the added outline off for sprites that already
have one drawn in.
Art should be 32Ã—32 at 16 PPU with a centred pivot, Mesh Type: Full Rect and â‰¥2 px transparent margin for
the outline.

## Effects

`TileDataSO.effects` is an ordered `[SerializeReference]` list of `TileEffect`s. Entries are added, removed
and reordered in the tile inspector, each with a type picker (Animancer's polymorphic drawer), and stored
inside the tile asset with their own values. How effects fire and how to add one is in
[Board › Tile effects](Board.md#tile-effects). Board effects: `LineClearEffect`, `ColourBombEffect`, `LaserEffect`, `ExplosionEffect`. Combat
effects: `DealDamageEffect`, `GainBlockEffect`, `HealEffect`, `ApplyStatusEffect`, `PaydayEffect`,
`ColourCountDamageEffect`, `CleanseEffect`, `ShatterEffect`. Trigger order within a
match and cascade interaction are still **open design questions**.

**Tooltip text** is generated: each effect overrides `TileEffect.Describe(EffectDescriber)` to add one line from
its own tuning values (and a keyword card for any status it applies). Numbers are live in a fight, through
`Combat.PreviewDamageDealt` / `PreviewBlockGained`, and coloured when modifiers change them. A new effect should
override `Describe`, or it adds no text. `TileTooltipSource` builds a tile's whole tooltip from a `Tile` or a
`TileDataSO`. See [Tooltips › Tiles](Tooltips.md#tiles).

Constraints already settled by the design that the implementation must respect:

- Effects never influence matching â€” only `Colour` does.
- Every tile in a match triggers its effect.
- Order must be simple and deterministic.
- Aim for ~12â€“15 effects, identified visually by shape.

Confirm trigger rules for new kinds of effect (damage, block, passives) with the user before building them.
