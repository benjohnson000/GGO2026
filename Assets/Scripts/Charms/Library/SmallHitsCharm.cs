namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="SmallHitsCharmSO"/>.</summary>
    public class SmallHitsCharm : Charm
    {
        private readonly SmallHitsCharmSO settings;

        public SmallHitsCharm(SmallHitsCharmSO settings)
        {
            this.settings = settings;
        }

        // Runs only for hits on the owner. Statuses that cap damage run first, so this sees what they left.
        public override int ModifyHealthLost(Combat combat, DamageInfo damage, int healthLost)
        {
            return Applies(healthLost) ? 1 : healthLost;
        }

        // The modifier can't flash (it also runs for previews), so the flash follows the hit it softened. The hit's
        // unblocked damage stands in for what it would have cost, so a hit a status already capped into range doesn't flash.
        public override void OnDamageDealt(Combat combat, DamageEvent damageEvent)
        {
            if (damageEvent.Target != Owner || damageEvent.HealthLost != 1) return;

            int unblocked = damageEvent.Damage.Amount - damageEvent.Blocked;
            if (Applies(unblocked)) Trigger(combat);
        }

        private bool Applies(int healthLost)
        {
            return healthLost > 1 && healthLost <= settings.MaxDamage;
        }
    }
}
