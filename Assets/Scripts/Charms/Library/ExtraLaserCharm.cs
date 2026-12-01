namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="ExtraLaserCharmSO"/>.</summary>
    public class ExtraLaserCharm : Charm
    {
        private readonly ExtraLaserCharmSO settings;

        public ExtraLaserCharm(ExtraLaserCharmSO settings)
        {
            this.settings = settings;
        }

        // Runs only for the owner's (the player's) laser tiles, and also for tooltips.
        public override int ModifyLaserCount(Combat combat, int count)
        {
            return count + settings.ExtraLasers;
        }

        // The modifier can't flash, so flash as a laser tile leaves the board, just before its laser fires.
        public override void OnTileDestroyed(Combat combat, TileDestroyedEvent destroyedEvent)
        {
            if (destroyedEvent.Tile != null && destroyedEvent.Tile.HasEffect<LaserEffect>()) Trigger(combat);
        }
    }
}
