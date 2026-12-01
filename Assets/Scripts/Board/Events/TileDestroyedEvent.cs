using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>A tile left the board and went back to the pool (fillers are discarded instead).</summary>
    public class TileDestroyedEvent : BoardEvent
    {
        private static readonly CombatEvent[] NoCombatEvents = new CombatEvent[0];

        public Tile Tile { get; }
        public Vector2Int Cell { get; }

        /// <summary>The effect that destroyed the tile, or null if it was matched, fired by a swap or cleared by the finale.</summary>
        public TileEffectActivatedEvent Cause { get; }

        /// <summary>
        /// What listeners (charms) did in response (<see cref="CombatListener.OnTileDestroyed"/>), in order. Set by the
        /// board; empty if nothing.
        /// </summary>
        public IReadOnlyList<CombatEvent> CombatEvents { get; internal set; } = NoCombatEvents;

        public TileDestroyedEvent(Tile tile, Vector2Int cell, TileEffectActivatedEvent cause = null)
        {
            Tile = tile;
            Cell = cell;
            Cause = cause;
        }
    }
}
