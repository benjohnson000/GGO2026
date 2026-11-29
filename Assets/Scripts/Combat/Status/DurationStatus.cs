namespace ggo2026
{
    /// <summary>
    /// Runtime base for <see cref="DurationStatusSO"/> statuses: loses 1 stack at the start of its owner's turn, never
    /// per swap. Subclasses add the actual effect.
    /// </summary>
    public class DurationStatus : StatusEffect
    {
        // The effect is created when the status goes from 0 stacks, so this covers "first applied" only;
        // adding stacks to an existing status doesn't skip again.
        private bool skipNextTurnStart;

        public DurationStatus(DurationStatusSO settings)
        {
            skipNextTurnStart = settings.SkipFirstTurnStart;
        }

        public override void OnTurnStarted(Combat combat, Combatant combatant)
        {
            if (combatant != Owner || Stacks <= 0) return;

            if (skipNextTurnStart)
            {
                skipNextTurnStart = false;
                return;
            }
            combat.Enqueue(new ApplyStatusAction(Owner, Data, -1));
        }
    }
}
