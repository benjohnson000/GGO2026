namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="BowCharmSO"/>.</summary>
    public class BowCharm : Charm
    {
        private readonly BowCharmSO settings;
        private int remaining;

        public BowCharm(BowCharmSO settings)
        {
            this.settings = settings;
            remaining = settings.TilesPerShot;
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

            remaining = settings.TilesPerShot;
            SetCounter(combat, remaining);

            Trigger(combat);
            FireBoardEffect(combat, settings.Effect, settings.ProjectileColour);
        }
    }
}
