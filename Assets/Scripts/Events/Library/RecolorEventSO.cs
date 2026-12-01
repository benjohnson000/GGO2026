using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The player picks a colour, then up to a number of tiles from their deck to turn that colour. Backing out of the
    /// tile picker returns to the colour choice; backing out of that returns to the events.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Events/Recolor", fileName = "Recolor")]
    public class RecolorEventSO : EventDataSO
    {
        [Tooltip("Most tiles the player can recolour.")]
        [Min(1)]
        [SerializeField] private int maxTiles = 5;

        [SerializeField] private string colourTitle = "Choose a colour";

        [Tooltip("Deck picker title. {0} is the most tiles, {1} the colour.")]
        [SerializeField] private string tilesTitleFormat = "Recolour up to {0} tiles to {1}";

        [SerializeField] private string confirmText = "Recolour";

        public override bool CanOffer(EventContext context)
        {
            if (context.Deck == null || context.DeckPicker == null || context.ColourPicker == null) return false;
            foreach (TileDataSO tile in context.Deck.Tiles)
            {
                if (CanRecolour(tile)) return true;
            }
            return false;
        }

        public override void Run(EventContext context, Action<bool> onFinished)
        {
            if (context.Deck == null || context.DeckPicker == null || context.ColourPicker == null)
            {
                Debug.LogWarning($"{name}: needs the run's deck, and a Deck Picker Screen and Colour Picker Screen on the EventPicker.", this);
                onFinished(false);
                return;
            }
            PickColour(context, onFinished);
        }

        private void PickColour(EventContext context, Action<bool> onFinished)
        {
            context.ColourPicker.Show(colourTitle, colour =>
            {
                if (!colour.HasValue)
                {
                    onFinished(false);
                    return;
                }
                PickTiles(context, colour.Value, onFinished);
            });
        }

        private void PickTiles(EventContext context, TileColour colour, Action<bool> onFinished)
        {
            Deck deck = context.Deck;
            string title = string.Format(tilesTitleFormat, maxTiles, colour);

            // Tiles already that colour are left out: recolouring them would waste a pick.
            context.DeckPicker.Show(deck, title, maxTiles, tile => CanRecolour(tile) && tile.Colour != colour, confirmText, picked =>
            {
                if (picked == null || picked.Count == 0)
                {
                    PickColour(context, onFinished);
                    return;
                }

                foreach (int index in picked)
                {
                    if (index < 0 || index >= deck.Count) continue;
                    deck.Replace(index, deck.Tiles[index].CreateRecoloured(colour));
                }
                onFinished(true);
            });
        }

        /// <summary>Only coloured tiles can change colour; colourless ones (e.g. colour bombs) stay colourless.</summary>
        private static bool CanRecolour(TileDataSO tile)
        {
            return tile != null && TileColourUtils.IsMatchable(tile.Colour);
        }
    }
}
