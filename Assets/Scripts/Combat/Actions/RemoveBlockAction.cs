namespace ggo2026
{
    /// <summary>
    /// Takes block away from a combatant, ignoring modifiers. <see cref="Amount"/> 0 or less removes all of it.
    /// Logs a <see cref="BlockChangedEvent"/>.
    /// </summary>
    public class RemoveBlockAction : CombatAction
    {
        public Combatant Target { get; }

        /// <summary>Block to remove, or 0 or less for all of it.</summary>
        public int Amount { get; }

        public RemoveBlockAction(Combatant target, int amount = 0)
        {
            Target = target;
            Amount = amount;
        }

        internal override void Execute(Combat combat) => combat.ResolveRemoveBlock(Target, Amount);
    }
}
