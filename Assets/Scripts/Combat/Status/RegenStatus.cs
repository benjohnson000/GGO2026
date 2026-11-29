namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="RegenStatusSO"/>.</summary>
    public class RegenStatus : StatusEffect
    {
        private readonly RegenStatusSO settings;

        public RegenStatus(RegenStatusSO settings)
        {
            this.settings = settings;
        }

        public override void OnTurnStarted(Combat combat, Combatant combatant)
        {
            if (combatant != Owner || Stacks <= 0) return;

            combat.Enqueue(new HealAction(Owner, Stacks));
            combat.Enqueue(new ApplyStatusAction(Owner, Data, -settings.StacksLostPerTick));
        }
    }
}
