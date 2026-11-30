namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="InterruptStatusSO"/>.</summary>
    public class InterruptStatus : HealthBudgetStatus
    {
        // Spent: the intent has been interrupted and the stacks are at (or heading to) 0.
        private bool interrupted;

        // Set once the enemy's turn after the interrupt has started, so the reset waits for the end of that turn even
        // when the interrupt itself happened during an enemy turn (e.g. from Thorns).
        private bool sleeping;

        private InterruptStatusSO Settings => Data as InterruptStatusSO;

        public override bool StaysAtZeroStacks => Settings != null && Settings.ResetAfterTurn;

        public override int ModifyHealthLost(Combat combat, DamageInfo damage, int healthLost)
        {
            if (interrupted || Settings == null || Settings.Overkill) return healthLost;
            return System.Math.Min(healthLost, Remaining);
        }

        public override void OnDamageDealt(Combat combat, DamageEvent damageEvent)
        {
            if (interrupted || damageEvent.Target != Owner || damageEvent.HealthLost <= 0) return;
            if (Spend(combat, damageEvent.HealthLost) <= 0 || Remaining > 0) return;

            // Queued after the stack loss, so the stacks show 0 before the intent switches.
            interrupted = true;
            combat.Enqueue(new InterruptIntentAction(Owner, Owner.Intent));
        }

        public override void OnTurnStarted(Combat combat, Combatant combatant)
        {
            if (interrupted && combatant == Owner) sleeping = true;
        }

        public override void OnTurnEnded(Combat combat, Combatant combatant)
        {
            if (!sleeping || combatant != Owner || !StaysAtZeroStacks) return;

            interrupted = false;
            sleeping = false;
            Refill(combat, Full);
        }
    }
}
