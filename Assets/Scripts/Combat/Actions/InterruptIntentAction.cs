namespace ggo2026
{
    /// <summary>
    /// Interrupts an enemy's intent: starts its interrupt sequence (<see cref="IntentSchedule.Interrupt"/>) and switches
    /// to the first of it, e.g. a Snooze. Does nothing if the intent has changed since this was queued, or the enemy
    /// has no interrupt intents.
    /// </summary>
    public class InterruptIntentAction : CombatAction
    {
        public Combatant Target { get; }

        /// <summary>The intent being interrupted.</summary>
        public EnemyIntent Intent { get; }

        public InterruptIntentAction(Combatant target, EnemyIntent intent)
        {
            Target = target;
            Intent = intent;
        }

        internal override void Execute(Combat combat) => combat.ResolveInterrupt(Target, Intent);
    }
}
