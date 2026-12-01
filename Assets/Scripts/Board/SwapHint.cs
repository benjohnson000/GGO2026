using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// A swap the board would accept, and the tiles it would clear, for showing the player a move they could make.
    /// Found by <see cref="Board.FindSwapHints"/>; only valid until the board next changes.
    /// </summary>
    public class SwapHint
    {
        private readonly List<Tile> tiles = new List<Tile>();
        private readonly List<Vector2Int> cells = new List<Vector2Int>();

        /// <summary>The two cells to swap.</summary>
        public Vector2Int CellA { get; }
        public Vector2Int CellB { get; }

        /// <summary>
        /// Every tile the swap's own matches would clear, including the swapped tile(s) that complete them. For a swap that
        /// fires a swap-activated tile (colour bomb), the two swapped tiles and every tile its effects would target directly.
        /// Parallel to <see cref="Cells"/>.
        /// </summary>
        public IReadOnlyList<Tile> Tiles => tiles;

        /// <summary>Where each of <see cref="Tiles"/> is now, before the swap.</summary>
        public IReadOnlyList<Vector2Int> Cells => cells;

        internal SwapHint(Vector2Int cellA, Vector2Int cellB)
        {
            CellA = cellA;
            CellB = cellB;
        }

        internal void Add(Tile tile, Vector2Int cell)
        {
            tiles.Add(tile);
            cells.Add(cell);
        }
    }
}
