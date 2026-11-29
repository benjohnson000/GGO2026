using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The tiles a run starts with. <see cref="PlayerDeck"/> copies it into the run's <see cref="Deck"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Starting Deck", fileName = "new StartingDeck")]
    public class StartingDeckSO : ScriptableObject
    {
        [SerializeField] private List<DeckEntry> entries = new List<DeckEntry>();

        /// <summary>Adds every copy listed in this asset to <paramref name="deck"/>. Invalid tiles are logged and skipped.</summary>
        public void AddTo(Deck deck)
        {
            if (deck == null) return;

            foreach (DeckEntry entry in entries)
            {
                if (entry == null || entry.TileData == null) continue;
                deck.Add(entry.TileData, entry.Count);
            }
        }
    }
}
