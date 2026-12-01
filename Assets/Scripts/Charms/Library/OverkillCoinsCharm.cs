namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="OverkillCoinsCharmSO"/>.</summary>
    public class OverkillCoinsCharm : Charm
    {
        private readonly OverkillCoinsCharmSO settings;

        public OverkillCoinsCharm(OverkillCoinsCharmSO settings)
        {
            this.settings = settings;
        }

        public override void OnVictory(Combat combat)
        {
            // The enemy's health goes below 0 by the overkill (see Combat.ResolveDamage).
            int overkill = -combat.GetOpponent(Owner).Health;
            int coins = overkill / settings.DamagePerCoin;
            if (coins <= 0) return;

            Trigger(combat);
            GainCoins(combat, coins, settings.CoinProjectile);
        }
    }
}
