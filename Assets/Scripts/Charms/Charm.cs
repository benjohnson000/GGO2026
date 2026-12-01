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
    }
}
