using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Logged by <see cref="Board.ResolveFinale"/> just before it destroys one tile with effects after a won fight.
    /// Followed by that tile's <see cref="TileDestroyedEvent"/> and everything its effects set off. The view uses it as a
    /// beat, so the finale fires one tile at a time.
    /// </summary>
    public class FinaleTriggerEvent : BoardEvent
    {
        public Tile Tile { get; }
        public Vector2Int Cell { get; }

        /// <summary>0 for the first tile of the finale, 1 for the next, and so on.</summary>
        public int Index { get; }

        public FinaleTriggerEvent(Tile tile, Vector2Int cell, int index)
        {
            Tile = tile;
            Cell = cell;
            Index = index;
        }
    }
}
