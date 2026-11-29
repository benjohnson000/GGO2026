namespace ggo2026
{
    /// <summary>A combatant's turn ended. Logged before turn-end triggers.</summary>
    public class TurnEndedEvent : CombatEvent
    {
        public TurnEndedEvent(Combatant target) : base(target)
        {
        }
    }
}
