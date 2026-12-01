namespace ggo2026
{
    /// <summary>Max health changed (<see cref="GainMaxHealthAction"/>), with the health it left the target at.</summary>
    public class MaxHealthChangedEvent : CombatEvent
    {
        public int OldMaxHealth { get; }
        public int NewMaxHealth { get; }
        public int HealthAfter { get; }

        public MaxHealthChangedEvent(Combatant target, int oldMaxHealth, int newMaxHealth, int healthAfter) : base(target)
        {
            OldMaxHealth = oldMaxHealth;
            NewMaxHealth = newMaxHealth;
            HealthAfter = healthAfter;
        }
    }
}
