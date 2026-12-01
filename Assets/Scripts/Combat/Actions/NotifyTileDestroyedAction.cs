namespace ggo2026
{
    /// <summary>
    /// Tells listeners a tile left the board (<see cref="CombatListener.OnTileDestroyed"/>). Queued by
    /// <see cref="Combat.NotifyTileDestroyed"/>, which the <see cref="Board"/> calls as it logs each <see cref="TileDestroyedEvent"/>.
    /// </summary>
    public class NotifyTileDestroyedAction : CombatAction
    {
        public TileDestroyedEvent Destroyed { get; }

        public NotifyTileDestroyedAction(TileDestroyedEvent destroyed)
        {
            Destroyed = destroyed;
        }

        internal override void Execute(Combat combat) => combat.ResolveTileDestroyed(Destroyed);
    }
}
