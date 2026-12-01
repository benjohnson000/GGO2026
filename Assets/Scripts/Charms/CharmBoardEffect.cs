using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// A tile effect a charm asked the board to fire (<see cref="Charm.FireBoardEffect"/>). Held by the
    /// <see cref="Combat"/> until the <see cref="Board"/> takes it at its next safe point.
    /// </summary>
    public readonly struct CharmBoardEffect
    {
        public Charm Charm { get; }
        public TileEffect Effect { get; }

        /// <summary>Tints the effect's projectiles (where a tile would use its own colour).</summary>
        public Color Colour { get; }

        public CharmBoardEffect(Charm charm, TileEffect effect, Color colour)
        {
            Charm = charm;
            Effect = effect;
            Colour = colour;
        }
    }
}
