using UnityEngine;

namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="IntangibleStatusSO"/>.</summary>
    public class IntangibleStatus : StatusEffect
    {
        // Several hits can land in one resolve before their queued stack losses run (like HealthBudgetStatus), so this
        // counts the losses still queued, and the last stack doesn't shield every hit in the same cascade.
        private int pending;

        private int Remaining => Mathf.Max(0, Stacks - pending);

        public override int ModifyHealthLost(Combat combat, DamageInfo damage, int healthLost)
        {
            // Dread's kill takes all remaining health by design, so Intangible doesn't save its owner from it.
            if (Remaining <= 0 || damage.Kind == DamageKind.Dread) return healthLost;
            return Mathf.Min(1, healthLost);
        }

        public override void OnDamageDealt(Combat combat, DamageEvent damageEvent)
        {
            // Only hits that cost health use a stack; fully blocked hits don't.
            if (damageEvent.Target != Owner || damageEvent.HealthLost <= 0 || Remaining <= 0) return;
            if (damageEvent.Damage.Kind == DamageKind.Dread) return;

            pending++;
            combat.Enqueue(new ApplyStatusAction(Owner, Data, -1, true));
        }

        public override void OnStatusChanged(Combat combat, StatusChangedEvent statusEvent)
        {
            if (statusEvent.Target != Owner || statusEvent.Status != Data) return;
            // A queued loss has run, so it is in the stacks now.
            if (statusEvent.NewStacks < statusEvent.OldStacks) pending = Mathf.Max(0, pending - (statusEvent.OldStacks - statusEvent.NewStacks));
        }
    }
}
