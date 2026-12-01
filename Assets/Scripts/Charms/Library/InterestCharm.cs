namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="InterestCharmSO"/>.</summary>
    public class InterestCharm : Charm
    {
        private readonly InterestCharmSO settings;

        public InterestCharm(InterestCharmSO settings)
        {
            this.settings = settings;
        }

        public override void OnVictory(Combat combat)
        {
            CoinPurse purse = Context?.Coins;
            // In debt (below 0) earns nothing.
            if (purse == null || purse.Amount <= 0) return;

            int interest = purse.Amount / settings.CoinsPerInterest;
            if (interest <= 0) return;

            Trigger(combat);
            GainCoins(combat, interest, settings.CoinProjectile);
        }
    }
}
