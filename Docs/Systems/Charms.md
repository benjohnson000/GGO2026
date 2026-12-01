# Charms

`Assets/Scripts/Charms/`: passive items the player keeps for the run (see
[DESIGN.md › Charms](../DESIGN.md#charms)). A charm is a [`CombatListener`](Combat.md#listeners) owned by the player,
so it uses the same modifier and trigger hooks as statuses, plus board triggers for matches and destroyed tiles.

| Type | Role |
|---|---|
| `CharmDataSO` | A charm's asset: name, icon, colour, description. Subclass it for behaviour. A tooltip keyword |
| `Charm` | Its behaviour in one fight. A `CombatListener` with `Data`, `Context` and `Trigger(combat)` |
| `CharmContext` | Run data a charm may read: `Deck`, `Coins` (either can be null) |
| `PlayerCharms` | Singleton in the UI scene. Owns the run's charms and makes each fight's `Charm`s |
| `CharmTriggeredAction`, `CharmTriggeredEvent` | "This charm did something", so its icon flashes in order with the fight |
| `CharmBarView`, `CharmIconView` | The charm bar in the top bar and one icon in it |
| `Library/` | The charms themselves, one `…CharmSO` + `…Charm` pair each |

## How a charm runs

1. `PlayerCharms` holds a list of `CharmDataSO`s for the run. `Add(data)` / `Remove(data)` change it (raising
   `Changed`) and call the asset's `OnGained` / `OnLost` with a `CharmContext`, for effects outside fights such as a
   [`BirdFlock`](AmbientBirds.md#charm-hooks) bonus.
2. At the start of every fight, `EncounterView.Start` calls `PlayerCharms.CreateCharms()`, which makes a fresh `Charm`
   from each asset (`CharmDataSO.CreateCharm()`) and sets its `Data` and `Context`, and adds each to the `Combat` for
   the player. A fresh instance per fight means per-fight state ("the first 5-match each fight") resets by itself.
   This happens before `Encounter.Begin`, so charms see `OnFightStarted`.
3. From then on the charm is a listener like any status: its hooks run in [listener order](Combat.md#listeners)
   (the player's statuses, then charms in the order gained). Like every listener it never changes the fight
   directly; it calls `combat.Enqueue(...)`.

Without a `PlayerCharms` (the UI scene not loaded), the fight logs a warning and has no charms.

## Hooks

Everything on [`CombatListener`](Combat.md#listeners), including these added for charms:

| Hook | Runs | Use |
|---|---|---|
| `OnFightStarted(combat)` | Once, in `Encounter.Begin`, after both sides' starting statuses and before the first intent. Not a turn start, so block gained here lasts until the enemy acts | "Start each fight with…" |
| `OnMatch(combat, MatchEvent)` | As the board logs each match, before its tiles are destroyed or fire. `Cascade` is 0 for the swap's own matches | "Your first 5-match each fight…", "every 3rd cascade…" |
| `OnTileDestroyed(combat, TileDestroyedEvent)` | As each tile leaves the board, before its own effects fire. `Cause` is the effect that destroyed it, or null when it was matched or fired by a swap | "Filler tiles deal 1 damage when matched", "destroying a black tile…" |

Board triggers stop once the fight is over, so the [victory finale](Board.md#victory-finale) sets off nothing. They
also run during a fallback reshuffle's cascades, like any match.

Charms should use the additive hooks (`ModifyOutgoingDamage`, `ModifyBlockGained`, `ModifySwapsPerTurn`, …), not the
multipliers, as DESIGN.md asks. Modifiers also run for previews and tooltips, so they must have no side effects.

## Flashing the icon

Call `Trigger(combat)` when the charm does something, **before** queueing what it does. It queues a
`CharmTriggeredAction`, which logs a `CharmTriggeredEvent` (target: the charm's owner) in the fight's event list. When
`EncounterView` shows that event, in order with everything else, it calls `PlayerCharms.ShowTriggered(data)`, which
raises `TriggerShown`; `CharmBarView` pulses every icon of that charm. So the flash appears just before the hit or
block it explains, after any projectile ahead of it has landed.

A modifier can't call `Trigger` (it also runs for previews). Flash from the matching trigger instead, as
`LeastCommonColourCharm` does from `OnDamageDealt`; the flash then follows the boosted hit.

## Where reactions are shown

What a charm queues from a board trigger is resolved straight away and attached to the board event
(`MatchEvent.CombatEvents`, `TileDestroyedEvent.CombatEvents`), the same way tile effects attach theirs. `BoardView`
plays them once the tiles have popped, flying from the tile (or the middle of the match) in the tile's colour with the
encounter's default projectile. See [Board View](BoardView.md). Reactions to anything else (a hit, a countdown, a
turn) are part of that action's events and play like any other listener's.

## Making a charm

1. In `Assets/Scripts/Charms/Library/`, add `MyCharmSO : CharmDataSO` with `[CreateAssetMenu(menuName =
   "GGO2026/Charm/My Charm")]`, its tuning values as serialized fields, and
   `public override Charm CreateCharm() => new MyCharm(this);`.
2. Add `MyCharm : Charm`, taking the asset in its constructor, and override the hooks it needs. Check `Owner` in
   triggers to tell the player from the enemy.
3. Create the asset (**Create › GGO2026 › Charm › …**), give it a name, icon and description, and add it to
   `PlayerCharms`' **Starting Charms** to try it.

Keep tuning on the asset. Override `CharmDataSO.BuildCard` to put live values in the tooltip text if needed. A plain
`CharmDataSO` (**Create › GGO2026 › Charm › Plain Charm**) does nothing; it suits placeholders.

## Sample charms (`Library/`)

From the example list in DESIGN.md:

| Charm | Asset menu | Behaviour | Fields |
|---|---|---|---|
| Least Common Colour | Charm › Least Common Colour | Attack hits from a tile of the colour the deck has fewest of (among colours it has; ties all count) deal +`bonus`, per tile like Strength. Flashes after each boosted hit | `bonus` 2 |
| Filler Damage | Charm › Filler Damage | Each filler tile matched (not hit by an effect) deals `damage` to the enemy, as an attack in the tile's colour, flying from the tile | `damage` 1 |
| Countdown Block | Charm › Countdown Block | When the enemy's countdown ticks down to 1 while its intent has an attack, gain `block` | `block` 3 |

## Charm bar

`CharmBarView` sits in the UI scene's top bar. It makes a copy of `iconPrefab` (a `CharmIconView`) as a child of
itself for each charm, in the order gained, and rebuilds when `PlayerCharms.Changed` fires. Put a layout group on
the bar to place them.

`CharmIconView` (on the icon prefab's root):

| Field | Default | Meaning |
|---|---|---|
| `iconImage` | – | Gets the charm's icon and colour. Must be a raycast target for the tooltip |
| `flash` | – | Optional `GraphicFlash` (e.g. on the icon Image, with the `GGO2026/UI Flash` shader), played on trigger |
| `pulseScale` | 1.4 | Scale at the top of the trigger pulse |
| `pulseDuration` | 0.3 s | Pulse out and back |

Hovering an icon shows the charm's [tooltip](Tooltips.md) card (name, "Charm", icon, description). The view adds a
`TooltipTrigger` to itself unless the prefab has one.

### Scene setup (UI scene)

1. Add an empty object with a `PlayerCharms` component (next to `PlayerDeck` is fine). Optionally fill
   **Starting Charms**.
2. Make the icon prefab: a UI object with a `CharmIconView`, and a child `Image` for the icon (raycast target on),
   assigned to `iconImage`. Optionally add a `GraphicFlash` to that Image and assign it to `flash`.
3. In the top bar, add a `RectTransform` with a `CharmBarView` and a `HorizontalLayoutGroup`, and assign the
   prefab to `iconPrefab`.

## Not built yet

- Charm rewards, shops and treasure events. Charms will be earned from all three; whether there is a charm limit
  is still open. Until then, use **Starting Charms**.
- Charms that change run state between fights through hooks (`OnGained`/`OnLost` exist, but there is no
  "fight ended" hook; use `OnCombatantDied` within a fight).
- Saving charms (no run save yet).
- Tooltips that mention charms as keywords elsewhere (reward rows).
