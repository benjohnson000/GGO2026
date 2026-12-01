namespace ggo2026
{
    /// <summary>
    /// A charm gave the player coins (<see cref="Charm.GainCoins"/>). They are already in the purse; when this is shown,
    /// the coin counter flies them in from the charm's icon. <see cref="CombatEvent.Target"/> is the charm's owner.
    /// </summary>
    public class CharmCoinsGainedEvent : CombatEvent
    {
        public Charm Charm { get; }

        public CharmDataSO Data => Charm.Data;

        public int Amount { get; }

        /// <summary>How the coins fly to the counter, or null for the counter's default.</summary>
        public ProjectileStyleSO Style { get; }

        public CharmCoinsGainedEvent(Charm charm, int amount, ProjectileStyleSO style) : base(charm.Owner)
        {
            Charm = charm;
            Amount = amount;
            Style = style;
        }
    }
}
