namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="DamageCoinsCharmSO"/>.</summary>
    public class DamageCoinsCharm : Charm
    {
        private readonly DamageCoinsCharmSO settings;

        public DamageCoinsCharm(DamageCoinsCharmSO settings)
        {
            this.settings = settings;
        }

        public override void OnDamageDealt(Combat combat, DamageEvent damageEvent)
        {
            if (damageEvent.Target != Owner || damageEvent.HealthLost <= 0) return;

            Trigger(combat);
            GainCoins(combat, damageEvent.HealthLost, settings.CoinProjectile);
        }
    }
}
