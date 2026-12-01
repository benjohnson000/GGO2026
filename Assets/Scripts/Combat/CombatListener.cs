namespace ggo2026
{
    /// <summary>
    /// Base for anything that changes or reacts to a fight (and the board during it): statuses, charms, enemy affixes. Every hook does
    /// nothing by default; override only what you need.
    /// <para>
    /// <b>Modifiers</b> (<c>Modify*</c>) run only for listeners owned by the side they name: outgoing damage for the
    /// attacker's, incoming damage and block for the target's. They may only change the value passed in.
    /// <see cref="Combat.PreviewDamage"/> also runs them, for hits that haven't happened, so never use one to count
    /// or use something up: do that in a trigger.
    /// </para>
    /// <para>
    /// <b>Triggers</b> (<c>On*</c>) run for every listener, those owned by the event's target first. Check
    /// <see cref="Owner"/> to tell "you" from "the enemy". To change the fight, call <see cref="Combat.Enqueue"/>;
    /// never change a <see cref="Combatant"/> directly.
    /// </para>
    /// </summary>
    public abstract class CombatListener
    {
        /// <summary>The side this listener belongs to. Set when it is added to a fight or applied as a status.</summary>
        public Combatant Owner { get; internal set; }

        /// <summary>The owner is dealing <paramref name="damage"/>. Change its amount or flags.</summary>
        public virtual void ModifyOutgoingDamage(Combat combat, DamageInfo damage) { }

        /// <summary>The owner is about to take <paramref name="damage"/>, before block. Change its amount or flags.</summary>
        public virtual void ModifyIncomingDamage(Combat combat, DamageInfo damage) { }

        /// <summary>
        /// Multiplies damage the owner deals (e.g. Weak). Runs after every additive modifier on both sides; all
        /// multipliers are multiplied together and the result is rounded down once.
        /// </summary>
        public virtual float GetOutgoingDamageMultiplier(Combat combat, DamageInfo damage) => 1f;

        /// <summary>Multiplies damage the owner takes (e.g. Vulnerable). Same rules as <see cref="GetOutgoingDamageMultiplier"/>.</summary>
        public virtual float GetIncomingDamageMultiplier(Combat combat, DamageInfo damage) => 1f;

        /// <summary>The owner is gaining <paramref name="amount"/> block. Returns the amount to gain.</summary>
        public virtual int ModifyBlockGained(Combat combat, int amount) => amount;

        /// <summary>
        /// Multiplies block the owner gains (e.g. Frail), after every <see cref="ModifyBlockGained"/>. Multipliers are
        /// multiplied together and the result is rounded down once.
        /// </summary>
        public virtual float GetBlockGainedMultiplier(Combat combat, int amount) => 1f;

        /// <summary>
        /// <paramref name="stacks"/> (more than 0) of <paramref name="status"/> are about to be applied to the owner.
        /// Return true to cancel them (e.g. Artifact). If this listener is a status, it loses one stack straight away.
        /// Runs only for real applications, never for previews.
        /// </summary>
        public virtual bool NegatesStatus(Combat combat, StatusDataSO status, int stacks) => false;

        /// <summary>The owner's turn is starting and they will lose <paramref name="amount"/> block (all of it by default). Returns the amount to lose.</summary>
        public virtual int ModifyBlockLost(Combat combat, int amount) => amount;

        /// <summary>
        /// The owner is about to lose <paramref name="healthLost"/> health (more than 0) to <paramref name="damage"/>,
        /// after block. Returns the health to lose, e.g. less to cap the damage it can take. Also runs for previews.
        /// </summary>
        public virtual int ModifyHealthLost(Combat combat, DamageInfo damage, int healthLost) => healthLost;

        /// <summary>The owner (the player) gets <paramref name="swaps"/> swaps per turn. Returns how many to get, e.g. more for a charm.</summary>
        public virtual int ModifySwapsPerTurn(Combat combat, int swaps) => swaps;

        /// <summary>
        /// A laser tile the owner (the player) holds is firing <paramref name="count"/> lasers. Returns how many to fire,
        /// e.g. more for a charm. Not run for lasers a charm fires. Also runs for tooltips, so no side effects.
        /// </summary>
        public virtual int ModifyLaserCount(Combat combat, int count) => count;

        /// <summary>
        /// A bomb tile the owner (the player) holds is exploding with <paramref name="radius"/> (1 = 3x3). Returns the
        /// radius to use, e.g. more for a charm. Not run for explosions a charm fires. Also runs for tooltips, so no side effects.
        /// </summary>
        public virtual int ModifyExplosionRadius(Combat combat, int radius) => radius;

        public virtual void OnDamageDealt(Combat combat, DamageEvent damageEvent) { }

        public virtual void OnBlockChanged(Combat combat, BlockChangedEvent blockEvent) { }

        public virtual void OnHealed(Combat combat, HealedEvent healedEvent) { }

        public virtual void OnStatusChanged(Combat combat, StatusChangedEvent statusEvent) { }

        /// <summary>A turn started, after that combatant's block was removed.</summary>
        public virtual void OnTurnStarted(Combat combat, Combatant combatant) { }

        /// <summary>
        /// A turn ended. The player's ends after their last swap of the turn, just before the enemy's turn starts; the
        /// enemy's ends after its intent's actions, just before the player's turn starts. When the player's turn ends,
        /// the enemy's <see cref="Combatant.IntentCountdown"/> still holds the swaps they left unused (0 after their last
        /// swap; more after End Turn), and drops to 0 just after.
        /// </summary>
        public virtual void OnTurnEnded(Combat combat, Combatant combatant) { }

        /// <summary>An accepted swap has fully resolved. Runs before the enemy countdown ticks, so before any turn it causes.</summary>
        public virtual void OnSwapEnded(Combat combat) { }

        /// <summary>
        /// The swaps left before the enemy acts changed: ticked down by a swap, delayed (e.g. by stun) or set at the
        /// start of the player's turn.
        /// </summary>
        public virtual void OnCountdownChanged(Combat combat, CountdownChangedEvent countdownEvent) { }

        /// <summary>An enemy's intent changed: a new one was picked, or it was interrupted (<see cref="IntentChangedEvent.Interrupted"/>).</summary>
        public virtual void OnIntentChanged(Combat combat, IntentChangedEvent intentEvent) { }

        public virtual void OnCombatantDied(Combat combat, CombatantDiedEvent diedEvent) { }

        /// <summary>
        /// The fight is starting: after both sides' starting statuses, before the enemy's first intent and the player's
        /// first swap. Not a turn start, so block gained here lasts until the enemy has acted.
        /// </summary>
        public virtual void OnFightStarted(Combat combat) { }

        /// <summary>
        /// The board matched a group of tiles, before they are destroyed and before their effects fire.
        /// <see cref="MatchEvent.Cascade"/> is 0 for the swap's own matches. Doesn't run once the fight is over (the
        /// victory finale). What this queues flies from the middle of the match.
        /// </summary>
        public virtual void OnMatch(Combat combat, MatchEvent matchEvent) { }

        /// <summary>
        /// A tile left the board: matched, fired by a swap, or hit by another tile's effect
        /// (<see cref="TileDestroyedEvent.Cause"/>). Runs before the tile's own effects fire. Doesn't run once the fight is
        /// over. What this queues flies from the tile.
        /// </summary>
        public virtual void OnTileDestroyed(Combat combat, TileDestroyedEvent destroyedEvent) { }
    }
}
