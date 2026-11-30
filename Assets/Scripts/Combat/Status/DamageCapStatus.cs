namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="DamageCapStatusSO"/>.</summary>
    public class DamageCapStatus : HealthBudgetStatus
    {
        public override bool StaysAtZeroStacks => true;

        public override int ModifyHealthLost(Combat combat, DamageInfo damage, int healthLost)
        {
            return System.Math.Min(healthLost, Remaining);
        }

        public override void OnDamageDealt(Combat combat, DamageEvent damageEvent)
        {
            if (damageEvent.Target != Owner || damageEvent.HealthLost <= 0) return;
            Spend(combat, damageEvent.HealthLost);
        }

        public override void OnTurnStarted(Combat combat, Combatant combatant)
        {
            // Refilled as the owner's own turn starts, so damage during that turn (e.g. Thorns) counts toward the
            // opponent's turn that follows, and each of the opponent's turns starts with whatever is left of it.
            if (combatant == Owner) Refill(combat, Full);
        }
    }
}
