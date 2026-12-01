namespace ggo2026
{
    /// <summary>
    /// A charm's counter changed (<see cref="Charm.SetCounter"/>), so the charm bar can update its icon as this is shown.
    /// <see cref="CombatEvent.Target"/> is the charm's owner. Changes nothing and doesn't fly from a tile.
    /// </summary>
    public class CharmCounterChangedEvent : CombatEvent
    {
        public Charm Charm { get; }

        public CharmDataSO Data => Charm.Data;

        /// <summary>The number to show, or null to hide the counter.</summary>
        public int? Value { get; }

        public CharmCounterChangedEvent(Charm charm, int? value) : base(charm.Owner)
        {
            Charm = charm;
            Value = value;
        }
    }
}
