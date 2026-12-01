namespace ggo2026
{
    /// <summary>Logs a <see cref="CharmTriggeredEvent"/> for <see cref="Charm"/>. Queued by <see cref="Charm.Trigger"/>.</summary>
    public class CharmTriggeredAction : CombatAction
    {
        public Charm Charm { get; }

        public CharmTriggeredAction(Charm charm)
        {
            Charm = charm;
        }

        internal override void Execute(Combat combat) => combat.ResolveCharmTriggered(Charm);
    }
}
