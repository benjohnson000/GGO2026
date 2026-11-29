using System;
using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The player's deck for a run: one <see cref="TileDataSO"/> entry per copy. It holds definitions, not
    /// <see cref="Tile"/>s, so each fight gets fresh tiles from <see cref="AddTo"/> and nothing from one fight's board
    /// (fillers, combos, positions) carries into the next.
    /// </summary>
    public class Deck
    {
        private readonly List<TileDataSO> tiles = new List<TileDataSO>();

        /// <summary>Raised after tiles are added.</summary>
        public event Action Changed;

        /// <summary>Every copy in the deck, in the order added.</summary>
        public IReadOnlyList<TileDataSO> Tiles => tiles;

        public int Count => tiles.Count;

        /// <summary>
        /// Adds <paramref name="count"/> copies of <paramref name="data"/>. Returns false (adding nothing) for a null
        /// tile or one whose colour is neither None nor a matchable colour (e.g. a leftover multi-colour value).
        /// </summary>
        public bool Add(TileDataSO data, int count = 1)
        {
            if (data == null || count <= 0) return false;

            // Colourless tiles are allowed (e.g. colour bombs); any other colour must be a real one.
            if (data.Colour != TileColour.None && !TileColourUtils.IsMatchable(data.Colour))
            {
                Debug.LogError($"Deck: tile '{data.name}' has invalid colour '{data.Colour}', so it isn't added.", data);
                return false;
            }

            for (int i = 0; i < count; i++) tiles.Add(data);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Puts a fresh <see cref="Tile"/> for every copy into <paramref name="pool"/>, e.g. at the start of a fight.</summary>
        public void AddTo(TilePool pool)
        {
            if (pool == null) return;
            foreach (TileDataSO data in tiles) pool.Add(new Tile(data));
        }
    }
}
