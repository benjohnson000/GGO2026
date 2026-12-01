using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>The player picks up to a number of tiles from their deck to remove.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Events/Purge", fileName = "Purge")]
    public class PurgeEventSO : EventDataSO
    {
        [Tooltip("Most tiles the player can remove.")]
        [Min(1)]
        [SerializeField] private int maxTiles = 3;

        [Tooltip("Deck picker title. {0} is the most tiles that can be removed.")]
        [SerializeField] private string titleFormat = "Remove up to {0} tiles";

        [SerializeField] private string confirmText = "Remove";

        public override bool CanOffer(EventContext context)
        {
            return context.Deck != null && context.Deck.Count > 0 && context.DeckPicker != null;
        }

        public override void Run(EventContext context, Action<bool> onFinished)
        {
            Deck deck = context.Deck;
            if (deck == null || context.DeckPicker == null)
            {
                Debug.LogWarning($"{name}: needs the run's deck and a Deck Picker Screen on the EventPicker.", this);
                onFinished(false);
                return;
            }

            context.DeckPicker.Show(deck, string.Format(titleFormat, maxTiles), maxTiles, null, confirmText, picked =>
            {
                if (picked == null || picked.Count == 0)
                {
                    onFinished(false);
                    return;
                }
                deck.RemoveAt(picked);
                onFinished(true);
            });
        }
    }
}
