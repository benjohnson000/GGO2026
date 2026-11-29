using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The offers a tile choice reward can roll from, shared by any number of enemies. Each offer pairs a reward tile
    /// with plain tiles of one random other colour, so picking a tile doesn't tip the deck towards that colour.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Tile Reward Pool", fileName = "new Tile Reward Pool")]
    public class TileRewardPoolSO : ScriptableObject
    {
        [Tooltip("Possible offers. Each appears at most once per choice.")]
        [SerializeField] private List<TileRewardEntry> entries = new List<TileRewardEntry>();

        [Tooltip("Plain tiles added with an offer, ideally one per colour. One is picked at random, never of the reward tile's colour.")]
        [SerializeField] private List<TileDataSO> plainTiles = new List<TileDataSO>();

        /// <summary>
        /// Up to <paramref name="count"/> offers from different entries, in random order. Empty when the pool has no
        /// valid entries.
        /// </summary>
        public List<TileRewardOffer> Roll(int count, System.Random rng)
        {
            List<TileRewardEntry> candidates = new List<TileRewardEntry>();
            foreach (TileRewardEntry entry in entries)
            {
                if (entry != null && entry.Tile != null) candidates.Add(entry);
            }

            // Partial Fisher-Yates: the first `picks` entries end up a random selection.
            int picks = Mathf.Min(count, candidates.Count);
            List<TileRewardOffer> offers = new List<TileRewardOffer>(picks);
            for (int i = 0; i < picks; i++)
            {
                int j = rng.Next(i, candidates.Count);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
                offers.Add(CreateOffer(candidates[i], rng));
            }
            return offers;
        }

        private TileRewardOffer CreateOffer(TileRewardEntry entry, System.Random rng)
        {
            TileDataSO plain = entry.PlainCount > 0 ? PickPlainTile(entry.Tile.Colour, rng) : null;
            return new TileRewardOffer(entry.Tile, entry.Count, plain, entry.PlainCount);
        }

        /// <summary>A random plain tile whose colour isn't <paramref name="excluded"/>, or null if there is none.</summary>
        private TileDataSO PickPlainTile(TileColour excluded, System.Random rng)
        {
            // One candidate per colour, so a colour listed twice isn't twice as likely.
            List<TileDataSO> candidates = new List<TileDataSO>();
            List<TileColour> seen = new List<TileColour>();
            foreach (TileDataSO tile in plainTiles)
            {
                if (tile == null || !TileColourUtils.IsMatchable(tile.Colour)) continue;
                if (tile.Colour == excluded || seen.Contains(tile.Colour)) continue;
                seen.Add(tile.Colour);
                candidates.Add(tile);
            }

            if (candidates.Count == 0)
            {
                Debug.LogWarning($"{name}: no plain tile of a colour other than {excluded}, so the offer comes without plain tiles.", this);
                return null;
            }
            return candidates[rng.Next(candidates.Count)];
        }
    }
}
