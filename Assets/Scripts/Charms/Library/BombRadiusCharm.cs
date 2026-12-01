namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="BombRadiusCharmSO"/>.</summary>
    public class BombRadiusCharm : Charm
    {
        private readonly BombRadiusCharmSO settings;

        public BombRadiusCharm(BombRadiusCharmSO settings)
        {
            this.settings = settings;
        }

        // Runs only for the owner's (the player's) bomb tiles, and also for tooltips.
        public override int ModifyExplosionRadius(Combat combat, int radius)
        {
            return radius + settings.ExtraRadius;
        }

        // The modifier can't flash, so flash as a bomb tile leaves the board, just before it explodes.
        public override void OnTileDestroyed(Combat combat, TileDestroyedEvent destroyedEvent)
        {
            if (destroyedEvent.Tile != null && destroyedEvent.Tile.HasEffect<ExplosionEffect>()) Trigger(combat);
        }
    }
}
