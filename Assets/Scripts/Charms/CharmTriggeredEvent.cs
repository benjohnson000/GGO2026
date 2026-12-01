namespace ggo2026
{
    /// <summary>
    /// A charm did something. Logged just before the actions it queued, so the charm bar can flash its icon as they
    /// play. <see cref="CombatEvent.Target"/> is the charm's owner. Changes nothing and doesn't fly from a tile.
    /// </summary>
    public class CharmTriggeredEvent : CombatEvent
    {
        public Charm Charm { get; }

        public CharmDataSO Data => Charm.Data;

        public CharmTriggeredEvent(Charm charm) : base(charm.Owner)
        {
            Charm = charm;
        }
    }
}
