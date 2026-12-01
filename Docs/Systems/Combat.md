# Combat (health, block, statuses)

`Assets/Scripts/Combat/`: the fight between the player and one enemy. Like the [Board](Board.md), the rules
are plain C# that resolve instantly and return an ordered list of events; views only play them back.

| Type | Role |
|---|---|
| `Combatant` | One side: `Health`, `MaxHealth`, `Block`, `IsDead`, `Statuses`. Holds state only. |
| `Combat` | Owns both combatants, the action queue and non-status listeners. All changes go through it. |
| `CombatAction` (`Actions/`) | A queued change: `DealDamageAction`, `GainBlockAction`, `RemoveBlockAction` (amount, 0 = all; ignores modifiers), `HealAction`, `GainMaxHealthAction` (raises max health and heals the same amount), `ApplyStatusAction`, `CleanseAction` (removes debuff stacks, newest debuff first), `StartTurnAction`, `EndTurnAction`, `EndSwapAction`, `SetCountdownAction`, `ChangeCountdownAction`, `StartFightAction`, `NotifyMatchAction`, `NotifyTileDestroyedAction`. |
| `CombatEvent` (`Events/`) | What happened. Carries the values after the change. |
| `DamageInfo`, `DamageKind` | One hit going through the damage pipeline. |
| `CombatListener` | Base for statuses, charms and affixes: modifier and trigger hooks. |
| `StatusEffect`, `StatusDataSO` (`Status/`) | A status's runtime stacks and behaviour, and its asset. |
| `PoisonStatusSO`, `PoisonStatus` | The first status, and the example to copy. |
| Core statuses (`Status/`) | Strength, Dexterity, Vulnerable, Weak, Frail, Artifact, Thorns, Regen, Plated Armor, Ritual, Dread, Metallicize, Barricade, Intangible, Beat of Death (Burn is a Poison asset). See [Core statuses](#core-statuses). Interrupt (`InterruptStatusSO`) and Damage Cap (`DamageCapStatusSO`), usually starting statuses: see [Encounter › Interrupts](Encounter.md#interrupts) and [Damage cap](Encounter.md#damage-cap). |
| `StatusStacks` | Serializable status + stacks, for `CombatantDataSO.startingStatuses` (applied by `Encounter.Begin`). |
| `DurationStatusSO`, `DurationStatus` | Base for statuses whose stacks are turns (Vulnerable, Weak, Frail). |
| `CombatantDataSO` | Name, max health and portrait [poses](#poses) for a player or enemy. |
| `CombatantPoses`, `CombatantPose` | The portrait sprites for idle, attack, hurt and defeated, and how long the brief ones last. See [Poses](#poses). |
| `DamagePreview`, `PreviewedDamage` | What statuses will cost at the owner's next turn start. See [Damage preview](#damage-preview). |
| `CombatantView`, `EncounterView` (`View/`) | Placeholder UI and the scene component that builds a `Combat`. |
| `HealthBarView`, `HealthBarModel`, `HealthBarSettingsSO` (`View/`) | Layered health bar, its underfill logic and its tuning. See [Health bar](#health-bar). |
| `StatusRowView`, `StatusIconView` (`View/`) | Status icons under each combatant (block is on the health bar). See [Status icons](#status-icons). |
| `DamageProjectile` (`View/`) | Prefab component for any tile effect in flight (to a combatant, or a laser to a tile), despite the name. See [Views](#views). |
| `ProjectileStyleSO` (`View/`) | Which projectile prefab an effect uses and how it flies, lands and sounds. See [Projectile styles](#projectile-styles). |

## Public API

```csharp
Combat combat = new Combat(playerData.CreateCombatant(), enemyData.CreateCombatant());
List<CombatEvent> events = combat.Execute(new DealDamageAction(source, target, 3, TileColour.Red));
List<CombatEvent> events = combat.StartTurn(combat.Enemy);

combat.Enqueue(actionA);                  // queue several, then
List<CombatEvent> events = combat.Resolve();

combat.AddListener(charm, combat.Player); // charms, affixes (statuses are added by ApplyStatusAction)
DamagePreview preview = combat.PreviewDamage(combat.Enemy); // changes nothing

// Live numbers for tooltips; change nothing. Damage is before block, after every modifier on both sides.
int damage = combat.PreviewDamageDealt(combat.Player, combat.Enemy, 6, DamageKind.Attack, TileColour.Red);
int block = combat.PreviewBlockGained(combat.Player, 5);
```

`Combatant` setters are `internal`. Nothing outside `Combat` should change a combatant.

## Action queue

Every change is a `CombatAction`. `Resolve` runs the queue in order until it is empty. A listener that
reacts to something calls `combat.Enqueue(...)`. The new action runs after those already queued, in the
same resolve, and its events go into the same list.

- Listeners **never change a combatant directly** and never run actions themselves. This keeps chains in a
  predictable order and stops two triggers from recursing into each other.
- `Execute`/`Resolve` called during a resolve just queue the action and return an empty list. The outer
  resolve runs it.
- `MaxActionsPerResolve` (1000) stops runaway trigger loops, logs a warning and clears the queue.
- Actions targeting a dead combatant do nothing, except damage and statuses on a dead enemy (see [Overkill](#overkill)).

## Damage pipeline

`DealDamageAction` → `Combat.ResolveDamage`:

1. The **attacker's** listeners run `ModifyOutgoingDamage` (skipped when `Source` is null, as for poison).
2. The **target's** listeners run `ModifyIncomingDamage`.
3. Multipliers: the attacker's `GetOutgoingDamageMultiplier` and the target's `GetIncomingDamageMultiplier` are
   multiplied together and applied once, rounded down (as in Slay the Spire: Strength, then Weak, then
   Vulnerable, then block). A tiny margin stops float error rounding exact results down.
4. The amount is clamped to 0 or more. Block absorbs what it can unless `IgnoresBlock` is set.
5. Health drops: the player's never below 0, the enemy's below 0 too. A `DamageEvent` is logged, then every
   listener gets `OnDamageDealt`.
6. At 0 health or less the target dies: `IsDead`, `CombatantDiedEvent`, `OnCombatantDied`.

`DamageInfo` also says where a hit came from: `Source` (the combatant, or null), `Kind`, `Colour`, `SourceStatus`
(poison, Thorns…), `SourceTile` (the tile whose `DealDamageEffect` dealt it directly; null for statuses, enemies,
charms and effects a charm fired) and `SourceCharm` (a charm that dealt it itself; its view flies from the charm's icon).

### Overkill

The enemy's health can go below 0, so the killing blow and every hit after it count down past zero (e.g.
`-23 / 40`), which makes the [victory finale](Board.md#victory-finale) pay off. Hits on a dead enemy still go
through modifiers and block and log a `DamageEvent` (so projectiles fly and the portrait flashes), but fire no
`OnDamageDealt` and can't kill again. Statuses applied to a dead enemy likewise change its stacks and log a
`StatusChangedEvent` (so poison tiles still fly), but fire no `OnStatusChanged`, and a dead enemy never takes
another turn, so they never tick. The player's health stops at 0, and a dead player takes no more hits.
Overkill isn't used for anything else yet.

`DamageEvent` fires even when block absorbs the whole hit. For "whenever you take damage", check
`HealthLost > 0`.

All `Modify*` hooks must be free of side effects, because [previews](#damage-preview) run the damage and
block-loss ones for hits that haven't happened. "The first hit each fight deals less" reduces in the
modifier and gets used up in `OnDamageDealt`.

Charms should use the additive hooks (DESIGN.md asks charms to stay additive). The multiplier hooks are for
statuses such as Weak and Vulnerable, and later colour weaknesses.

`DamageKind` is `Attack` (tiles, enemy attacks), `Status` (poison), `Thorns` or `Dread`. Strength, Weak, Vulnerable
and Thorns only act on `Attack`.

Block gained goes the same way: `ModifyBlockGained` (Dexterity), then `GetBlockGainedMultiplier` (Frail),
rounded down. This applies to every block gain, including enemy block intents, except a `GainBlockAction`
created with `ignoresModifiers: true`, which adds its amount as it is (block from statuses such as Plated Armor).

## Turns and block

`StartTurn(combatant)` logs `TurnStartedEvent`, then removes the combatant's block, then fires
`OnTurnStarted` for every listener. The owner's listeners can reduce the block lost with `ModifyBlockLost`
(for example, a charm that keeps half). Per-turn poison ticks in `OnTurnStarted`, after block is gone.

`EndSwapAction` fires `OnSwapEnded(combat)` for every listener (the player's first). `Encounter.AdvanceSwap`
runs it once per accepted swap, before the countdown ticks, and stops there if someone died. Per-swap
poison ticks here; passives could use it too.

`EndTurn(combatant)` logs `TurnEndedEvent`, then fires `OnTurnEnded` for every listener.

`EndTurn` and `StartTurn` are called by [`Encounter`](Encounter.md) when the enemy's intent fires: the
player's turn ends, the enemy's turn starts, the intent's actions run, the enemy's turn ends, then the
player's turn starts. Swaps where the countdown only ticks are not turns.

The intent countdown is combat state too (`Combatant.IntentCountdown`, changed by `SetCountdownAction`
and `ChangeCountdownAction`), so statuses such as stun and charms can change it.

## Listeners

`CombatListener` has `Owner` and hooks that do nothing by default:

| Hook | Runs for | Use |
|---|---|---|
| `ModifyOutgoingDamage(combat, damage)` | Attacker's listeners | Strength, Weak, charms on your hits |
| `ModifyIncomingDamage(combat, damage)` | Target's listeners | Vulnerable, resistances |
| `GetOutgoingDamageMultiplier`, `GetIncomingDamageMultiplier` | Attacker's / target's listeners | Weak, Vulnerable. Return a multiplier (1 = none) |
| `ModifyBlockGained(combat, amount)` | Owner's listeners | Block bonuses (Dexterity) |
| `GetBlockGainedMultiplier(combat, amount)` | Owner's listeners | Frail |
| `NegatesStatus(combat, status, stacks)` | Target's listeners | Artifact. True cancels the application; a status that does so loses 1 stack at once |
| `ModifyBlockLost(combat, amount)` | Owner's listeners | Keep some block between turns |
| `ModifyHealthLost(combat, damage, healthLost)` | Target's listeners | Cap the health a hit costs, after block (Damage Cap, Interrupt without overkill). Can only lower it. Skipped for hits on a dead enemy. Also runs for previews |
| `ModifySwapsPerTurn(combat, swaps)` | Owner's listeners (the player) | Charms that give more swaps per turn. Read by `Combat.GetSwapsPerTurn` at each turn start |
| `ModifyLaserCount(combat, count)` | Owner's listeners (the player) | Charms that make laser tiles fire more lasers. Read by `Combat.GetLaserCount` when a `LaserEffect` on a tile fires (not one a charm fires) and in its tooltip |
| `ModifyExplosionRadius(combat, radius)` | Owner's listeners (the player) | Charms that make bomb tiles explode wider. Read by `Combat.GetExplosionRadius` (at least 1) when an `ExplosionEffect` on a tile fires (not one a charm fires) and in its tooltip |
| `OnDamageDealt`, `OnBlockChanged`, `OnHealed`, `OnStatusChanged`, `OnTurnStarted`, `OnTurnEnded`, `OnSwapEnded`, `OnCountdownChanged`, `OnIntentChanged`, `OnCombatantDied` | Every listener | Triggers. Check `Owner` |
| `OnFightStarted(combat)` | Every listener (the player's first) | Once per fight, from `Encounter.Begin` (`StartFightAction`), after starting statuses, before the first intent |
| `OnMatch(combat, MatchEvent)`, `OnTileDestroyed(combat, TileDestroyedEvent)` | Every listener (the player's first) | Board triggers, called by the `Board` through `Combat.NotifyMatch` / `NotifyTileDestroyed` as it logs those events. Not once the fight is over. See [Charms](Charms.md#hooks) |

**Order:** listeners owned by the event's target come first, then the opponent's. Within one side,
statuses come first (in the order they were applied), then other listeners (in the order they were added).

Charms are listeners owned by the player, added by `EncounterView` at the start of each fight. See
[Charms](Charms.md).

Example charm, "whenever you take damage, apply 5 poison to the attacker":

```csharp
public override void OnDamageDealt(Combat combat, DamageEvent e)
{
    if (e.Target == Owner && e.HealthLost > 0 && e.Source != null)
        combat.Enqueue(new ApplyStatusAction(e.Source, poison, 5));
}
```

## Statuses

- A status is identified by its `StatusDataSO` **asset**, so make exactly one asset per status.
- `ApplyStatusAction(target, data, stacks)` adds stacks and creates the `StatusEffect` the first time.
  Negative stacks remove stacks. At 0 stacks the status is removed. Each change logs a `StatusChangedEvent`.
- A plain `StatusDataSO` (**Create › GGO2026 › Status › Plain Status**) is just a counter with no behaviour.
- `isDebuff` marks a status as harmful to its owner, so [Artifact](#core-statuses) negates it. Tick it on
  Vulnerable, Weak, Frail and Poison.
- Before stacks are added (more than 0, living target), the target's listeners get `NegatesStatus`. If one
  returns true, nothing is applied and no `StatusChangedEvent` is logged for it.
- To add a status with behaviour, subclass `StatusDataSO` and give it serialized tuning fields, then override
  `CreateEffect()` to return your own `StatusEffect` subclass, which overrides the hooks it needs. Copy
  `PoisonStatusSO` / `PoisonStatus`. Also override `GenerateDescription()` to write its tooltip text from those
  fields (`StacksText` and `PercentChangeText` help).
- **Description:** `StatusDataSO.Description` is the asset's `description`, or `GenerateDescription()` when that is
  empty, so tooltips follow the tuning values (e.g. Vulnerable's multiplier, Poison's tick type and decay). Every
  built-in status writes its own; a plain status has none. To edit the text, right-click the asset's Inspector
  header › **Fill Description From Settings**, which copies it into `description` (undoable), then change it there.
  Clear the field to go back to the generated text.

### Poison

**Create › GGO2026 › Status › Poison**. Each tick it deals damage equal to its stacks
(`DamageKind.Status`, no source), then loses `stacksLostPerTick` (default 1) stacks. `tickType`
(`StatusTickType`) sets when it ticks:

| `tickType` | Ticks |
|---|---|
| `PerTurn` (default) | At the start of its owner's turn (`OnTurnStarted`), i.e. when the enemy intent fires |
| `PerSwap` | After every accepted swap (`OnSwapEnded`), before the countdown ticks. Both sides' poison ticks |

`ignoresBlock` (default on) is a placeholder until the design settles it. Per turn, block is lost before
poison ticks, so the toggle only matters when block is preserved (`ModifyBlockLost`) or gained again first.
Per swap, block is not lost first, so the toggle matters more.

**Burn** is a second Poison asset with `stacksLostPerTick` set to 0 (the field allows 0), so it never decays.
It needs no code of its own. Give it its own name, icon and colour so its health bar band differs from poison's.

### Core statuses

Each has a **Create › GGO2026 › Status ›** menu item; make one asset per status. "Turn" is the owner's turn
(the enemy's when its intent fires, the player's right after).

| Status | Behaviour | Fields |
|---|---|---|
| **Strength** | +stacks damage on each `Attack` hit its owner deals, so per tile | – |
| **Dexterity** | +stacks block on each block gain, so per tile | – |
| **Vulnerable** | `Attack` damage taken × `damageTakenMultiplier` | 1.5, plus duration fields |
| **Weak** | `Attack` damage dealt × `damageDealtMultiplier` | 0.75, plus duration fields |
| **Frail** | Block gained × `blockGainedMultiplier`, after Dexterity | 0.75, plus duration fields |
| **Artifact** | Each stack negates one debuff application (whatever its stacks) | – |
| **Thorns** | Each `Attack` hit on its owner, even a fully blocked one, deals stacks damage back (`DamageKind.Thorns`, so it isn't modified and never chains). No answer to a killing blow | `projectile`: optional style, see below |
| **Regen** | At its owner's turn start, heals stacks, then loses `stacksLostPerTick` | 1 |
| **Plated Armor** | At its owner's turn end, gains stacks block, unchanged by Dexterity and Frail (`GainBlockAction` with `ignoresModifiers`). Each `Attack` hit that costs its owner health loses `stacksLostPerUnblockedHit`; fully blocked hits and non-attack damage don't | 1 |
| **Ritual** | At its owner's turn start, applies stacks of `strength`. Never decays | `strength`: the Strength asset |
| **Dread** | Slay the Spire 2's Doom. At its owner's turn end, if stacks ≥ health, deals a `DamageKind.Dread` hit for all remaining health, ignoring block (no source, so no attack pose). Never decays. The player's turn ends when the enemy's intent fires, so player Dread kills before the enemy acts. Shown on the health bar as a [kill threshold band](#health-bar) | – |
| **Metallicize** | At its owner's turn end, gains stacks block, unchanged by Dexterity and Frail. Never decays | – |
| **Barricade** | Its owner's block is not lost at the start of their turn (`ModifyBlockLost` returns 0) | – |
| **Intangible** | Each hit costs its owner at most 1 health, after block (`ModifyHealthLost`), whatever its kind. Dread's kill is exempt. Doesn't wear off with turns: each hit that costs health (not a fully blocked one) loses 1 stack, as a reaction. Tracks stack losses still queued, like `HealthBudgetStatus`, so the last stack shields only one hit of a cascade | – |
| **Beat of Death** | Debuff for the player. After every accepted swap (`OnSwapEnded`), its owner loses stacks health (`DamageKind.Status`, ignoring block). Never decays. Previewed on the health bar like per-swap poison | – |

**Duration statuses** (Vulnerable, Weak, Frail, built on `DurationStatus`): stacks are turns, and they lose 1
stack at the start of their owner's turn, never per swap. `skipFirstTurnStart` (default on) skips the first
decrement after the status is first applied (from 0 stacks; adding to an existing status doesn't skip again).
So N stacks last through the owner's next N turns. Without it, the enemy's turn start comes right before its
attack, so Weak 1 on the enemy would run out before mattering, and the player's turn starts right after the
enemy's intent, so Vulnerable 1 from an intent would too.

Thorns damage has the Thorns owner as `Source` and the Thorns asset as `DamageInfo.SourceStatus`. It doesn't
fly from the tile: as soon as every event before it has been shown (so the hit that set it off has landed), a
projectile flies from the Thorns owner's `HitPoint` to the attacker, and the owner shows its attack pose as
it leaves. It then leaves the [event queue](#views), so the hits behind it keep landing while it flies. Only
later events about the attacker wait for it, so the attacker's health never steps back. When it lands it is
shown on the attacker's view only. The style is `ThornsStatusSO.projectile`, else `EncounterView.defaultProjectile`, tinted with the
Thorns status's `BarColour`. With neither style, the damage shows instantly. This applies to hits played
without a tile too, such as an enemy attack into player Thorns.

### Damage preview

`Combat.PreviewDamage(combatant)` returns the health each status would cost if that combatant's turn
started now, in trigger order. It uses the same damage and block-loss code as the real turn:

- Block the combatant would keep absorbs hits that don't ignore block, and is used up from one hit to the next.
- Damage modifiers apply. Hits stop at 0 health, and statuses that would cost nothing are left out.
- It can't foresee triggers: block gained at turn start, or reactions to the hits themselves.

The preview also carries `KillThreshold` and `KillStatus`: the highest `StatusEffect.KillThreshold` among the
combatant's statuses (Dread returns its stacks), shown as the [kill threshold band](#health-bar). A status
that kills at a health threshold overrides `KillThreshold`; it must change nothing.

To show a new status (burn, bleed, etc.) that deals damage at turn start, override
`StatusEffect.CreateTurnStartDamage()` and deal that same `DamageInfo` in `OnTurnStarted`, as `PoisonStatus`
does. The health bar needs no changes. Damage at any other time isn't previewed yet, except per-swap
poison, which previews its next tick the same way (one tick, even though it may tick several times before
the turn).

## Events

All derive from `CombatEvent`, which has `Target` (the combatant it happened to) and `GetPreview(combatant)`,
either side's [damage preview](#damage-preview) just after the event (null for events `Combat` didn't log).

| Event | Fields | Logged when |
|---|---|---|
| `DamageEvent` | `Damage`, `Source`, `Blocked`, `HealthLost`, `BlockAfter`, `HealthAfter` | Every hit, even a fully blocked one |
| `BlockChangedEvent` | `OldBlock`, `NewBlock` | Block gained, or lost at turn start (block absorbed by a hit is on `DamageEvent`) |
| `HealedEvent` | `Amount`, `HealthAfter` | Health restored (only when more than 0) |
| `MaxHealthChangedEvent` | `OldMaxHealth`, `NewMaxHealth`, `HealthAfter` | `GainMaxHealthAction`. No listener triggers. `CombatantView` redraws the health bar against the new max (`HealthBarView.SetMaxHealth`) and raises `HealthShown`, so `PlayerHealth` keeps the new max after the fight |
| `StatusChangedEvent` | `Status`, `OldStacks`, `NewStacks`, `WasApplied`, `WasRemoved`, `IsReaction` | Stacks changed. A status whose `StatusEffect.StaysAtZeroStacks` is true reaches 0 without `WasRemoved` (and comes back without `WasApplied`); the status row keeps its icon at "0". `IsReaction` (from `ApplyStatusAction`'s `isReaction`) marks changes that only follow from another event, e.g. Interrupt counting down |
| `TurnStartedEvent` | – | `StartTurn`, before block loss |
| `TurnEndedEvent` | – | `EndTurn`, before turn-end triggers |
| `CountdownChangedEvent` | `OldCountdown`, `NewCountdown` | Intent countdown ticked, delayed or set |
| `IntentChangedEvent` | `OldIntent`, `Intent`, `Interrupted` | The enemy's intent was set (`SetIntentAction`) or interrupted (`InterruptIntentAction`). Listeners get `OnIntentChanged` |
| `CharmTriggeredEvent` | `Charm`, `Data` | A charm called `Trigger` (`CharmTriggeredAction`). Changes nothing; `EncounterView` flashes the charm's icon when it is shown. See [Charms](Charms.md#flashing-the-icon) |
| `CharmCounterChangedEvent` | `Charm`, `Data`, `Value` | A charm called `SetCounter` (`CharmCounterAction`). Changes nothing; `EncounterView` updates the count on the charm's icon when it is shown (`Value` null hides it). See [Charms](Charms.md#counters) |
| `CombatantDiedEvent` | – | Health reached 0 |

## Views

- `CombatantView`: a placeholder UI with optional references (name, [`HealthBarView`](#health-bar) for the
  bar, health number and block, status row). `Bind(combatant, preview)` copies
  the current state, and `Apply(event)` updates from events about its combatant (and the damage preview from
  any event), so the display follows playback rather than live state.
- `CombatantView.intentView` (enemy only) shows the intent as one icon and number per action; see
  [Encounter › Intent display](Encounter.md#intent-display).
- **Hit sounds** (optional `SoundProfileSO`s on `CombatantView`, played through `SFXManager` when a
  `DamageEvent` is shown, so for tile damage when its projectile lands). Each stands for one thing that
  happened, so one hit can play two:

  | Field | Plays when |
  |---|---|
  | `damageBlockedSound` | Block absorbed the hit and some is left (`Blocked > 0`, `BlockAfter > 0`) |
  | `shieldBrokenSound` | The hit took block to 0 (`Blocked > 0`, `BlockAfter == 0`), with the [block break](#health-bar) |
  | `damageUnblockedSound` | The hit cost health (`HealthLost > 0`), with the portrait flash. Formerly `damageSound` |

  A hit that breaks the block and gets through plays the broken and unblocked sounds together. A 0-damage hit
  is silent. `CombatantView.prefab` assigns `Assets/Audio/DamageBlocked`, `ShieldBroken` and
  `DamageUnblocked`; override them on a view in the scene to give the player and enemy different sounds.
- **Damage flash:** at the same moment as `damageUnblockedSound` (a `DamageEvent` with `HealthLost > 0`),
  `CombatantView.portraitFlash` plays: a [`GraphicFlash`](Utilities.md#misc) that turns the portrait solid
  white for 0.08 s, then snaps back. Left empty, it is the `GraphicFlash` on `hitPoint`, which in
  `CombatantView.prefab` is the portrait. Without one, there is no flash. Colour, hold and fade times are set
  on the `GraphicFlash`. A hit mid-flash restarts it.
  - **Setup:** `CombatantView.prefab`'s `portrait` already has a `GraphicFlash` with
    `Assets/Art/Shaders/UIFlash.shader` (`GGO2026/UI Flash`) as its `flashShader`. A new portrait needs the same.
- **Poses:** the portrait's sprite follows the combatant's [poses](#poses).
- `EncounterView`: holds the player and enemy data and their views. It builds the `Encounter` and its
  `Combat` in `Awake` (so a `BoardView` can pick it up in `Start`), binds the views and picks the first
  intent in `Start`. `Play(events)` sends each event to both views and shows `victoryRoot`/`defeatRoot` on a
  death. `BoardView` calls `Play(events, origin, colour, style)` with each tile effect's `CombatEvents`, the tile's world
  position, its shape colour and the effect's `Projectile` style as soon as that tile has disappeared, and `Play(events)` with the enemy-turn events after a swap. See
  [Encounter](Encounter.md).
- **Projectiles.** Every change played with an origin (i.e. from a tile) flies from the tile to the affected
  combatant's `HitPoint` in a [projectile style](#projectile-styles): the firing effect's own `Projectile`,
  else `EncounterView.defaultProjectile`. The change is shown when it lands. The event's `Target` picks the side.
  - Flies: `DamageEvent`, `BlockChangedEvent`, `HealedEvent`, `StatusChangedEvent` (unless `IsReaction`), `CountdownChangedEvent`
    (see `EncounterView.FliesToTarget`). A new event type that should fly goes in that list.
  - Doesn't fly: `CombatantDiedEvent`, `TurnStartedEvent`, `IntentChangedEvent`, reaction `StatusChangedEvent`s,
    `CharmTriggeredEvent` (which flashes the charm's icon when shown, through `PlayerCharms.ShowTriggered`). They wait in the queue.
  - Colour: the tile's shape colour, as drawn on the board (`ProjectileStyleSO.tintWithTileColour`, default on).
    The colour shows the tile; the style shows the effect.
  - One projectile per event, so a tile with two effects sends two, each in its own effect's style, and a
    charm's reaction to a tile also flies from that tile. An effect that changes nothing (a heal at full
    health) logs no event, so sends none.
  - Exception: [Thorns](#core-statuses) damage flies from the Thorns owner to the attacker after the hit
    that set it off has landed, in the Thorns status's colour.
  - Exception: a charm's own hit (`DamageInfo.SourceCharm` set) flies from the charm's icon in the charm bar to its
    target, in `CharmDataSO.HitProjectile` (or the default) and `HitProjectileColour`, without an attack pose. It
    launches as soon as every non-charm event ahead of it in the queue is ready (the hits that set it off have
    landed), not waiting for earlier charm shots, and at least `CharmDataSO.HitInterval` seconds after that charm's
    previous shot (`LaunchDueCharmShots`). It stays in the queue, so it still shows in order, once it lands.
  - With no style (or a style with no prefab), or for events played without an origin (enemy turns, poison
    ticks, debug actions), changes show instantly.
  - `CombatantView.hitPoint` is the prefab's portrait. Left empty, it is the view's pivot, which is at the
    screen-edge side of each panel.
  - When the fight's scene unloads mid-flight, the callback is ignored so it doesn't update destroyed UI.
- **Event queue.** `EncounterView` shows events strictly in order: every event goes into a queue, and the
  front is shown only once it is ready. A projectile's event is not ready until it lands, so later events
  (death, the next change) wait behind it. Projectiles still launch straight away, so a run of effect
  tiles sends them in quick succession. `IsPlaying` is true while anything is queued; `BoardView` waits for
  it before playing the enemy turn and returning to Idle, so every projectile lands before the enemy acts.
  Thorns hits in flight count too, and `Settle` waits for them.
- **`DamageProjectile`** (component on the prefab): flies a quadratic arc from the tile to the target,
  following it if it moves, and calls back on impact, all as its `ProjectileStyleSO` says. On impact it
  spawns the style's `impactPrefab`, plays its `impactSound`, hides its sprites, stops its trails and
  particle systems emitting, and destroys itself after `lingerTime` so they fade out. If it is destroyed
  mid-flight it still releases its event, so playback never stalls.
  `Launch(style, start, targetTransform, colour, callback)` follows a `Transform`;
  `Launch(style, start, end, colour, callback = null)` flies to a fixed world point (used by the board's
  [lasers and colour bombs](BoardView.md#laser-and-colour-bomb-projectiles)). Its only own field is `lingerTime` (0.5 s), as it depends on the prefab's
  trails and particles.

  The world-space `Canvas` and the board share world space, so positions need no conversion. Give the
  prefab's renderers a sorting layer/order that draws above the board and the canvas.

### Poses

`CombatantDataSO.poses` (a `CombatantPoses`) holds one portrait sprite per `CombatantPose`. `EncounterView`
passes each side's poses to `CombatantView.Bind`, and the view puts them on its `portrait` Image (left empty,
the `Image` on `hitPoint`, i.e. the prefab's portrait). Presentation only; the rules never read it.

| Field | Default | Shown |
|---|---|---|
| `idle` | – | At rest, after a brief pose ends, and in place of any empty pose. Empty keeps the portrait's own sprite |
| `attack` | – | This combatant deals a hit with itself as `Source` (so not poison). For a tile's hit, as its projectile launches; otherwise as the `DamageEvent` is shown (`EncounterView.ShowAttack`) |
| `hurt` | – | A `DamageEvent` costs this combatant health (`HealthLost > 0`), with the damage flash. Fully blocked hits don't |
| `defeated` | – | From `CombatantDiedEvent` on (or at `Bind` if already dead). Final: nothing replaces it |
| `attackDuration` | 0.4 s | Attack pose held, then idle |
| `hurtDuration` | 0.4 s | Hurt pose held, then idle |

A new pose restarts the timer and replaces the current one (a hurt during an attack shows hurt). A lethal hit
shows hurt, then defeated straight away, as the death event follows the hit. With no poses or no portrait,
nothing changes. Poses swap the sprite only; the `GraphicFlash` still plays over them.

### Projectile styles

`ProjectileStyleSO` (`View/`, **Create › GGO2026 › Projectile Style**) is how one kind of projectile looks
and flies. Every `TileEffect` has an optional `Projectile` field (first in its inspector entry) that picks
one, so each effect defines its own projectile, and several styles can share one prefab with different
tuning. An effect with none uses the default: `EncounterView.defaultProjectile` for combat hits,
`BoardViewSettingsSO.defaultLaserProjectile` for laser shots. A colour bomb has no default: with a style it
sends a projectile to each tile it destroys, without one it sends none
([Board View](BoardView.md#laser-and-colour-bomb-projectiles)). Line clears never send one: their
`UsesProjectile` is false, so the inspector hides the field on them (see
[Board › Adding an effect](Board.md#adding-an-effect)).

| Field | Default | Meaning |
|---|---|---|
| `prefab` | – | The `DamageProjectile` spawned. Empty = nothing flies, hits land at once |
| `duration` | 0.35 s | Launch to impact |
| `arcHeight` | 1 | Upward bow at the middle of the path, world units. 0 = straight |
| `arcSpread` | 0.75 | Random sideways bow per projectile, so a run of hits fans out |
| `easePower` | 2 | 1 = constant speed; higher accelerates into the hit |
| `faceDirection` | off | Rotates the projectile to face where it is heading. Draw the prefab pointing along +X (lasers, arrows) |
| `impactPrefab` | – | Optional, spawned at the impact point. Destroy it from its own settings |
| `tintWithTileColour` | on | Multiplies sprites, trails and single-colour particles (the impact's too) by the tile's colour, through `RendererTint`. Use white or grey art |
| `launchSound` | – | Optional `SoundProfileSO`, played as each projectile launches |
| `impactSound` | – | Optional `SoundProfileSO`, played as each projectile lands |

`TileEffect.Projectile` is presentation only: the board and combat rules never read it.
- **Debug:** in Play mode, open the `EncounterView` component's ⋮ menu for *Debug: Damage Enemy / Damage
  Player / Player Gains Block / Heal Player / Apply Status … / Delay Enemy Intent / Advance Swap*. They use
  `debugAmount` and `debugStatus`.

### Health bar

`HealthBarView` is a component on the bar's root, so the bar can be its own prefab. Assign it to
`CombatantView.healthBar`. Without one, the view shows no bar, health number or block.

| Field | Required | Meaning |
|---|---|---|
| `healthFill` | yes | Front fill. Set its pivot to the end it should shrink toward |
| `underfill` | no | Your own underfill Image, which keeps its colour and art. Same parent, rect and pivot as the fill, before it in the hierarchy |
| `healthText` | no | Shows "health / max health", in `overkillTextColour` while health is below 0 |
| `blockRoot` | no | Root of the block icon and number. Active only while block is above 0 |
| `blockText` | no | Shows the amount of block |
| `blockIcon` | no | The whole block icon. Floats in when block is gained, hidden while it breaks |
| `brokenBlockLeft`, `brokenBlockRight` | no | The broken icon's halves, placed over the whole icon. Hidden at rest. The break needs these and `blockIcon` |
| `settings` | no | A `HealthBarSettingsSO` |

```
Healthbar      HealthBarView
├─ bg
├─ Underfill   optional
├─ fill        status layers are inserted just before it at runtime
├─ Frame       optional
├─ Health      text
└─ BlockRoot   icon and number, drawn over everything
   ├─ left     broken halves, optional
   ├─ right
   ├─ Icon
   └─ BlockText
```

Layers are rectangles scaled on X. Status layers, and the underfill if none is assigned, are copies of the
fill made when the bar is first bound. Back to front:

| Layer | Ends at | Colour |
|---|---|---|
| Underfill | Health before the current chain of hits | An assigned Image's own, otherwise `damageColour` |
| One per previewed status, first to hit at the back | Health left before that status hits | `StatusDataSO.BarColour` |
| Health fill | Health left after every previewed status | The Image's own, or `blockedHealthColour` with block |
| Kill threshold (in front of the fill) | The preview's `KillThreshold` (Dread stacks), but no further than the health fill | `KillStatus.BarColour` |

The kill threshold band grows from the fill's empty end (its pivot side). When it covers the whole health
fill, the status will kill at its next check. It is created the first time a threshold shows, placed directly
in front of the fill (still behind a frame and the text).

Each layer covers the start of the one behind it, so any number of statuses read as separate bands. If
they cover all remaining health, the next turn start is lethal.

- **Hierarchy:** layers are inserted directly behind the fill. Put a frame and the text after the fill. To
  keep the bar inside a frame, inset the fill's rect; the copies follow it.
- **Block** is shown here, not as a status icon: `blockRoot` and `blockText`, plus the fill's tint. It follows
  playback like health, so it changes when the event is shown.
- **Block appear:** when `Show` goes from 0 block to more, `blockIcon` starts `blockAppearHeight` above its
  place, invisible, and floats down (eased out) while fading in over `blockAppearDuration`. The number is
  hidden until it lands. Block gained again while it plays doesn't restart it; losing block ends it. Block
  already there when the bar is bound appears without animating. Needs only `blockIcon`.
- **Block break:** when a hit takes block from above 0 to 0 (`DamageEvent` with `Blocked > 0` and
  `BlockAfter == 0`), or block is cleared (`BlockChangedEvent` from above 0 to 0, e.g. at turn start),
  `CombatantView` calls `HealthBarView.BreakBlock()` before showing the change. The icon and
  number hide, the two halves appear where the icon was, slide apart horizontally (eased out) and fade, then
  `blockRoot` hides. Only a hit plays `shieldBrokenSound`; clearing is silent. Gaining block mid-break cancels
  it and shows the whole icon again. Without the icon and both halves, the block just disappears.
- **Band colour:** a status's `colour`, or its `barColour` with `overrideBarColour` on (for full-colour
  icons, whose `colour` is white). Always opaque.
- **Damage:** the fill moves as each hit is shown and the underfill stays. `EncounterView.Settle()` makes it
  wait `holdDuration`, then drain over `drainDuration`. Another hit pauses the drain until the next settle.
  Healing grows the fill over the underfill.
- **Settling:** whoever plays a chain of events calls `Settle()` after the last of them; it takes effect once
  the queue has been shown. `BoardView` does so after the board and any enemy turn have played. Don't use
  `IsPlaying` for this: the queue also empties between cascades.
- **Tuning:** optionally create **Create › GGO2026 › Health Bar Settings** and assign it to
  `HealthBarView.settings` on the prefab. It is read when the bar is first bound, so restart Play after
  editing it.

| Field | Default | Meaning |
|---|---|---|
| `damageColour` | muted tan | Generated underfill (not an assigned one). Keep it duller than status colours |
| `blockedHealthColour` | blue | Health fill while there is block |
| `overkillTextColour` | red | Health number while health is below 0 ([overkill](#overkill)). The bar itself stays empty |
| `holdDuration` | 0.3 s | Wait after settling |
| `drainDuration` | 0.4 s | Underfill catching up |
| `blockAppearDuration` | 0.25 s | Block icon floating down and fading in, before the number shows. 0 shows it straight away |
| `blockAppearHeight` | 0.5 | How far above its place the icon starts, in canvas units |
| `blockBreakDuration` | 0.35 s | Broken halves sliding apart and fading. 0 hides the block straight away |
| `blockBreakDistance` | 0.75 | How far each half slides, in canvas units (the block icon is 2 wide) |

### Status icons

`CombatantView.statusRow` is a `StatusRowView`, which makes a copy of its `iconPrefab`
(`Assets/Prefabs/StatusIconView.prefab`) for each status. Without a row, statuses aren't shown. A row without
an icon prefab logs an error.

The prefab owns the icon's look: size, layout, font, badge and colours. On its root is a `StatusIconView`:

| Field | Required | Meaning |
|---|---|---|
| `iconImage` | yes | Gets the status's sprite and colour |
| `countText` | yes | Gets the stacks. Let layout components size the badge around it |
| `letterText` | no | The status's first letter, shown only while it has no icon |

The root's size and scale set the space each icon takes. Its anchors, pivot and position are set by the row.

- **Order:** the order statuses were shown. A status that ran out and is applied again goes to the end.
  Lines are centred and wrap downward.
- **Block** never appears here. It is a field on `Combatant`, not a status, and the [health bar](#health-bar) shows it.
- **Look:** `StatusDataSO.icon` tinted by `StatusDataSO.colour` (white leaves full-colour art as it is).
  Without an icon, it is a square of that colour, with the first letter of the status's name if the prefab
  has a `letterText`.
- **Outline:** `iconImage` gets a 2px [`PixelOutline`](Utilities.md#misc) at runtime, in the tiles' default
  outline colour. It doesn't follow the palette. To tune it, or turn it off with thickness 0, add a
  `PixelOutline` to that Image in the prefab and it is used instead. A pixel is 1/16 of a canvas unit, so draw
  icons at that scale (a 32px slice in a 2-unit rect), or the outline's pixels won't match the art's.
- **Animation:** icons pop in, pulse when the count changes (so a poison tick pulses as it loses a stack)
  and shrink out at 0. Whatever is active at `Bind` appears without animating.
- **Timing:** icons change when the `EncounterView` queue shows the event, not when the rules resolve.
- **Tooltip:** hovering an icon shows the status's [tooltip](Tooltips.md) card (name, Buff or Debuff, icon,
  `StatusDataSO.Description`). The view adds a `TooltipTrigger` to itself unless the prefab has one; `iconImage`
  must be a raycast target.

Icons hang from the row rect's top centre, so move that rect to move them. On `StatusRowView`:

| Field | Default | Meaning |
|---|---|---|
| `iconPrefab` | – | Copied for each status |
| `spacing` | 0.25 | Gap between icons, across and down, in canvas units (world units on this canvas). Negative overlaps them; later icons draw on top |
| `iconsPerLine` | 5 | Icons before wrapping |
| `pulseScale`, `pulseDuration` | 1.35, 0.25 s | Pop and pulse |
| `removeDuration` | 0.15 s | Shrink out |

### Scene setup (Game scene)

Place one `CombatantView` on the world-space `Canvas` to the left of the board (player) and one to the
right (enemy), and an `EncounterView` that references both views, a player `CombatantDataSO`
(**Create › GGO2026 › Combatant**) and an `EnemyDataSO` (**Create › GGO2026 › Enemy**). Optionally assign a
`defaultProjectile` ([projectile style](#projectile-styles)), set each view's `hitPoint` to its portrait, its `healthBar` to its
[health bar](#health-bar) and its `statusRow` to its [status row](#status-icons), whose `iconPrefab` is the
status icon prefab.

## Player health

`PlayerHealth` (`Combat/PlayerHealth.cs`) is a `Singleton` in the UI scene that holds the player's health between
fights, like `PlayerDeck` holds the deck.

- It starts at its `playerData`'s max health. Use the same `CombatantDataSO` as `EncounterView.playerData`.
- `PlayerHealth` owns max health between fights. `EncounterView.Awake` creates the player with
  `PlayerHealth.StartingHealth` (full health without a `PlayerHealth`, or with `carryOver` off) and `PlayerHealth.Max`
  (`CombatantDataSO.CreateCombatant(health, maxHealthOverride)`). It reads `PlayerCharms.Charms` first, so Starting
  Charms that change max health have been applied.
- `ChangeMax(amount)` raises max health and heals the same amount (a negative amount lowers it, keeping health at or
  below the new max). The Max Health charm uses it when gained and lost.
- During a fight, `EncounterView` listens to the player view's `CombatantView.HealthShown` (raised on `Bind` and
  whenever a played event changes the shown health) and calls `Record` with it, so `PlayerHealth` follows the
  health bar in step with playback.
- When a won fight has fully played out and the reward screen opens, `EncounterView` calls `Record(health,
  maxHealth)` again with the live combatant's health, so heals queued after the death count even if they weren't
  shown. It records before the rewards, not when they close, so a charm gained there (e.g. Max Health) isn't
  overwritten by the fight's numbers.
- On a loss it calls `ResetToFull()`, since there is no run reset yet and the restarted fight must not start at 0.
- `Heal(amount)` (used by the [Rest event](Events.md#events)) never goes past `Max`. `Changed` is raised after
  every change.

`PlayerHealthView` (`Combat/View/PlayerHealthView.cs`) shows it as text (`format`, default `{0}/{1}` for
current/max) in the UI scene's top bar. It follows `Changed`, so during a fight it moves with the player's health
bar.

To set it up: under `Canvas › TopBarMenu`, add a `TextMeshPro - Text (UI)` object (e.g. `Health`), add
`PlayerHealthView` to it (or a parent) and assign its `healthText`.

## Not built yet

- A full shared board/combat timeline. Tile effects' combat events already play as their tile disappears,
  and their changes fly as projectiles. Enemy turn events still show instantly.
- A charm that turns off health carry-over (the inspector's `PlayerHealth.carryOver` does it for now).
- Damage numbers.
- Enemy intent text shows the base attack, not the amount after Strength, Weak and Vulnerable.
- Feedback when Artifact negates a debuff, beyond the Artifact icon losing a stack.
- Health bar overlays for damage that isn't at turn start (other than per-swap poison).
