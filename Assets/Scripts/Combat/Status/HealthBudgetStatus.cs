using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Base for statuses whose stacks are health the owner can still lose (Interrupt, Damage Cap). Each time the owner
    /// loses health, the stacks go down by that much (block doesn't count), as a reaction shown when the hit lands.
    /// <para>
    /// Several hits can land in one resolve before any of their stack losses run, so it tracks what those queued
    /// losses have already spent: <see cref="Remaining"/> is the true budget, not the stale stack count.
    /// </para>
    /// </summary>
    public abstract class HealthBudgetStatus : StatusEffect
    {
        private int pending;

        /// <summary>Health the owner can still lose from the budget, counting stack losses still queued.</summary>
        protected int Remaining => Mathf.Max(0, Stacks - pending);

        /// <summary>
        /// Takes up to <paramref name="healthLost"/> from the budget and queues the stack loss. Returns how much it took,
        /// so 0 when the budget is empty.
        /// </summary>
        protected int Spend(Combat combat, int healthLost)
        {
            int spent = Mathf.Min(healthLost, Remaining);
            if (spent <= 0) return 0;

            pending += spent;
            combat.Enqueue(new ApplyStatusAction(Owner, Data, -spent, true));
            return spent;
        }

        /// <summary>Queues stacks back up to <paramref name="stacks"/> (as a reaction), e.g. a refill or a reset.</summary>
        protected void Refill(Combat combat, int stacks)
        {
            int missing = stacks - Remaining;
            if (missing > 0) combat.Enqueue(new ApplyStatusAction(Owner, Data, missing, true));
        }

        /// <summary>The most stacks it has had, e.g. its starting 120: what a reset or refill restores.</summary>
        protected int Full { get; private set; }

        public override void OnStatusChanged(Combat combat, StatusChangedEvent statusEvent)
        {
            if (statusEvent.Target != Owner || statusEvent.Status != Data) return;

            if (statusEvent.NewStacks > Full) Full = statusEvent.NewStacks;
            // A queued loss has run, so it is in the stacks now.
            if (statusEvent.NewStacks < statusEvent.OldStacks) pending = Mathf.Max(0, pending - (statusEvent.OldStacks - statusEvent.NewStacks));
        }
    }
}
