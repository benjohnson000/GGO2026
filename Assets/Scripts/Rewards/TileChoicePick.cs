using UnityEngine;

namespace ggo2026
{
    /// <summary>The offer picked on the tile choice screen, and where its tiles were drawn on the card (for the flight to the deck).</summary>
    public class TileChoicePick
    {
        public TileRewardOffer Offer { get; }

        /// <summary>World position of the reward tile on the picked card.</summary>
        public Vector3 TileOrigin { get; }

        /// <summary>World position of the plain tile on the picked card.</summary>
        public Vector3 PlainOrigin { get; }

        public TileChoicePick(TileRewardOffer offer, Vector3 tileOrigin, Vector3 plainOrigin)
        {
            Offer = offer;
            TileOrigin = tileOrigin;
            PlainOrigin = plainOrigin;
        }
    }
}
