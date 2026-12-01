namespace ggo2026
{
    /// <summary>
    /// Run data a charm may read, such as the deck for "your least common colour". Charms must not change it from a
    /// fight; the fight changes through <see cref="Combat"/>. Either part can be null when its owner isn't loaded (e.g.
    /// testing the Game scene without the UI scene).
    /// </summary>
    public class CharmContext
    {
        /// <summary>The run's deck, or null.</summary>
        public Deck Deck { get; }

        /// <summary>The run's coins, or null.</summary>
        public CoinPurse Coins { get; }

        public CharmContext(Deck deck, CoinPurse coins)
        {
            Deck = deck;
            Coins = coins;
        }
    }
}
