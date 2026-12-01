namespace ggo2026
{
    /// <summary>Logs a <see cref="CharmCounterChangedEvent"/> for <see cref="Charm"/>. Queued by <see cref="Charm.SetCounter"/>.</summary>
    public class CharmCounterAction : CombatAction
    {
        public Charm Charm { get; }

        /// <summary>The number to show, or null to hide the counter.</summary>
        public int? Value { get; }

        public CharmCounterAction(Charm charm, int? value)
        {
            Charm = charm;
            Value = value;
        }

        internal override void Execute(Combat combat) => combat.ResolveCharmCounter(Charm, Value);
    }
}
