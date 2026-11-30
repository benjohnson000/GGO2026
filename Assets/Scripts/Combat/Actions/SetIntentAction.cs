namespace ggo2026
{
    /// <summary>Sets an enemy's intent, e.g. when the next one is picked at the start of the player's turn.</summary>
    public class SetIntentAction : CombatAction
    {
        public Combatant Target { get; }

        /// <summary>The intent to show, or null for none.</summary>
        public EnemyIntent Intent { get; }

        public SetIntentAction(Combatant target, EnemyIntent intent)
        {
            Target = target;
            Intent = intent;
        }

        internal override void Execute(Combat combat) => combat.ResolveIntent(Target, Intent, false);
    }
}
