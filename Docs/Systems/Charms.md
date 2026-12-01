# Charms

`Assets/Scripts/Charms/`: passive items the player keeps for the run (see
[DESIGN.md › Charms](../DESIGN.md#charms)). A charm is a [`CombatListener`](Combat.md#listeners) owned by the player,
so it uses the same modifier and trigger hooks as statuses, plus board triggers for matches and destroyed tiles.

| Type | Role |
|---|---|
| `CharmDataSO` | A charm's asset: name, icon, description, `pulseOnTrigger`. Subclass it for behaviour. A tooltip keyword |
| `CharmBoardEffect` | A tile effect a charm asked the board to fire (`FireBoardEffect`), held by `Combat` until the board takes it |
| `Charm` | Its behaviour in one fight. A `CombatListener` with `Data`, `Context`, `Trigger(combat)`, `SetCounter(combat, value)`, `GainCoins(combat, amount)` and `FireBoardEffect(…)` |
| `CharmContext` | Run data a charm may read: `Deck`, `Coins` (either can be null) |
| `PlayerCharms` | Singleton in the UI scene. Owns the run's charms and makes each fight's `Charm`s |
| `CharmTriggeredAction`, `CharmTriggeredEvent` | "This charm did something", so its icon flashes in order with the fight |
| `CharmCounterAction`, `CharmCounterChangedEvent` | "This charm's counter is now N", so its icon's count updates in order with the fight |
| `CharmCoinsAction`, `CharmCoinsGainedEvent` | "This charm gave N coins" ([`GainCoins`](#gaining-coins)), so they fly to the counter in order with the fight |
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

Charms should use the additive hooks (`ModifyOutgoingDamage`, `ModifyBlockGained`, `ModifySwapsPerTurn`,
`ModifyLaserCount`, …), not the
multipliers, as DESIGN.md asks. Modifiers also run for previews and tooltips, so they must have no side effects.

## Flashing the icon

Call `Trigger(combat)` when the charm does something, **before** queueing what it does. It queues a
`CharmTriggeredAction`, which logs a `CharmTriggeredEvent` (target: the charm's owner) in the fight's event list. When
`EncounterView` shows that event, in order with everything else, it calls `PlayerCharms.ShowTriggered(data)`, which
raises `TriggerShown`; `CharmBarView` pulses every icon of that charm, unless the asset's **Pulse On Trigger**
(`CharmDataSO.PulseOnTrigger`, on by default) is off. So the flash appears just before the hit or
block it explains, after any projectile ahead of it has landed.

A modifier can't call `Trigger` (it also runs for previews). Flash from the matching trigger instead, as
`LeastCommonColourCharm` does from `OnDamageDealt`; the flash then follows the boosted hit.

## Counters

A charm can show a number on its icon, e.g. "every 8th tile destroyed fires a laser" showing the tiles left. Call
`SetCounter(combat, value)` from a trigger (never a modifier); `null` hides it. `Charm.Counter` holds the last value
set. It works like `Trigger`: it queues a `CharmCounterAction`, which logs a `CharmCounterChangedEvent`; when
`EncounterView` shows it, `PlayerCharms.ShowCounter(data, value)` raises `CounterShown` and `CharmBarView` sets the
count on every icon of that charm. So the count changes in step with the hits around it.

- Counters start hidden. `PlayerCharms.CreateCharms` clears every shown counter at the start of each fight, because
  each fight has fresh `Charm`s. A charm that always shows a counter sets it in `OnFightStarted`.
- `PlayerCharms` remembers the last shown values (`GetShownCounter`), so icons rebuilt mid-fight keep them.
- Copies of a charm held twice share one shown counter, as they share the trigger flash.
- A count that should carry over between fights needs run state, which doesn't exist yet.

## Gaining coins

`GainCoins(combat, amount, style = null)` gives the player coins at any point in a fight, including the enemy's turn
(unlike a `GainCoinsEffect` sent through `FireBoardEffect`, which waits for the next swap). Call it from a trigger
(never a modifier), after `Trigger`. It queues a `CharmCoinsAction`; as that resolves, `Combat.ResolveCharmCoins` adds
the coins to `Context.Coins` and logs a `CharmCoinsGainedEvent`. When `EncounterView` shows the event, it calls
`CoinsView.ShowGain`, flying the coins from the charm's icon (or the player, without a charm bar) in `style` (null:
the counter's default). Nothing happens for 0 or less, or without a purse (UI scene not loaded).

## Firing board effects

A charm can act on the board with `FireBoardEffect(combat, effect, colour)`, passing a `TileEffect`, usually one
picked on the charm's asset (`[SerializeReference, Polymorphic]`, as tiles hold theirs), and the colour to tint its
projectiles. Call `Trigger` first so the icon flashes.

1. The request goes to `Combat.RequestBoardEffect` and waits there: a charm can't change the board from inside a hook.
2. The `Board` takes requests (`Combat.TryTakeBoardEffect`) in each cascade once that cascade's tile effects have all
   fired, before combos are placed and tiles fall. Each request fires like a tile effect, with no tile
   (`TileEffectContext.Tile` is null) from a cell just above the board's top middle. Then the effects of the tiles it
   destroyed fire, and any requests those raise are taken in turn. See [Board › Resolve loop](Board.md#resolve-loop-cascades).
3. Its `TileEffectActivatedEvent` has `Charm` and `CharmColour` set and `Tile` null. Tiles it destroys have it as
   their `Cause`, so they don't count as matched.
4. `BoardView` sends its projectiles (to tiles, and to combatants for combat effects) from the charm's icon
   (`CharmBarView.TryGetIconPosition`), in the effect's own `Projectile` style (or its kind's default), tinted
   `CharmColour`. Without a charm bar they come from above the board.

With no tile, damage has no colour (`TileColour.None`). Lasers, colour bombs, damage, block, heal, statuses and coins
work as on a tile; line clears and explosions centre on the cell above the board, so they hit little. Requests raised after the fight ends are dropped, and a
request raised outside a board resolve (e.g. on the enemy's turn) waits for the next swap.

## Firing combat effects

Board effects only fire while a swap resolves. To use a combat tile effect (`DealDamageEffect`, `GainBlockEffect`,
`HealEffect`, `ApplyStatusEffect`) at any other time, such as at the end of a turn, call
`CombatTileEffect.CreateCharmAction(combat, Data)` and queue the action it returns (null: nothing to do). It runs with
no board or tile, and a hit it deals has `SourceCharm` set, so it flies from the charm's icon (see below).
`TurnEndEffectCharm` does this for combat effects and sends anything else through `FireBoardEffect`.

## Where reactions are shown

What a charm queues from a board trigger is resolved straight away and attached to the board event
(`MatchEvent.CombatEvents`, `TileDestroyedEvent.CombatEvents`), the same way tile effects attach theirs. `BoardView`
plays them once the tiles have popped, flying from the tile (or the middle of the match) in the tile's colour with the
encounter's default projectile. See [Board View](BoardView.md). Reactions to anything else (a hit, a countdown, a
turn) are part of that action's events and play like any other listener's.

To make a charm's hit fly from its own icon instead, set `SourceCharm` on its `DamageInfo` (e.g.
`new DealDamageAction(new DamageInfo(Owner, target, amount) { SourceCharm = settings })`). It launches once the hits
ahead of it have landed (earlier charm shots don't hold it back), in the asset's `HitProjectile` (override it to expose a field, as `TileHitDamageCharmSO`
does; null uses the encounter's default) tinted `HitProjectileColour`, at least `HitInterval` seconds after that
charm's previous shot (later ones wait their turn). See [Combat › projectiles](Combat.md).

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
| Filler Damage (plain tiles) | Charm › Filler Damage | Each plain tile (no effect, fillers included) that is matched (not hit by an effect) deals `damage` to the enemy, as an attack in the tile's colour, flying from the tile. Classes keep the old "Filler" name | `damage` 1 |
| Countdown Block | Charm › Countdown Block | When the enemy's countdown ticks down to 1 while its intent has an attack, gain `block` | `block` 3 |
| Small Hits | Charm › Small Hits | A hit that would cost the player 2 to `maxDamage` health (after block) costs 1, through `ModifyHealthLost`, so damage previews show it too. Any damage kind counts. Flashes after each softened hit (judged by its unblocked damage, so a hit a status already capped into range doesn't flash) | `maxDamage` 5 |
| Tile Hit Damage | Charm › Tile Hit Damage | After each hit a tile's damage effect lands on the enemy (`DamageInfo.SourceTile` set, even if blocked), deals `damage` more as an attack (`SourceCharm` set), flying from the charm's icon once the tile's hit has landed. Its own hits have no tile, so they don't retrigger it; nor do other charms' hits or effects a charm fired | `damage` 1, `projectile` (empty: the encounter's default), `projectileColour` white, `shotInterval` 0.1 s (minimum gap between its shots) |
| Starting Status | Charm › Starting Status | In `OnFightStarted`, applies `stacks` of `status` to the player (after their starting statuses, through the normal pipeline, so Artifact can negate a debuff). Flashes as it applies. With no description on the asset, the tooltip reads "Start each fight with X Y." | `status` (required), `stacks` 1 |
| Turn End Effect | Charm › Turn End Effect | When the player's turn ends (after the last swap or End Turn), flashes and fires each of `effects` in order. Combat effects happen at once through [`CreateCharmAction`](#firing-combat-effects) (hits fly from the icon); board effects (laser, colour bomb, coins, …) go through `FireBoardEffect`, so they wait for the next swap | `effects` (Deal Damage 3), `projectile` (empty: the encounter's default), `projectileColour` white, `shotInterval` 0.1 s |
| Damage Coins | Charm › Damage Coins | After each hit that costs the player health (`DamageEvent.HealthLost` > 0: past block and after softening such as Small Hits; any damage kind), flashes and [gains](#gaining-coins) that many coins, flying from the icon | `coinProjectile` (empty: the counter's default) |
| Counter Effect | Charm › Counter Effect | Counts every tile destroyed (matched, by effects, or by its own effect); every `tilesPerTrigger`th fires `effect` from the charm's icon as a [board effect](#firing-board-effects). Pick the effect type, its tuning and its `Projectile` style on the asset. Shows the tiles left as its [counter](#counters). Restarts each fight | `tilesPerTrigger` 8, `effect` a laser (1 tile, effects first), `projectileColour` white |
| Extra Laser | Charm › Extra Laser | Laser tiles fire `extraLasers` more lasers, from the tile, through `ModifyLaserCount` (so laser tile tooltips show the raised count). Lasers a charm fires are unchanged. Flashes as each laser tile is destroyed, just before it fires | `extraLasers` 1 |
| Victory Heal | Charm › Victory Heal | When the enemy dies (`OnCombatantDied`) and the player is alive, flashes and heals the player `heal`, up to max health. Once per fight: later overkill hits fire no triggers. With no description on the asset, the tooltip reads "After defeating an enemy, gain X health." Has no lasting effect until player health carries over between fights (not built yet) | `heal` 6 |

## Charm bar

`CharmBarView` sits in the UI scene's top bar. It makes a copy of `iconPrefab` (a `CharmIconView`) as a child of
itself for each charm, in the order gained, and rebuilds when `PlayerCharms.Changed` fires. Put a layout group on
the bar to place them. `CharmBarView.Active` is the enabled bar, and `TryGetIconPosition(charm, out position)`
gives an icon's world position (the UI canvas is world space), e.g. for a charm's laser.

`CharmIconView` (on the icon prefab's root):

| Field | Default | Meaning |
|---|---|---|
| `iconImage` | – | Gets the charm's icon, untinted (the Image keeps its own colour). Must be a raycast target for the tooltip |
| `flash` | – | Optional `GraphicFlash` (e.g. on the icon Image, with the `GGO2026/UI Flash` shader), played on trigger |
| `countText` | – | Optional `TMP_Text` showing the charm's [counter](#counters). Hidden (set inactive) while there is none |
| `countRoot` | – | Optional object (e.g. the count's background) shown only while there is a counter |
| `pulseScale` | 1.4 | Scale at the top of the trigger pulse |
| `pulseDuration` | 0.3 s | Pulse out and back |

Hovering an icon shows the charm's [tooltip](Tooltips.md) card (name, "Charm", icon, description). The view adds a
`TooltipTrigger` to itself unless the prefab has one.

### Scene setup (UI scene)

1. Add an empty object with a `PlayerCharms` component (next to `PlayerDeck` is fine). Optionally fill
   **Starting Charms**.
2. Make the icon prefab: a UI object with a `CharmIconView`, and a child `Image` for the icon (raycast target on),
   assigned to `iconImage`. Optionally add a `GraphicFlash` to that Image and assign it to `flash`. For counters,
   add a child count object (e.g. a small background) assigned to `countRoot`, with a TextMesh Pro text inside it
   assigned to `countText`. Turn off raycast target on both so they don't block the tooltip.
3. In the top bar, add a `RectTransform` with a `CharmBarView` and a `HorizontalLayoutGroup`, and assign the
   prefab to `iconPrefab`.

## Not built yet

- Charm rewards, shops and treasure events. Charms will be earned from all three; whether there is a charm limit
  is still open. Until then, use **Starting Charms**.
- Charms that change run state between fights through hooks (`OnGained`/`OnLost` exist, but there is no
  "fight ended" hook; use `OnCombatantDied` within a fight).
- Saving charms (no run save yet).
- Tooltips that mention charms as keywords elsewhere (reward rows).
