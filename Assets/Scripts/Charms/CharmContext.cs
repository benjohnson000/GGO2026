namespace ggo2026
{
    /// <summary>
    /// Run data a charm may read, such as the deck for "your least common colour". Charms must not change it from a
    /// fight; the fight changes through <see cref="Combat"/>. Outside fights, <see cref="CharmDataSO.OnGained"/> and
    /// <see cref="CharmDataSO.OnLost"/> may change it (e.g. the purse's debt limit, max health). Any part can be null
    /// when its owner isn't loaded (e.g. testing the Game scene without the UI scene).
    /// </summary>
    public class CharmContext
    {
        /// <summary>The run's deck, or null.</summary>
        public Deck Deck { get; }

        /// <summary>The run's coins, or null.</summary>
        public CoinPurse Coins { get; }

        /// <summary>The player's health between fights, or null.</summary>
        public PlayerHealth Health { get; }

        /// <summary>
        /// The run's charms, or null. For run-wide charm state such as uses left (<see cref="PlayerCharms.GetUsesLeft"/>),
        /// which a charm may spend during a fight.
        /// </summary>
        public PlayerCharms Charms { get; }

        public CharmContext(Deck deck, CoinPurse coins, PlayerHealth health = null, PlayerCharms charms = null)
        {
            Deck = deck;
            Coins = coins;
            Health = health;
            Charms = charms;
        }
    }
}
