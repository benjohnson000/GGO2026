namespace ggo2026
{
    /// <summary>
    /// One rolled option on the tile choice screen: <see cref="Count"/> copies of <see cref="Tile"/> and
    /// <see cref="PlainCount"/> copies of <see cref="PlainTile"/> (a plain tile of another colour). Rolled once when
    /// the reward is made, so reopening the screen shows the same offers.
    /// </summary>
    public class TileRewardOffer
    {
        public TileDataSO Tile { get; }
        public int Count { get; }

        /// <summary>The plain tile added alongside, or null when the offer has none.</summary>
        public TileDataSO PlainTile { get; }

        /// <summary>Copies of <see cref="PlainTile"/>; 0 when it is null.</summary>
        public int PlainCount { get; }

        public bool HasPlainTiles => PlainTile != null && PlainCount > 0;

        public TileRewardOffer(TileDataSO tile, int count, TileDataSO plainTile, int plainCount)
        {
            Tile = tile;
            Count = count;
            PlainTile = plainTile;
            PlainCount = plainTile != null ? plainCount : 0;
        }
    }
}
