namespace ggo2026
{
    /// <summary>
    /// The enemy's intent changed: a new one was picked at the start of the player's turn, or the current one was
    /// interrupted. Logged by <see cref="SetIntentAction"/> and <see cref="InterruptIntentAction"/>, and heard by
    /// <see cref="CombatListener.OnIntentChanged"/>.
    /// </summary>
    public class IntentChangedEvent : CombatEvent
    {
        /// <summary>The intent shown before, or null.</summary>
        public EnemyIntent OldIntent { get; }

        /// <summary>The new intent, or null when the enemy has none.</summary>
        public EnemyIntent Intent { get; }

        /// <summary>True when the old intent was interrupted (see <see cref="InterruptStatusSO"/>) rather than fired.</summary>
        public bool Interrupted { get; }

        public IntentChangedEvent(Combatant target, EnemyIntent oldIntent, EnemyIntent intent, bool interrupted) : base(target)
        {
            OldIntent = oldIntent;
            Intent = intent;
            Interrupted = interrupted;
        }
    }
}
