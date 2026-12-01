# GGO2026 Design Notes

GitHub Game Off 2026. Theme: **Shift**.

A match-3 roguelike with a deckbuilding layer. The player swaps ("shifts") tiles on a grid to trigger matches and combos. Between encounters the player builds a deck of tiles that determines what appears on the grid.

This document records decisions made so far. Anything under **Open Questions** is undecided.

## Core Loop

1. Enter an encounter with a grid filled from the player's deck.
2. Swap adjacent tiles to make matches. Matched tiles trigger their effects.
3. Win the encounter, then choose a reward that changes the deck.
4. Pick events between encounters (see [Events](#events)).
5. Move on to the next encounter.

## Events

Decided: after each encounter's rewards, the Events scene opens.

- Decided (jam scope): the only events are **Rest** and **Shop**. Both are shown at once, and the player can do
  each once, in any order. **Rest is only shown while the player is below max health.**
- Once both are done (or Rest isn't offered), a **Fight** card appears on its own and starts the next encounter.
- **Rest:** heal a percentage of max health.
- **Shop:** random items for coins. Each item (a `ShopItemSO`) is a tile or a charm with a price. Charms the
  player already has are not sold. Leaving the shop uses it up, even if nothing was bought.
- Cut for the jam (built, but not in the pool): **Purge** (pick up to X tiles to remove), **Recolor** (pick a
  colour, then up to 5 tiles to turn that colour) and **Treasure** (a free charm the player doesn't have).
  The earlier plan was to pick one of 2 random events, twice, before the fight.

## Tiles

A **tile** is a piece that appears on the grid and can be matched. The player's deck is a collection of tiles.

Each tile has:

| Property | Meaning |
|---|---|
| **Colour** | What the tile matches with. A tile has one colour, or is colourless and never matches. Decided: colourless tiles are allowed in decks (but not as fillers). |
| **Effects** | What happens when the tile is matched (damage, money, explode, etc.). Decided: a tile can have any number of effects, which fire in the order listed. |
| **Shape** | Visual identity of the effect. |
| **Pattern** | Optional fill pattern drawn inside the shape, under the icon. |
| **Icon** | Optional symbol drawn in front of the shape. Its role versus shape is still open. |

### Colours and matching

- Colour is the only thing that determines whether a match forms. Effects never affect matching.
- Tiles match only with tiles of the same colour.
- Decided: **no multi-colour tiles.** They were rejected as too complex and overpowered.
- Possible later: **wild (rainbow) tiles** that match with any colour, kept extremely rare. Not designed or built yet.
- Keep the total colour count low (4 to 5) so matches stay easy to find.

### Effects

- **Every tile in a match triggers its effect**, so mixed matches reward deliberate placement.
- Effect order should be simple and deterministic. Exact rules are still to be defined.
- Scope for the jam: roughly 12 to 15 well-made effects rather than a large catalogue.

### Match and passive effects

A tile can have two kinds of effect:

| Kind | When it fires |
|---|---|
| **Match effect** | When the tile is part of a match. |
| **Passive effect** | While the tile is on the board: once per swap by default, or every N swaps for tiles with an interval. |

- A tile may have a match effect, a passive effect, or both.
- **Turn order:** the player swaps, matches and cascades resolve fully, then passives fire once, then the enemy countdown ticks. Cascades never trigger extra passive ticks.
- A passive tile only does something when matched if it also has a match effect. Otherwise matching it just removes it.
- Passives give the player a reason to keep some tiles on the board longer, so each swap is also a choice about what to leave alone.
- Tiles with an interval show a countdown pip, the same way enemy intents show theirs.
- **Charge-up tiles** combine both: the passive builds up while the tile is on the board, and the match effect cashes it out. Matching the tile is the intended payoff, not a loss.
- Keep passive values small (about 1 per tick). A deck smaller than the grid keeps every passive tile on the board all the time, which makes passives much stronger.
- Passives need a clear tell (counter, pulse when firing, highlight on affected tiles) so the player can see why something happened.
- Enemy tiles that are "active while on board" use the same passive system.

### Example effects

Match:
- **Strike:** deal 3 damage.
- **Guard:** gain 3 block.
- **Mend:** heal 2.
- **Coin:** gain gold.
- **Bomb:** destroy the 3x3 area around it (those tiles trigger their effects).
- **Line:** destroy its whole row or column.
- **Paint:** recolour adjacent tiles to its colour.
- **Echo:** repeat the effect of the strongest other tile in the match.

Passive:
- **Ember:** deal 1 damage to the enemy each swap.
- **Ward:** gain 1 block each swap.
- **Banner:** adjacent tiles deal +1 when matched.
- **Lodestone:** tiles of its colour are more likely to be drawn on refills.
- **Timekeeper:** every 4 swaps, the enemy's countdown ticks 1 slower.
- **Magpie:** gain 1 gold every 3 swaps.

Charge-up:
- **Battery:** gains +1 charge each swap. When matched, deals damage equal to its charge.
- **Seed:** grows each swap (Seed, Sprout, Bloom). Heals more when matched at a later stage.
- **Fuse:** counts down from 5 and explodes by itself at 0. Matching it early deals less damage but lets the player choose the timing.

### Visual language

- Colour sets the palette: all tiles of one colour share a palette.
- Decided: each palette has three colours, plus one outline colour and one highlight colour shared by all tiles. Each tile picks which palette colour (colour 1–3, the highlight, or a custom colour) its shape, pattern and icon use. By default the shape uses colour 2, the pattern colour 1 and the icon colour 3.
- Shape identifies the effect. Keep the shape set small (about 8 to 10) so every effect is readable at a glance.
- No complex designs. Shape plus colour also keeps the game readable for colour-blind players.

### Starting tiles

The starting deck contains many tiles of each colour. These **plain tiles** have no effect or a very weak one. Better tiles are earned during the run.

## Deck

- The deck is a **pool**. When the grid needs a tile (initial fill, refill after matches, cascades), one is picked at random from the pool and moved onto the board.
- A tile on the board is out of the pool. It **returns to the pool only when destroyed**, either by being matched or by an effect. There is no separate discard pile or reshuffle.
- A destroyed tile can be redrawn on the same refill, so a small pool can bring effect tiles straight back.
- If the pool is empty when the grid needs a tile, the cell is filled with a **filler tile** (see below). This means the deck has no minimum size.

### Filler tiles

- Fillers are not part of the deck. They exist only to fill the board when the pool is empty.
- Fillers are tile definitions listed on the board config (ideally one per colour). When one is needed, it is picked at random from that list.
- Decided: fillers have a random colour and no effect, so the board is always matchable. Uncoloured duds were rejected because they cannot be matched and would clog the grid.
- Intended consequence: a deck smaller than the grid keeps every tile on the board at all times, which removes draw luck. This is considered a feature.
- If it proves too strong, counter-measures to consider later: a small filler downside, a minimum deck size, or relying on thin decks simply having fewer tiles to work with. Not needed yet.
- Open: whether fillers look distinct from plain deck tiles.

### Building the deck

- Adding tiles dilutes the chance of drawing every other tile, and removing weak tiles or swapping them for stronger ones is the main way to improve a deck.
- Once the deck is smaller than the grid, removing more tiles stops improving the odds of the rest, since all remaining tiles are already on the board.
- Decided: **tile rewards are a pick of 3 offers.** Each offer is a number of copies of a reward tile plus a number of plain tiles, all of one random colour other than the reward tile's, so the deck's colours stay balanced. Later, once a run deck exists, the plain tiles may instead use the deck's least common colour.

## Grid

- Grid size is **configurable** and may **change between encounters**.
- Treat grid dimensions as encounter data, not a hard-coded constant.
- Initial playtest size to try: 6x6.

### Swapping and resolving

- **Input:** drag a tile toward a neighbour to swap them (mouse or touch). One swap per drag. No tap-tap selection.
- **Invalid swaps:** a swap that makes no match animates back and does not count as a turn. Exception: swapping a colour bomb is always valid.
- **Matches:** 3 or more tiles of the same colour in a row or column, or a 2x2 square of one colour. Runs and squares that share a tile (L, T and block shapes) count as one match group.
- **Resolving:** matched tiles are destroyed and return to the pool, tiles fall down, and empty cells are refilled from the pool. This repeats until no matches remain. Each repeat is a cascade.
- **Swap hint:** as in Candy Crush, if the player goes a while without making a move, one valid swap is shown by highlighting every tile it would match. The hint always shows the move that clears the most tiles (ties picked at random). A colour bomb swap counts every tile it would destroy, and those tiles are highlighted too.

### Combo tiles

- Special match shapes create a **combo tile** (like striped candy) in place of one matched tile.
- **One combo per match group**, from its highest-priority shape. Priority, highest first: 5+ in a line, T/L (a row and a column of 3+ sharing a tile), 4 in a line, 2x2 square. Plain 3-matches make no combo.
- The combo takes the match's colour and appears on the tile the player moved if it is part of the match; otherwise (cascades) at a fixed cell of the shape.
- **Temporary:** combo tiles never join the deck. When destroyed they are gone for good. The matched tiles still return to the pool as usual.
- **4 in a line** makes a **Striped** tile (Line Clear effect), which destroys its whole row or column when destroyed. The line is chosen when it fires:
  - Matched by the player's swap: as in Candy Crush, a sideways swap clears the column and an up/down swap clears the row.
  - Hit by another line clear: the other direction (a row clear hitting it makes it clear its column), so chains reach new tiles.
  - Otherwise (cascades): random.
  - If the chosen line has no tiles left (e.g. two Striped tiles matched in the same line), it clears the other direction instead of doing nothing.
  - Decided: the line is destroyed from the Striped tile outward, so effects in it fire nearest first. At equal distance, left fires before right and below before above.
- **Colour bomb** (Colour Bomb effect) is **colourless**: it never matches. Swapping it with any neighbour is always a valid move (it counts as a turn) and destroys every tile of that neighbour's colour.
  - Destroyed without being swapped (e.g. hit by a line clear): destroys every tile of the most common colour on the board.
  - Swapped with another colour bomb: destroys the whole board.
  - Which match shape makes it is set in the board config's combo rules (5 in a line is the natural fit).
- **Bomb** (Explosion effect) is **coloured**, one per colour, like Striped tiles. It fires only when matched or hit by another effect, not on swap, and destroys the 3x3 area around it.
- What a combo does is the combo tile's own effect, not a board setting.
- Not decided yet: what the square, T/L and 5-line combos do, and whether swapping two combos together does something special.
- **Initial fill:** avoids creating matches where the pool allows it.
- **No valid moves:** the tiles already on the board are reshuffled. No tiles are drawn or returned.

## Encounters

- Each encounter is a fight against **one enemy at a time**.
- Both the player and the enemy have a **health pool**. Tile effects chip away at the enemy's health. Losing all player health ends the run.
- Turn-based: time is measured in player swaps, so cascades never cost time.
- Decided: **a run is 5 encounters**, one per level (1–5), in order. Each level has a group of enemies; each encounter is a random enemy from its level's group.
- Decided: **the run ends** when the player dies (defeat) or wins the last encounter (victory). An end screen then
  shows a victory or defeat card, stats from the run (which ones is configurable), and Main Menu / New Run buttons.
  The last win goes straight to the end screen, with no reward screen.
- Decided: **New Game+.** After the first victory the New Run button becomes **New Game+**: the run carries on (deck,
  charms, coins and max health kept; the player is fully healed) against a second set of 5 encounters. There is no New Game++: the second victory ends the
  run with a normal New Run button. The main menu has been cut for time; only New Run remains on the end screen.

### Health, block and statuses

- **Block** is the agreed name (not "shield"). Block absorbs damage before health.
- **Turns:** the player's turn is a fixed number of swaps (4 for now). It is a player stat, which charms can raise. The player can also end their turn early with an End Turn button. After the last swap (or ending early) the enemy takes its turn and its intent fires; then the player's next turn starts, so each side gets one turn per enemy action. Single swaps are not turns.
- Block is lost at the **start of its owner's turn**, so the player's block lasts until the enemy has acted. Charms may change this (e.g. "only lose 50% of your block at the start of your turn").
- Status effects (poison, stun, etc.) are a major part of the game and can be on either side.
- **Poison:** ticks at the start of its owner's turn (so enemy poison ticks at the start of the enemy turn), dealing damage equal to its stacks, then loses a configurable number of stacks (1 by default). The poison asset can instead be set to tick after every swap (before the enemy countdown ticks).
- **Status list:** decided, see [Status catalogue](#status-catalogue) below. Many are taken from Slay the Spire to save design time.
- **Health bar:** rectangular (a decorative frame is planned). Each damaging status (poison, and later others such as burn or bleed) shows its upcoming damage as its own coloured band, so several can show at once. The preview allows for preserved block.
- **Block display:** block appears on the health bar with its own icon and number, not among the status icons.
- **Damage display:** the main fill moves back as each hit lands, revealing a differently coloured underfill, which catches up once all effects have resolved.
- **Overkill:** decided, the enemy's health can go below 0. The killing blow and every hit after it (e.g. from the victory finale, where every remaining effect tile fires) keep counting down past zero. Overkill has no reward of its own; the Piggy Overkill charm turns it into coins. The player's health stops at 0.
- **Player health carries over** between encounters. This should be configurable in settings and changeable by a charm.
- Charms and statuses hook into combat events such as damage taken (e.g. "whenever you take damage, apply 5 poison").

### Status catalogue

Decided list of statuses to add. Most come from Slay the Spire, adapted to swaps and the turn rules above. "Turn" always means its owner's turn (see Turns); timed statuses count turns, not swaps. Values (X, percentages) live on each status asset.

General rules:

- **Strength and Dexterity apply per tile.** Every damage or block effect that fires gets the bonus, so a 5-match of Strikes gets +5 × Strength.
- **Vulnerable, Weak and Frail lose 1 stack at the start of their owner's turn**, not per swap. By default the first turn start after the status is applied is skipped, so N stacks last through the owner's next N turns (otherwise Weak 1 on the enemy would run out right before its attack). This is a toggle on each asset.
- Built for now, following Slay the Spire (can be changed): additive modifiers (Strength) apply before multipliers (Weak, Vulnerable), rounded down once, then block. Thorns answers every attack hit, so once per tile.

Core:

| Status | Effect |
|---|---|
| **Strength** | +X damage on each damage effect (per tile). |
| **Dexterity** | +X block on each block effect (per tile). |
| **Vulnerable** | Takes 50% more attack damage. Lasts N turns. |
| **Weak** | Deals 25% less attack damage. Lasts N turns. |
| **Frail** | Gains 25% less block. Lasts N turns. |
| **Artifact** | Negates the next debuff applied. Each stack negates one. |
| **Thorns** | Deals X damage back to the attacker each time it is hit. |
| **Regen** | Heals X at the start of its owner's turn, then loses 1 stack. |
| **Ritual** | Gains X Strength at the start of each of its owner's turns. |
| **Burn** | Like Poison (deals its stacks as damage at the start of its owner's turn), but never decays. |

Defensive:

| Status | Effect |
|---|---|
| **Intangible** | Each hit costs at most 1 health, after block, whatever kind of damage it is. Dread's kill still kills. Doesn't wear off over turns; each hit that costs health uses 1 stack. |
| **Metallicize** | Gains X block at the end of each of its owner's turns. |
| **Plated Armor** | Gains X block at the end of its owner's turn. Loses 1 stack whenever unblocked attack damage gets through. Fits the Armoured affix. |
| **Buffer** | Prevents the next instance of health loss. Each stack prevents one. |
| **Barricade** | Block is not lost at the start of its owner's turn. |
| **Dread** | Works exactly like Slay the Spire 2's Doom: at the end of its owner's turn, if Dread stacks are at least its current health, it dies. Never decays. The player's turn ends when the enemy's intent fires (before it acts), the enemy's after its intent's actions. |

Enemy powers (mostly on enemies, adapted to match-3):

| Status | Effect |
|---|---|
| **Sharp Hide** | The player takes X damage each time they match a given colour. Tiles of that colour must be visibly marked on the board so the player can see which matches will hurt them. |
| **Angry** | Gains X Strength each time it is hit. |
| **Enrage** | Gains X Strength each time the player matches a given colour. |
| **Hex** | Each match adds a black enemy tile to the player's pool. |
| **Beat of Death** | A debuff on the player: after every swap, the player loses health equal to its stacks, ignoring block. Never decays. |
| **Slow** | Takes 10% more damage per tile matched this turn. Rewards big cascades. |
| **Invincible** | Caps the damage it can take per turn. Counters huge cascade turns. |
| **Constricted** | Takes X damage at the start of its owner's turn. Never decays. |
| **Mode Shift** | After taking X damage, the enemy changes stance (different intents or statuses). Fits the theme; may drive boss phases. |

### Enemy intents

- The enemy telegraphs what it will do at the end of the player's turn (e.g. "Attack 8"). **Intents have no countdown of their own**: every intent fires when the player's turn ends.
- **Intent phases:** each enemy lists its intents, then three orders over them. **Startup** intents play in order at the start of the fight, each once (setup statuses, an opening Snooze). **Interrupt** intents play in order after it is interrupted. Afterwards the startup intents carry on, skipping the one that was interrupted. Once those are done, it picks from a **random** pool by weight every turn. Being interrupted again restarts the interrupt intents.
- **Interrupts** (like Slay the Spire 2's Terror Eel): an enemy can start the fight with an Interrupt status ("lose 120 health to interrupt"). Health lost counts down across turns (block doesn't count). At 0 the intent it is showing is replaced by its first interrupt intent (e.g. Snooze), which fires at the end of the turn instead. By default the status is then gone; a status can instead reset after the enemy's next turn. Whether the interrupting hit can overkill past the threshold depends on the status.
- **Damage cap** (like Slay the Spire 2's Skulking Colony): an enemy can have a status meaning it can't lose more than X health per turn, with no overkill. The icon counts down what it can still lose and refills each turn.
- **Stun adds swaps** before the enemy acts, delaying its intent.
- An intent can do several things (e.g. attack and block); each shows as its own icon and number.
- **Attacks can hit several times** (e.g. 3x3). Each hit is dealt separately, so block, Thorns and the like apply per hit.
- The player chooses whether to race the damage, defend, or deal with the threat. Player health makes defensive effects (block, heal) meaningful.

### Enemy tiles

- Enemies can **add their own tiles to the player's pool** to clog it.
- Enemy tiles are **black** and may carry their own effects, e.g. harmful when matched or active while on the board.
- Enemy tiles follow the pool rules: they appear on the board when drawn and return to the pool when destroyed.

### Colour rules

- Each enemy can have colour **weaknesses and resistances** (e.g. double damage from red, half from blue).
- A weakness may rotate during the fight to force the player to change which colour they match.

### Variety

- Grid size and shape can change per encounter, including blocked cells for unusual shapes.
- **Affixes** on standard enemies (e.g. Armoured, Regenerating, Hexer) create many fights from a small set of enemies.
- **Bosses** have phases that change the rules partway through the fight.

### Out of scope (for now)

- Enemies that shift the board (rotating rows, reversing gravity, shuffling). Considered too complex for gameplay and the jam's scope.

## Charms

**Charms** are passive items the player collects during a run, similar to Slay the Spire relics. Tiles decide what can happen on the board, and charms change the rules the player plays under.

### Design goals

- **Lower power, still satisfying.** Charms should drive decisions without breaking the game, closer to Slay the Spire relics than Balatro jokers.
- **Mostly conditional.** Prefer charms tied to a play pattern ("your first 5-match each fight deals double") over flat bonuses ("+1 damage to all matches").
- **Additive, not multiplicative.** Avoid charms that multiply each other so stacking stays balanced.
- **Few per run.** Hand them out slowly so each one is noticed (roughly 10 to 15 by the end of a run).
- **Trade-offs for strong charms.** Boss charms may be powerful with a cost attached.
- **Give the deck direction.** A charm should push the player toward collecting certain tiles or colours.

### Earning charms

- Decided: charms are earned from several sources: enemy rewards, shops, treasure events, and possibly others.
  Shops and treasure events are built (see [Events](#events)).
- Still open: whether there is a charm limit, and whether the same charm can be held twice (the code allows it for now).

### Example charms

- Matching your least common colour deals +2 damage.
- Plain tiles (no effect, fillers included) deal 1 damage when matched. Decided: it counts plain tiles, not only true fillers, because fillers rarely appear unless the deck is smaller than the board.
- +1 damage per 10 tiles in your pool (rewards large decks).
- Destroying a black tile grants 1 block.
- When an enemy attack countdown reaches 1, gain 3 block.
- Every 3rd cascade in a turn heals 1.
- Whenever you take X damage or less, reduce it to 1.
- Every time a tile deals direct damage, this charm deals X damage.
- Every 8 tiles destroyed, fire a laser from the charm at a random tile (the icon counts down the tiles left).
- **Lazy Shift:** when you end your turn, gain 3 block for each swap you didn't use.
- **Piggy Overkill:** after winning a fight, gain 1 coin for every 5 overkill damage.
- **Bounty Poster:** after defeating an enemy, gain 8 coins.
- **Coupon:** shop prices are 20% lower.
- **Pillow:** resting heals an extra 10% of max health.
- **Board Size:** your board is 1 column wider (or 1 row taller, set per charm).
- **Piggy Bank:** every 10 tiles destroyed, gain 1 coin.
- **Spark Plug:** at the end of your turn, deal 2 damage.
- **Turn Start Max Health:** at the start of your turn, gain 1 max HP. 10 uses for the whole run; the icon counts down the uses left.
- **Extra Swaps:** get 1 more swap each turn.
- **Long Shot:** if a swap's own matches clear 6+ tiles, gain 1 swap this turn. Cascades don't count, only the swap's initial matches.
- **Second Wind:** your last swap each turn deals double damage. (A multiplier, which the design goals usually avoid; chosen deliberately.)
- **Momentum:** each cascade after the first in a swap deals 1 damage.
- **Interest:** after each fight, gain 1 coin per 10 coins you hold. Nothing while in debt.
- **Slingshot:** every 3rd turn, shoot 1 arrow at a tile with an effect.
- **Bomb Radius:** bomb explosions reach 1 tile further (3x3 becomes 5x5).
- **Max Health:** raise your max health by 10 (and heal 10).
- **IOU:** you can spend up to 50 coins more than you have (go into debt). Coins gained later pay it off.

### Implementation notes

- Each charm reacts to game events such as match, cascade, tile destroyed, encounter start, and damage taken. The board should raise these as clean events so charms are mostly data plus a small script.
- Show active charms in a bar and flash a charm's icon when it triggers, so the player can see why something happened.
- Jam scope: roughly 15 to 20 charms.

## Tooltips

- **Hover almost anything** (statuses, tiles, charms, intents) to see a tooltip: a main card for the thing, plus a
  card for each keyword it mentions (e.g. a tile that applies Poison also explains Poison).
- **Live numbers:** tooltips show current values, e.g. a Strike's damage after Strength, not the base amount.
- **Tile text is generated** from the tile's effects, so it always matches their tuning values.
- **No touch stand-in:** tooltips are mouse hover only; there is no long-press for touch screens.

## Naming

- **Tile** is the agreed name for deck items.
- **Charm** is the agreed name for passive run items.
- **Coins** is the agreed name for the currency (older notes say "gold").

## Coins

- The player collects coins during a run, in several ways: tiles with a coin effect, defeating enemies, and
  later other sources.
- Coins carry over between encounters.
- Coins from tiles fly from the tile to the coin counter in the top bar.
- Decided: coins are spent in the shop event (see [Events](#events)).
- Still open: whether coins are spent anywhere else, and how much each source gives.

## Open Questions

- Does poison damage ignore block? (The poison asset has a toggle, on by default. Block is lost before poison ticks, so this only matters when block is preserved or gained again first.)
- Status catalogue: where Slow and Invincible go in the damage order (Strength, then Weak and Vulnerable, then block is built). When does "this turn" reset for Slow and Invincible? Do Constricted and Burn ignore block? (Burn follows the Poison asset's toggle for now.)
- Enemy tiles: does black match with other black tiles? Are enemy tiles removed from the pool when the encounter ends?
- What boss phases change, given that board-shifting enemy actions are out of scope.
- Enemy roster and affix list for the jam.
- Whether there is a charm limit, and whether duplicate charms are allowed. (How charms are earned is decided; see Earning charms.)
- What effects does the reward screen offer? (Tiles are removed with the Purge event; see [Events](#events).)
- Effect trigger order within a match and how cascades interact with match effects. (The order along a line clear is decided; see Combo tiles.) (Passive timing is decided; see Match and passive effects.)
- Player-facing name for match effects: "Activated" or "Match". "Match effect" is used in this doc for now.
- Shift mechanics beyond the basic swap (the theme): special tiles, abilities, or other ways to rearrange the board.
- Combo tiles: effects for the square, T/L and 5-line combos; combo + combo swaps; whether tiles destroyed by a combo trigger their match effects.
- Run structure: map or linear progression, boss. (Between encounters is decided; see [Events](#events). The number of encounters and the end of a run are decided; see [Encounters](#encounters).)
- Platform (WebGL?). Input is settled as drag-to-swap; see Swapping and resolving.
- Art direction. Decided: placeholder coloured shapes are used for now.
- Tile visuals: does the icon or the shape identify the effect, and what do the others (icon, pattern) communicate?
