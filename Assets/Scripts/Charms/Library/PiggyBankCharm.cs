namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="PiggyBankCharmSO"/>.</summary>
    public class PiggyBankCharm : Charm
    {
        private readonly PiggyBankCharmSO settings;
        private int remaining;

        public PiggyBankCharm(PiggyBankCharmSO settings)
        {
            this.settings = settings;
            remaining = settings.TilesPerPayout;
        }

        public override void OnFightStarted(Combat combat)
        {
            SetCounter(combat, remaining);
        }

        public override void OnTileDestroyed(Combat combat, TileDestroyedEvent destroyedEvent)
        {
            remaining--;
            if (remaining > 0)
            {
                SetCounter(combat, remaining);
                return;
            }

            remaining = settings.TilesPerPayout;
            SetCounter(combat, remaining);

            Trigger(combat);
            GainCoins(combat, settings.Coins, settings.CoinProjectile);
        }
    }
}
