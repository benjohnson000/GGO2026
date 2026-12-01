namespace ggo2026
{
    /// <summary>
    /// Adds block to a combatant, after the owner's block-gain modifiers (Dexterity, Frail) unless
    /// <see cref="IgnoresModifiers"/> is set.
    /// </summary>
    public class GainBlockAction : CombatAction
    {
        public Combatant Target { get; }
        public int Amount { get; }

        /// <summary>
        /// True to add <see cref="Amount"/> as it is, skipping <see cref="CombatListener.ModifyBlockGained"/> and
        /// <see cref="CombatListener.GetBlockGainedMultiplier"/>. For block from statuses such as Plated Armor.
        /// </summary>
        public bool IgnoresModifiers { get; }

        public GainBlockAction(Combatant target, int amount, bool ignoresModifiers = false)
        {
            Target = target;
            Amount = amount;
            IgnoresModifiers = ignoresModifiers;
        }

        internal override void Execute(Combat combat) => combat.ResolveGainBlock(Target, Amount, IgnoresModifiers);
    }
}
