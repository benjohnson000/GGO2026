namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="FillerDamageCharmSO"/>.</summary>
    public class FillerDamageCharm : Charm
    {
        private readonly FillerDamageCharmSO settings;

        public FillerDamageCharm(FillerDamageCharmSO settings)
        {
            this.settings = settings;
        }

        public override void OnTileDestroyed(Combat combat, TileDestroyedEvent destroyedEvent)
        {
            // A cause means another tile's effect destroyed it, so it wasn't matched.
            if (!destroyedEvent.Tile.IsFiller || destroyedEvent.Cause != null) return;

            Trigger(combat);
            combat.Enqueue(new DealDamageAction(Owner, combat.GetOpponent(Owner), settings.Damage, destroyedEvent.Tile.Colour));
        }
    }
}
