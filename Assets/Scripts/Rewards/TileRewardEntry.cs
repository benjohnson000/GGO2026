using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// One possible offer in a <see cref="TileRewardPoolSO"/>: copies of a reward tile, plus a number of plain tiles
    /// in one other colour (picked when the reward is rolled) to keep the deck's colours balanced.
    /// </summary>
    [Serializable]
    public class TileRewardEntry
    {
        [Tooltip("The tile on offer.")]
        [SerializeField] private TileDataSO tile;

        [Min(1)]
        [Tooltip("Copies of the tile added to the deck.")]
        [SerializeField] private int count = 1;

        [Min(0)]
        [Tooltip("Plain tiles added with it, all of one random colour other than the tile's.")]
        [SerializeField] private int plainCount = 2;

        public TileDataSO Tile => tile;
        public int Count => count;
        public int PlainCount => plainCount;
    }
}
