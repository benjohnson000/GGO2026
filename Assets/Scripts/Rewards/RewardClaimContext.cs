using UnityEngine;

namespace ggo2026
{
    /// <summary>What a <see cref="Reward"/> may need when it is claimed. Any of the references may be null.</summary>
    public class RewardClaimContext
    {
        /// <summary>The run's coin counter (and purse).</summary>
        public CoinsView Coins { get; }

        /// <summary>The run's deck, which tile rewards add to.</summary>
        public Deck Deck { get; }

        /// <summary>The deck menu and counter, which shows added tiles flying in.</summary>
        public DeckScreen DeckView { get; }

        /// <summary>The screen that lets the player pick one tile bundle of several. Null if none is assigned.</summary>
        public ITileChoicePresenter TileChoice { get; }

        /// <summary>World position of the claimed row, e.g. where coins fly from.</summary>
        public Vector3 Origin { get; }

        public RewardClaimContext(CoinsView coins, Deck deck, DeckScreen deckView, ITileChoicePresenter tileChoice, Vector3 origin)
        {
            Coins = coins;
            Deck = deck;
            DeckView = deckView;
            TileChoice = tileChoice;
            Origin = origin;
        }
    }
}
