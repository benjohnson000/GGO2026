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

        /// <summary>Raised after tiles are added, removed or replaced.</summary>
        public event Action Changed;

        /// <summary>Raised after tiles are removed, with how many, before <see cref="Changed"/>. Additions have no such event: whoever adds tiles shows them (<see cref="DeckScreen.ShowAdded"/>).</summary>
        public event Action<int> Removed;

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

        /// <summary>
        /// Removes the copies at <paramref name="indices"/> (positions in <see cref="Tiles"/>; duplicates and indices
        /// out of range are ignored). Returns how many were removed.
        /// </summary>
        public int RemoveAt(IEnumerable<int> indices)
        {
            if (indices == null) return 0;

            // Highest first, so removing one doesn't shift the positions still to remove.
            List<int> sorted = new List<int>(indices);
            sorted.Sort();
            int removed = 0;
            int last = -1;
            for (int i = sorted.Count - 1; i >= 0; i--)
            {
                int index = sorted[i];
                if (index == last || index < 0 || index >= tiles.Count) continue;
                last = index;
                tiles.RemoveAt(index);
                removed++;
            }

            if (removed == 0) return 0;
            Removed?.Invoke(removed);
            Changed?.Invoke();
            return removed;
        }

        /// <summary>
        /// Swaps the copy at <paramref name="index"/> for <paramref name="data"/>, keeping its position, e.g. to recolour
        /// it. Returns false (changing nothing) for an index out of range or a tile <see cref="Add"/> would refuse.
        /// </summary>
        public bool Replace(int index, TileDataSO data)
        {
            if (index < 0 || index >= tiles.Count || data == null) return false;
            if (data.Colour != TileColour.None && !TileColourUtils.IsMatchable(data.Colour))
            {
                Debug.LogError($"Deck: tile '{data.name}' has invalid colour '{data.Colour}', so it isn't swapped in.", data);
                return false;
            }

            tiles[index] = data;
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
