# Tooltips

Hover almost anything to see what it is and what it does. The core lives in `Assets/Scripts/Utilities/Tooltips/`
(`benjohnson`, game-agnostic). Game types opt in by implementing an interface.

| Type | Kind | Role |
|---|---|---|
| `TooltipCard` | Plain C# | Text and icon for one card: `Title`, `Subtitle`, `Body` (TMP rich text), `Icon`, `IconColour` |
| `TooltipContent` | Plain C# | One tooltip: a `Main` card plus extra keyword cards, in order, each keyword at most once |
| `ITooltipSource` | Interface | Something hoverable. `BuildTooltip(content)` fills the content each time the tooltip opens |
| `ITooltipKeyword` | Interface | Something that explains itself in one card (a status, a rules keyword). `BuildCard(card)` |
| `TooltipTrigger` | MonoBehaviour | On a UI object: pointer enter/exit show and hide its source's tooltip |
| `TooltipController` | `Singleton` | Times, fills, lays out and places the one tooltip on screen |
| `TooltipCardView` | MonoBehaviour | Root of the card prefab; shows one `TooltipCard`, hiding empty parts |
| `TooltipSettingsSO` | ScriptableObject | Delay, fade and placement tuning (**Create › Tooltip Settings**) |

## How it fits together

```
 pointer enters UI object
   └─ TooltipTrigger ──Show(source, rect)──► TooltipController
                                               (waits showDelay)
                                               content.Clear(); source.BuildTooltip(content)
                                                 └─ content.SetMain(keyword) / Main.Title = …
                                                 └─ content.AddKeyword(status)   ← extra card, deduped
                                               bind cards → rebuild layout → place beside rect → fade in
 pointer exits / object disabled / pointer pressed ──► hidden
```

- **A tooltip is a stack of cards.** The first is the hovered thing; each extra card explains a keyword it
  mentions. `SetMain(keyword)` fills the main card from a keyword and stops it being added again as an extra.
- **Content is rebuilt on every open**, so sources can include live values. Sources are usually view components
  (they know the runtime state); keywords are usually assets (they explain general rules).
- **One tooltip at a time.** Showing another replaces it. A tooltip closed less than `switchWindow` ago lets the
  next open without the delay, so sweeping across a row of icons feels instant.
- **Hides** on pointer exit, when the trigger is disabled or destroyed (no exit event comes then), and on any
  pointer press (via `InputManager`). It stays closed until the pointer enters something again.
- **The tooltip never takes the pointer:** the controller adds a `CanvasGroup` to its object (or uses one already
  there) with `blocksRaycasts` off. The group's alpha is used for the fade; while hidden, the cards are inactive.

## Placement

Cards are created as children of the controller's own object, so a layout group there arranges them; there is no
separate panel. The controller measures the shown cards' combined rect after the layout runs, then moves its own
object so that rect sits in place. Any layout (vertical, horizontal, grid) and any rect size, anchors or pivot on
the controller object work.

It works in the root canvas's local space and reaches the hovered rect through screen space, so the hovered object
can be on another canvas (e.g. status icons on the `Game` scene canvas) as long as the same camera sees both. It
works with world-space canvases matched to the camera and with screen-space canvases.

- The stack opens beside the hovered rect, top edges level, on the side `preferRight` picks; it flips when that
  side has no room, then is clamped inside the root canvas's rect with `edgePadding`.
- The layout is rebuilt **twice** before measuring. With nested Content Size Fitters (text that sizes itself inside
  a card that sizes to its children, under a layout group that doesn't control child size), one pass sizes each
  card from its text's previous size, so the stack would be measured at the last tooltip's size and flip or clamp
  wrongly.
- While shown, it is placed again every `LateUpdate`, so it follows a UI anchor that moves and any layout change
  the canvas makes after opening. It closes if a UI anchor is destroyed.

## TooltipSettingsSO

| Field | Default | Meaning |
|---|---|---|
| `showDelay` | 0.3 s | Rest time before a tooltip opens (unscaled time) |
| `switchWindow` | 0.2 s | A tooltip closed this recently lets the next one skip the delay |
| `fadeDuration` | 0.08 s | Fade in. 0 appears at once |
| `preferRight` | on | Side to open on before flipping |
| `gap` | 0.25 | Space between the hovered rect and the tooltip, in canvas units |
| `edgePadding` | 0.25 | Closest the tooltip comes to the canvas edge, in canvas units |
| `increasedColour` | green | A live number raised by modifiers |
| `decreasedColour` | red | A live number lowered by modifiers |

## Scene setup (UI scene)

On the UI scene's world-space canvas (matched to the camera), on top of everything else:

1. A **Tooltip** object, last child of the canvas so it draws on top, with a `TooltipController` and a
   `Vertical Layout Group` whose spacing is the gap between cards (0.125 in the UI scene; Child Alignment Upper
   Left). Assign `settings` and `cardPrefab`.
2. A **card prefab** (`Assets/Prefabs/UI/Tooltip/TooltipCardView.prefab`) with a `TooltipCardView` on its root, a
   background Image, a layout group and a `Content Size Fitter`, and children for `titleText`, optional
   `subtitleText`, `bodyText` and optional `iconImage`. Limit the text width (a Layout Element) so long text wraps.
   Turn **Raycast Target off** on every graphic.

Hovering a UI object needs a `GraphicRaycaster` on its canvas (with the camera assigned, which
`CanvasCameraAssigner` does) and the `EventSystem` in `GameUtilities`. Nothing in front of it may block raycasts.

## Making something hoverable

UI object:

```csharp
public class CharmIconView : MonoBehaviour, ITooltipSource
{
    public void BuildTooltip(TooltipContent content)
    {
        content.Main.Title = charm.DisplayName;
        content.Main.Body = charm.Description;
        content.AddKeyword(poison); // a StatusDataSO, explained in an extra card
    }
}
```

Add a `TooltipTrigger` to the same object (or call `TooltipTrigger.SetSource` to point it elsewhere). Any raycast
target Graphic on the object or its children triggers it.

Something that isn't UI (a sprite) calls the controller itself with its world bounds:
`TooltipController.instance.Show(source, worldBounds)`, and `Hide(source)` when the pointer leaves. The bounds are
projected through the tooltip canvas's camera. A source is identified by reference, so pass a new one for each
thing hovered.

## Hooked up so far

- **Status icons:** `StatusIconView` is a source and adds a `TooltipTrigger` to itself in `Init` (one already on
  the prefab is used instead). Its tooltip is the status's card.
- **Statuses** are keywords: `StatusDataSO.BuildCard` shows the name, "Buff" or "Debuff", the icon and colour, and
  `Description` (the asset's text, or one written from its settings by `GenerateDescription()` when that is empty;
  see [Combat › Statuses](Combat.md#statuses)). `BuildCard` is virtual too.
- **Tiles on the board:** `BoardView` shows a tile's tooltip beside its cell, with live numbers (see
  [Board View › Tile tooltips](BoardView.md#tile-tooltips)).
- **Tiles in UI** (tile choice cards, the deck screen, anything drawn with a `TileImage`): `TileImage` is a source
  and, unless its `showTooltip` is off, makes its shape layer a raycast target and adds a `TooltipTrigger` to itself
  when it first draws. Base numbers, since these tiles aren't about to fire and menus also show outside fights.
  Pointer events bubble, so the button holding the tile still gets clicks.
- **Enemy intent:** hovering the intent text shows the intent with live numbers (see
  [Encounter › Intent tooltip](Encounter.md#intent-tooltip)).
- **Not hooked up:** reward list rows. Their titles ("10 Coins", "Choose a Tile") say everything a tooltip would;
  charm rewards will need one.

## Tiles

`TileTooltipSource` (`Assets/Scripts/Tiles/`, plain C#) builds a tile's tooltip from a `Tile` (on the board) or a
`TileDataSO` (deck screen, rewards), plus an optional `Combat`. `EffectDescriber` is shared with intent tooltips,
where its `Owner` is the enemy:

- **Title:** `TileDataSO.DisplayName`. **Subtitle:** "Red Tile", "Colourless Tile" or "Red Combo Tile". A fallback
  filler with no data is just "Red Tile".
- **Body:** one line per effect, in firing order, from `TileEffect.Describe(EffectDescriber)`. Each effect writes
  its line from its own tuning values, so the text is never out of date. Null entries are skipped; an effect that
  doesn't override `Describe` adds nothing.
- **Keyword cards:** `ApplyStatusEffect` adds its status, so a Poison tile also explains Poison.
- **Live numbers:** with a fight, damage goes through `Combat.PreviewDamageDealt` (Strength, Weak, the enemy's
  Vulnerable, charms) and block through `Combat.PreviewBlockGained` (Dexterity, Frail). `EffectDescriber.Number`
  colours a number that modifiers changed: `increasedColour` when raised, `decreasedColour` when lowered (on
  `TooltipSettingsSO`). Without a fight the base numbers are shown, uncoloured.

| Effect | Text |
|---|---|
| `DealDamageEffect` | Deal 6 damage. |
| `GainBlockEffect` | Gain 5 Block. |
| `HealEffect` | Heal 2. |
| `GainCoinsEffect` | Gain 1 coin. / Gain 3 coins. |
| `PaydayEffect` | Deal 1 damage per 10 coins you have. (rate only; the describer has no purse) |
| `ColourCountDamageEffect` | Deal 1 damage per other red tile on the board. |
| `CleanseEffect` | Remove 1 debuff stack. / Remove 2 debuff stacks. |
| `ShatterEffect` | Remove all enemy block. / Remove 5 enemy block. |
| `ApplyStatusEffect` | Apply 3 Poison. (enemy) / Gain 2 Strength. (owner); negative stacks: Remove … from the enemy. / Lose … |
| `LineClearEffect` | Destroy its whole row or column. |
| `ColourBombEffect` | Swap with a tile to destroy every tile of its colour. |
| `LaserEffect` | Destroy a random tile / Destroy 3 random tiles, plus ", aiming for tiles with effects first." when that is on |
| `ExplosionEffect` | Destroy the 3x3 area around it. |

## Not built yet

- Charm rewards. (Charm bar icons are hooked up: `CharmIconView` is a source and shows `CharmDataSO`'s card; see
  [Charms](Charms.md#charm-bar).)
- Keyword tags in hand-written text and a `KeywordSO` for keywords that aren't statuses (Block, Striped).
- Refreshing an open tooltip when its values change.
