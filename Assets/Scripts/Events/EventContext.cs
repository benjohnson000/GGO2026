using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// What an <see cref="EventDataSO"/> may need when it is offered or run: the run's state (from the UI scene) and the
    /// Events scene's screens. Any reference may be null when its owner isn't loaded or assigned; events check what they use.
    /// </summary>
    public class EventContext
    {
        /// <summary>The run's deck.</summary>
        public Deck Deck { get; set; }

        /// <summary>The deck menu and counter, which shows added tiles flying in.</summary>
        public DeckScreen DeckView { get; set; }

        /// <summary>The coin counter, which owns the run's purse.</summary>
        public CoinsView Coins { get; set; }

        /// <summary>The run's charms.</summary>
        public PlayerCharms Charms { get; set; }

        /// <summary>The player's health between fights.</summary>
        public PlayerHealth Health { get; set; }

        public DeckPickerScreen DeckPicker { get; set; }
        public ColourPickerScreen ColourPicker { get; set; }
        public ShopScreen Shop { get; set; }
        public EventMessageScreen Message { get; set; }

        public System.Random Rng { get; set; }

        /// <summary>World position of the picked event's card, e.g. where things fly from.</summary>
        public Vector3 Origin { get; set; }

        /// <summary>True if the player already holds <paramref name="charm"/>.</summary>
        public bool HasCharm(CharmDataSO charm)
        {
            if (charm == null || Charms == null) return false;
            foreach (CharmDataSO held in Charms.Charms)
            {
                if (held == charm) return true;
            }
            return false;
        }
    }
}
