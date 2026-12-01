# Encounter (turn flow and enemy intents)

`Assets/Scripts/Encounter/`: the turn flow of one fight. The player's turn is a fixed number of swaps (4 by
default); during it the enemy telegraphs an intent, which fires when the turn ends, unless an Interrupt
status breaks it off first. It builds on [Combat](Combat.md): intents create `CombatAction`s, and the intent and the
swaps left are combat state, so statuses and charms can change them.

| Type | Role |
|---|---|
| `Encounter` | Plain C#. Owns the `Combat`, picks intents, counts the swaps in the player's turn, runs enemy turns. |
| `EnemyDataSO` | A `CombatantDataSO` with a list of `EnemyIntent`s, the intent order (`startupIntents`, `interruptIntents`, `randomIntents`) and a list of `RewardSource`s offered after a win (default 10 coins; see [Rewards](Rewards.md)). `CreateIntentSchedule(rng)` builds the order for one fight; `CreateRewards(rng)` rolls the rewards. **Create › GGO2026 › Enemy**. |
| `EncounterPoolSO` | The run's levels: one group of `EnemyDataSO`s per encounter, in order (default 5). `Pick(level, rng)` returns a random enemy of a level (equally likely, empty slots skipped); `PickRun(rng)` one per level. **Create › GGO2026 › Encounter Pool**. See [Run encounters](#run-encounters). |
| `RunEncounters` | Singleton in the UI scene. Picks the run's enemies from its `pool` on `Awake` (`NewRun()` re-rolls), and tracks `Index`, `CurrentEnemy`, `IsFinalEncounter`, `IsComplete`; `CompleteEncounter()` moves on. |
| `EnemyIntent` | Serializable: `label` and a list of `IntentActionEntry`s. |
| `IntentSchedule` | Plain C#. One fight's intent order: `Next()` for each turn, `Interrupt()` when an Interrupt status runs out. On the enemy as `Combatant.IntentSchedule`. |
| `IntentRef` | Serializable: an intent of the same enemy, by label. Drawn as a dropdown by `IntentRefDrawer` (`Editor/`). |
| `WeightedIntentRef` | Serializable: an `IntentRef` and a `weight`, for the random pool. Drawn on one line by `WeightedIntentRefDrawer`. |
| `IntentActionEntry` | Serializable line of an intent: an `IntentActionSO` plus `amount`, `hits` (attacks) and `status` (Apply Status). |
| `IntentActionSO` (`Intents/`) | A reusable action asset ("Attack", "Apply Status"): the rules, icon, projectile and colour. Subclasses `AttackActionSO`, `BlockActionSO`, `ApplyStatusActionSO`, `SnoozeActionSO`. **Create › GGO2026 › Intent Action › …** |
| `EncounterStep` | A run of events from `AdvanceSwap`: either one hit of one intent entry's (`Entry`, `Action`, `ActionIndex`, `Hit`, `HitCount`) or the rest (`Entry` null). |
| `IntentChangedEvent` | Logged by `SetIntentAction` / `InterruptIntentAction` (`Combat/Actions/`): `OldIntent`, `Intent`, `Interrupted`. Listeners get `OnIntentChanged`. |

## Public API

```csharp
Encounter encounter = new Encounter(combat, enemyData.CreateIntentSchedule(rng)); // null schedule: the enemy never acts
List<CombatEvent> events = encounter.Begin();          // once: starting statuses, OnFightStarted (charms), the first intent, the first turn's swaps
List<EncounterStep> steps = encounter.AdvanceSwap();   // after every accepted swap has fully resolved
List<EncounterStep> steps = encounter.EndTurn();       // the player ends their turn early (End Turn button)
EnemyIntent intent = encounter.CurrentIntent;
bool over = encounter.IsOver, won = encounter.PlayerWon;
```

`AdvanceSwap` returns its events in order, split into steps: one per hit of each intent action that ran
(actions without hits count as one), holding that hit's events and every reaction to them (e.g. Thorns), and
one for each run of other events between them
(per-swap triggers, the countdown, turn ends and starts, the next intent).

## Run encounters

A run is one encounter per level of the `EncounterPoolSO` (DESIGN.md › Encounters: 5). `RunEncounters` (UI scene,
stays loaded) picks a random enemy from each level's group when it wakes, so the whole run is rolled up front.

- `EncounterView.Awake` fights `RunEncounters.CurrentEnemy`. Without a `RunEncounters`, or with no enemy for this
  encounter (empty level, run already complete), it uses its own `enemyData` as a fallback, so the Game scene can
  still be played on its own.
- After a win, `EncounterView` calls `CompleteEncounter()` when the reward screen closes, before loading the next
  scene. A lost fight doesn't advance, so restarting it meets the same enemy.
- With the UI scene's `EndScreen`, a loss or a win in the last encounter (`IsFinalEncounter`) ends the run instead:
  see [Run End](RunEnd.md). A new run reloads the UI scene, which re-rolls the enemies.
- **New Game+:** after the first set is won (`CanStartNewGamePlus`), the end screen's New Game+ button calls
  `StartNewGamePlus()`, which sets `IsNewGamePlus`, picks a second set from `newGamePlusPool` (or `pool` if that is
  empty) and goes back to encounter 0. The end screen also fully heals the player. Once `IsNewGamePlus` is set, `CanStartNewGamePlus` stays false, so the second
  victory ends the run. `NewRun()` clears it.

**Setup:** create an Encounter Pool asset and fill each level's `enemies`. In the UI scene, add `RunEncounters` to an
object that stays active (e.g. next to `PlayerHealth`) and assign the pool. Optionally assign a second pool to
**New Game Plus Pool** for harder New Game+ enemies.

## Turn flow

`AdvanceSwap()`:

1. Does nothing if the fight is over.
2. Runs `EndSwapAction` (per-swap triggers such as per-swap poison). Stops here if someone died.
3. Ticks the swaps left in the player's turn by 1 (`ChangeCountdownAction(enemy, -1)`).
4. If none are left (checked after resolving, since a listener may have changed it), the enemy takes its
   turn, even with no intent (it then does nothing, but turn triggers still run):

```
EndTurn(Player)      // player turn-end triggers (Dread); the countdown still shows the swaps left unused
swaps to 0           // only after End Turn: SetCountdownAction(enemy, 0)
StartTurn(Enemy)     // enemy block lost, enemy per-turn poison ticks
intent actions       // the intent shown now (maybe an interrupt's Snooze); each hit resolved on its own as one EncounterStep
EndTurn(Enemy)       // enemy turn-end triggers (Dread)
StartTurn(Player)    // player block lost, player per-turn poison ticks
next intent          // SetIntentAction(enemy, schedule.Next())
reset swaps          // SetCountdownAction(enemy, combat.GetSwapsPerTurn(player))
```

`EndTurn()` ends the player's turn with swaps left and runs the same enemy turn. The player's turn-end triggers run
while the countdown still holds the swaps left (so a charm such as Lazy Shift can count them), then it is set to 0
(`SetCountdownAction(enemy, 0)`). No `EndSwapAction` fires, since no swap was made, and a listener adding swaps back
doesn't stop it.

If an interrupt happened during the enemy's turn (e.g. from Thorns), the interrupt intent it switched to stays
for the next turn instead of a new pick (`IntentSchedule.InterruptCount` tells).

Each step stops if someone has died, including between intent actions and hits (e.g. the enemy dies to
Thorns from its own attack and doesn't block after). Because each hit resolves before the next is created,
its reactions happen before the next hit or action. Swaps that only tick the countdown are not turns, so
block and per-turn poison are untouched by them (DESIGN.md › Turns).

Passives (not built yet) will fire between the board resolving and `AdvanceSwap`, as DESIGN.md's turn
order requires.

## Swaps per turn

The player's turn lasts `combat.GetSwapsPerTurn(player)` swaps: the player's
`CombatantDataSO.swapsPerTurn` (default 4) after every `CombatListener.ModifySwapsPerTurn` the player owns
(charms, statuses), at least 1. It is read at the start of each turn, so a change shows from the next turn.

The swaps left are kept on the enemy's `Combatant.IntentCountdown` ("swaps until the enemy acts"). It
changes only through actions, which log a `CountdownChangedEvent` and fire `CombatListener.OnCountdownChanged`:

- `SetCountdownAction(target, swaps)`: used at the start of each player turn.
- `ChangeCountdownAction(target, swaps)`: adds swaps (negative removes them). It never goes below 0.

**Stun** (DESIGN.md: stun adds swaps) should be a status that queues `ChangeCountdownAction(Owner, n)`.
The status itself is not built yet. Charms such as "when you have 1 swap left, gain 3 block" use
`OnCountdownChanged`.

## Starting statuses

`CombatantDataSO.startingStatuses` (status + stacks, `StatusStacks`) are applied by `Begin()`, the player's then
the enemy's, in list order, before the first intent is picked. They show in the status rows as the fight opens.
Use them for an enemy's Interrupt or Damage Cap.

## Picking intents

`EnemyDataSO.intents` defines the moves; three lists pick from them by label and set the order. The same intent
can be in several lists.

| List | Played |
|---|---|
| `startupIntents` | In order from the start of the fight, each once (setup buffs, a first Snooze). |
| `interruptIntents` | In order after an Interrupt status runs out; the first replaces the current intent at once. |
| `randomIntents` | Weighted random pick (`WeightedIntentRef`: weight 2 is twice as likely as 1) every turn once the startup intents are done. The same one can come up twice in a row. |

`IntentSchedule.Next()` (at `Begin` and after each enemy turn) returns, in priority order:

1. the next interrupt intent while an interrupt sequence is running;
2. otherwise the next startup intent not played yet. One that was interrupted counts as played, so the
   startup intents carry on from the one after it;
3. otherwise a random pick, or null if the pool is empty.

`IntentSchedule.Interrupt()` (from `InterruptIntentAction`) restarts the interrupt sequence from its first
intent, even if it was already running, and returns that intent; with no interrupt intents it returns null and
nothing changes.

With all three lists empty (enemies made before them), every intent is in the random pool with weight 1. With
no intents at all (or a plain `CombatantDataSO`) the enemy never acts; with no random intents it stops acting
once its startup intents are done. Both log a warning.

List entries are `IntentRef`s: they name an intent by its `label`, chosen from a dropdown of the enemy's
labelled intents. A label no intent has (e.g. after a rename) shows as "(missing)" in the inspector and is
left out with a warning when the fight starts. Labels must be unique.

## Interrupts

An enemy with an **Interrupt** status (`InterruptStatusSO`, usually a starting status, e.g. Interrupt 120) can
have whatever intent it is showing broken off by damage:

1. Each time the enemy **loses health** (block doesn't count) the stacks go down by that much, across turns.
   These stack changes are reactions (`StatusChangedEvent.IsReaction`), shown when the hit lands without a
   projectile of their own.
2. At 0, `InterruptIntentAction` replaces the current intent with the first of the enemy's `interruptIntents`
   (e.g. Snooze), with `IntentChangedEvent.Interrupted` set. The swaps left are unchanged; it fires when the turn
   ends, and the rest of the interrupt intents (e.g. Enraged) follow on the next turns, then the startup intents
   carry on, then the random pool. With no interrupt intents, nothing switches.
3. Then, depending on `resetAfterTurn`:
   - off (default): the status is gone for the rest of the fight.
   - on: it stays at 0 (`StaysAtZeroStacks`) and refills to its most stacks (its starting amount) at the end of
     the enemy's next turn, once the first interrupt intent has fired. If the interrupt happened during an enemy
     turn, it waits for the end of the following one. Interrupting again restarts the interrupt intents.

`overkill`: on, the interrupting hit deals all its damage; off, it can't take the enemy past the threshold
(`CombatListener.ModifyHealthLost`), so that hit costs exactly the stacks left. Make one asset per behaviour.

Example (Terror Eel style):

```
Starting Statuses:  Interrupt 120
Intents:            Screech [Apply Weak 2]   Bite [Attack 12]   Tail Whip [Attack 4 x3]
                    Snooze  (no actions)     Enraged [Gain Strength 3] [Attack 10]
Startup Intents:    Screech, Snooze
Interrupt Intents:  Snooze, Enraged
Random Intents:     Bite x2, Tail Whip x1
```

## Damage cap

A **Damage Cap** status (`DamageCapStatusSO`, e.g. a starting Damage Cap 30) means its owner can't lose more
than its full stacks of health per turn:

- The stacks are the health it can still lose. They count down as it loses health (block doesn't count) and
  stay on at 0 (`StaysAtZeroStacks`); the icon shows "0".
- Health loss beyond them is ignored (`ModifyHealthLost`), so there's no overkill. Hits on an already dead enemy
  aren't capped.
- It refills to its most stacks when its **owner's** turn starts. For an enemy, that budget covers its own turn
  (e.g. Thorns damage) and the player's turn that follows.

Both statuses derive from `HealthBudgetStatus`, which counts health lost against the stacks, including several
hits landing in one resolve before their stack losses have run.

`EnemyIntent.Describe()` returns the `label` if set, otherwise its actions' descriptions joined
("Attack 6, Block 4"), or "Wait" if it has none.

## Intent actions

Actions are assets, made once and shared by every enemy (e.g. `Attack`, `Heavy Attack`, `Block`,
`Apply Status`, `Gain Status`). An enemy's intent lists **entries**, each an action asset and its numbers,
drawn on one line by `IntentActionEntryDrawer` (`Editor/`). Status actions also show the entry's status:

```
Intent "Venom Bite"   weight 1
  [Attack       ]            [ 6] x [2]
  [Apply Status ] [Poison  ] [ 3]
```

| Asset (Create › GGO2026 › Intent Action) | Own fields | Entry's `amount` | Uses `hits` | Uses `status` | Does |
|---|---|---|---|---|---|
| `AttackActionSO` (*Attack*) | – | damage per hit | yes | no | `DealDamageAction(enemy, player, amount)` once per hit |
| `BlockActionSO` (*Block*) | – | block | no | no | `GainBlockAction(enemy, amount)`. Lost at the start of the enemy's next turn. |
| `ApplyStatusActionSO` (*Apply Status*) | `target` (Opponent = player, Owner = enemy) | stacks (negative removes) | no | yes | `ApplyStatusAction(target, entry's status, amount)`. Logs an error and does nothing without a status. Make one asset per target (e.g. "Apply Status" and "Gain Status") and pick the status on each entry. |
| `SnoozeActionSO` (*Snooze*) | – | ignored | no | no | Nothing (no action, no projectile). Gives an idle intent an icon; shows no number. |

Every action asset also has presentation fields (the rules never read them):

| Field | Does |
|---|---|
| `icon` | Shown on the intent for each entry using it. |
| `projectile` | `ProjectileStyleSO` flown from the entry's icon to whoever it affects. Empty uses `EncounterView.defaultProjectile`. |
| `projectileColour` | Tints the projectile and impact when the style has *Tint With Tile Colour* on. White keeps the art's colours. |

The number beside the icon is `amount`, `amount`x`hits` for a multi-hit attack (e.g. "6x2"), and the stacks
without sign for statuses. `hits` is shown in the inspector only for actions whose `UsesHits` is true, and
counts as 1 for the rest (and when 0). `status` is shown only for actions whose `UsesStatus` is true, and
`IntentActionEntry.Status` is null for the rest.

To add a kind of action, subclass `IntentActionSO` with a `[CreateAssetMenu]` (tuning fields only, no
per-fight state) and implement `CreateAction(combat, enemy, entry)` (one hit) and `Describe(entry)`; read the
entry's `Amount`, `Hits` and `Status`. Override `UsesHits` for repeated actions, `UsesStatus` to show the
entry's status field, `DescribeAmount(entry)` for a different number, and `DescribeTooltip(describer, entry)`
for its tooltip line with live numbers; the default uses `Describe`.

### Intent tooltip

Hovering `CombatantView.intentView` (any of its icons) shows an `IntentTooltipSource` (`Encounter/`): the intent's `Label` (or
"Intent"), "In 3 swaps" from the swaps left in the player's turn, and one line per action, or "Wait." with none:

| Action | Tooltip line |
|---|---|
| `AttackActionSO` | Deal 9 damage to you. / Deal 9 damage to you 3 times. (after the enemy's Strength and Weak and your Vulnerable) |
| `BlockActionSO` | Gain 5 Block. (after the enemy's Dexterity and Frail) |
| `ApplyStatusActionSO` | Apply 2 Weak to you. / Gain 3 Strength. (on itself); negative: Remove … from you. / Lose … Adds the status's keyword card |
| `SnoozeActionSO` | Do nothing. |

Numbers are live from the fight (`CombatantView.Bind`'s `fight`, passed by `EncounterView`) and coloured when
modifiers change them, as for [tiles](Tooltips.md#tiles). The view adds a `TooltipTrigger` to the intent root
(unless it has one) and clears its source while there is no intent. Hover reaches it from the slots' icons, so
they must be raycast targets.

## Intent display

`IntentView` (`Combat/View/`) goes on the enemy's intent root and is assigned to `CombatantView.intentView`.
It shows one `IntentSlotView` (an icon `Image` and an optional amount `TMP_Text`, plus a `CanvasGroup`) per
action, copied from `slotTemplate`. A template in the scene is hidden at start; copies go under `slotParent`
(default: the template's parent), so a Horizontal Layout Group there lays them out. Sprites come from
each entry's action asset. Numbers are base values; the tooltip has the live ones. The countdown isn't shown
on it (only in the tooltip).

| When | What it does | Settings |
|---|---|---|
| A new intent is shown | Slots pop in one after another | `popInDuration`, `popInStagger`, `popInBump` |
| A swap uses up one of the turn's swaps | The whole intent punches | `tickBump` (0 = off), `tickDuration` |
| The intent is interrupted | The intent jolts while the new one's slots pop in | `interruptDuration` (0 = off), `interruptBump`, `interruptAngle`, `interruptFrequency` |
| The intent fires | The intent swells and rocks, then each action fires in turn | `windUpDuration`, `windUpBump`, `windUpAngle`, `windUpFrequency` |
| An action fires | Its slot punches (each hit) and fades (last hit); the next hit fires after `hitGap`, the next action after `actionGap` | `fireBump`, `fireDuration`, `firedAlpha`, `hitGap`, `actionGap` |

The faded slots stay until the next intent's `IntentChangedEvent` is shown, which waits behind the
projectiles, so the new intent pops in after the hits land.

## Views

- `EncounterView` builds the `Encounter` in `Awake` and, in `Start`, adds the run's [charms](Charms.md) to the fight
  (`PlayerCharms.CreateCharms()`) and then calls `Begin()`. It exposes
  `AdvanceSwap()` and `IsOver` for `BoardView`. Its optional `victoryRoot`/`defeatRoot` are shown when a
  `CombatantDiedEvent` plays (with `MenuPanel.SetShown`, so they slide in if they have a `MenuPanel`). When the enemy dies it waits for the board's playback to finish (the next `Settle()`) and then
  `rewardDelay` (0.75 s), then opens the UI scene's
  [`RewardScreen`](Rewards.md) with the enemy's rewards; Skip/Continue loads `afterRewardsScene` (default
  `Events`, must be in Build Settings) through `SceneController.LoadEnvironment`, or calls `Restart()` when it is
  empty. `Restart()` reloads the fight's scene through `SceneController`; a button's OnClick can also call it.
- `BoardView` calls `encounter.AdvanceSwap()` right after an accepted `TrySwap` and plays those steps with
  `EncounterView.Play(steps)` when the swap's animations finish and every projectile has landed
  (`EncounterView.IsPlaying`). It waits for the enemy turn to finish playing too, then calls
  `EncounterView.Settle()` so the [health bars'](Combat.md#health-bar) underfills catch up. Input returns
  after that. It stops accepting input once the fight is over.
- `EncounterView.Play(steps)` runs a coroutine. Steps without an action are shown like any other events. Before
  the first action step it waits for what came before to show, then plays the intent's wind-up. Each action
  step (one hit) then calls `IntentView.Fire(index, isLastHit)` and flies its events from that entry's slot, in
  the action asset's projectile (or `defaultProjectile`) and `projectileColour`, to whoever each event is about:
  the player for attacks and debuffs, the enemy itself for block and buffs. The enemy's attack pose plays on
  launch. Later hits follow `IntentView.HitGap` after the one before launches, later actions `IntentView.ActionGap`. `IsPlaying` and `Settle()` wait for the
  coroutine. Without an `IntentView` they fly from the enemy's hit point; with no projectile they show at once.
- `CombatantView.intentView` (enemy only): see [Intent display](#intent-display).
- `EncounterView.EventShown` is raised for each event as it is shown (after its projectile, in order), for UI
  that should follow playback rather than live state. Each shown event is also counted for the
  [run stats](RunEnd.md#stats).
- **`TurnView`** (`Combat/View/`): the swaps-left counter and End Turn button. `countText` shows the enemy's
  `IntentCountdown` through `format` (`{0}` is the number, `\n` a new line), punched (`punchBump`,
  `punchDuration`, `punchTarget`) when it changes. It ticks the moment a swap is made (or End Turn pressed),
  from the first enemy `CountdownChangedEvent` in `BoardView.EncounterAdvanced`'s steps; other changes (the
  reset at a turn's start) come from `EventShown`.
  `endTurnButton` is wired in code (leave its OnClick empty): it calls `BoardView.EndTurn()` and is interactable
  only while `BoardView.CanEndTurn` (board idle, fight on, no menu open), checked each frame.
  `counterPanel` slides in at the start of the fight and out when a `CombatantDiedEvent` is shown.
  `endTurnPanel` slides in at the start of each player turn (the fight's start, then each player
  `TurnStartedEvent`), once `CanEndTurn` is true plus `endTurnShowDelay` seconds. It slides out as soon as the count
  reaches 0, when the button is clicked, when the player's `TurnEndedEvent` is shown (last swap) or when a combatant dies. Both use
  `MenuPanel.SetShown`, so give them a [`MenuPanel`](Utilities.md#menu-panels) with **Is Menu** off to slide.
  Both panels must be children of the `TurnView` object, since hiding its own object would switch it off.
- `BoardView.EndTurn()` gets `EncounterView.EndTurn()`'s steps and plays them like the enemy turn after a last
  swap, with input locked until they finish.
- **Debug** (⋮ menu on `EncounterView`, Play mode): *Advance Swap* uses up a swap without swapping;
  *Add Swaps To Player Turn* adds `debugAmount` swaps.

## Not built yet

- The Stun status, enemy tiles, affixes, intent combos inside the random pool, and conditions (e.g. HP phases).
- Without an `EndScreen` in the UI scene, the run never ends: after the last encounter is won, the next fight falls
  back to `EncounterView.enemyData` (with a warning), and a lost run doesn't re-roll the enemies.
