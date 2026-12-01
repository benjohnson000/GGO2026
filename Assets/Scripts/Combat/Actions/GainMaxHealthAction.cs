namespace ggo2026
{
    /// <summary>Raises max health by an amount and heals the same amount (e.g. a charm's "gain X max HP").</summary>
    public class GainMaxHealthAction : CombatAction
    {
        public Combatant Target { get; }
        public int Amount { get; }

        public GainMaxHealthAction(Combatant target, int amount)
        {
            Target = target;
            Amount = amount;
        }

        internal override void Execute(Combat combat) => combat.ResolveGainMaxHealth(Target, Amount);
    }
}
