namespace ggo2026
{
    /// <summary>
    /// Gives the player coins for <see cref="Charm"/> and logs a <see cref="CharmCoinsGainedEvent"/>. Queued by
    /// <see cref="Charm.GainCoins"/>.
    /// </summary>
    public class CharmCoinsAction : CombatAction
    {
        public Charm Charm { get; }
        public int Amount { get; }

        /// <summary>How the coins fly to the counter, or null for the counter's default.</summary>
        public ProjectileStyleSO Style { get; }

        public CharmCoinsAction(Charm charm, int amount, ProjectileStyleSO style)
        {
            Charm = charm;
            Amount = amount;
            Style = style;
        }

        internal override void Execute(Combat combat) => combat.ResolveCharmCoins(this);
    }
}
