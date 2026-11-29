namespace ggo2026
{
    /// <summary>Ends a combatant's turn: logs it, then turn-end triggers fire.</summary>
    public class EndTurnAction : CombatAction
    {
        public Combatant Combatant { get; }

        public EndTurnAction(Combatant combatant)
        {
            Combatant = combatant;
        }

        internal override void Execute(Combat combat) => combat.ResolveEndTurn(Combatant);
    }
}
