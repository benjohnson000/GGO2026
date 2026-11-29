using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Opens the tile choice screen with a few tile bundles; collected once the player picks one, which adds the
    /// offer's tiles and plain tiles to the run's deck.
    /// </summary>
    public class TileChoiceReward : Reward
    {
        private readonly List<TileRewardOffer> options;

        public IReadOnlyList<TileRewardOffer> Options => options;

        /// <summary>The offer the player chose, or null until then.</summary>
        public TileRewardOffer PickedOffer { get; private set; }

        public override string Title => "Choose a Tile";

        public TileChoiceReward(List<TileRewardOffer> options, Sprite icon) : base(icon)
        {
            this.options = options ?? new List<TileRewardOffer>();
        }

        protected override void OnClaim(RewardClaimContext context)
        {
            if (context.TileChoice == null)
            {
                Debug.LogWarning("TileChoiceReward: no tile choice screen is assigned on the RewardScreen, so this reward can't be collected yet.");
                return;
            }
            if (context.Deck == null)
            {
                Debug.LogWarning("TileChoiceReward: no PlayerDeck found, so there is no deck to add tiles to and this reward can't be collected.");
                return;
            }

            Deck deck = context.Deck;
            DeckScreen deckView = context.DeckView;
            context.TileChoice.Show(options, pick =>
            {
                if (pick == null || pick.Offer == null) return;
                TileRewardOffer offer = pick.Offer;
                PickedOffer = offer;

                // Added at once; the deck counter catches up as each tile flies in from the card.
                if (deck.Add(offer.Tile, offer.Count) && deckView != null) deckView.ShowAdded(offer.Tile, offer.Count, pick.TileOrigin);
                if (offer.HasPlainTiles && deck.Add(offer.PlainTile, offer.PlainCount) && deckView != null)
                {
                    deckView.ShowAdded(offer.PlainTile, offer.PlainCount, pick.PlainOrigin);
                }
                MarkClaimed();
            });
        }
    }
}
