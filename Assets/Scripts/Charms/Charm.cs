using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// A charm's behaviour in one fight: a <see cref="CombatListener"/> owned by the player, created from its
    /// <see cref="CharmDataSO"/> at the start of every fight. Override the hooks it needs, as statuses do (see
    /// <see cref="CombatListener"/>), including the board triggers <see cref="CombatListener.OnMatch"/> and
    /// <see cref="CombatListener.OnTileDestroyed"/>. Charms should use the additive hooks, not the multipliers.
    /// <para>
    /// Call <see cref="Trigger"/> when the charm does something, before queueing what it does, so its icon flashes in
    /// the charm bar as that plays.
    /// </para>
    /// </summary>
    public class Charm : CombatListener
    {
        public CharmDataSO Data { get; internal set; }

        /// <summary>Run data the charm may read (the deck, the coins). Never null once the charm is in a fight.</summary>
        public CharmContext Context { get; internal set; }

        /// <summary>
        /// Queues a <see cref="CharmTriggeredEvent"/>, which flashes this charm's icon when it is shown. Call it before the
        /// actions it explains, so the flash comes first. Modifiers (<c>Modify*</c>) must not call it: they also run for
        /// previews. Flash from the matching trigger instead (e.g. <see cref="CombatListener.OnDamageDealt"/>).
        /// </summary>
        protected void Trigger(Combat combat)
        {
            combat.Enqueue(new CharmTriggeredAction(this));
        }

        /// <summary>The number last passed to <see cref="SetCounter"/> this fight, or null for no counter.</summary>
        public int? Counter { get; private set; }

        /// <summary>
        /// Sets the number shown on this charm's icon (e.g. tiles until it next fires), or hides it with null. Queues a
        /// <see cref="CharmCounterChangedEvent"/>, so the icon updates in order with the fight. A fresh charm is made each
        /// fight, so set it in <see cref="CombatListener.OnFightStarted"/> to show the starting value. Like
        /// <see cref="Trigger"/>, never call it from a modifier.
        /// </summary>
        protected void SetCounter(Combat combat, int? value)
        {
            Counter = value;
            combat.Enqueue(new CharmCounterAction(this, value));
        }

        /// <summary>
        /// Gives the player <paramref name="amount"/> coins, at any time in the fight (on the enemy's turn too). Queues a
        /// <see cref="CharmCoinsAction"/>: the coins go in the purse as it resolves, and the counter flies them in from
        /// this charm's icon in <paramref name="style"/> (null: the counter's default) when its event is shown. Does
        /// nothing for 0 or less, or without a purse (<see cref="CharmContext.Coins"/>). Never call it from a modifier.
        /// </summary>
        protected void GainCoins(Combat combat, int amount, ProjectileStyleSO style = null)
        {
            if (amount > 0) combat.Enqueue(new CharmCoinsAction(this, amount, style));
        }

        /// <summary>
        /// The player won this fight and all of it has played out, the victory finale included, so the enemy's
        /// <see cref="Combatant.Health"/> is final (below 0 by the overkill). Called once by <see cref="EncounterView"/>,
        /// just before the rewards or end screen open. Not a <see cref="CombatListener"/> trigger: the fight is over, so
        /// only queue things that still work, such as <see cref="Trigger"/> and <see cref="GainCoins"/>. The caller
        /// resolves the queue and shows the result.
        /// </summary>
        public virtual void OnVictory(Combat combat) { }

        /// <summary>
        /// Asks the board to fire <paramref name="effect"/> (e.g. a <see cref="LaserEffect"/>) as if from this charm. The
        /// board fires it once the tile effects it is resolving have fired, before tiles fall, and the view sends its
        /// projectiles from the charm's icon, tinted <paramref name="colour"/>. The effect has no tile
        /// (<see cref="TileEffectContext.Tile"/> is null). Dropped once the fight is over. Call it after <see cref="Trigger"/>.
        /// </summary>
        protected void FireBoardEffect(Combat combat, TileEffect effect, Color colour)
        {
            combat.RequestBoardEffect(new CharmBoardEffect(this, effect, colour));
        }
    }
}
