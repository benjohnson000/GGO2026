using System;
using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>A choice of <see cref="choices"/> different tile bundles, rolled from a <see cref="TileRewardPoolSO"/>.</summary>
    [Serializable]
    public class TileChoiceRewardSource : RewardSource
    {
        [Min(1)]
        [Tooltip("How many offers the choice screen shows.")]
        [SerializeField] private int choices = 3;

        [Tooltip("Where the offers are rolled from.")]
        [SerializeField] private TileRewardPoolSO pool;

        [Tooltip("Optional icon for the reward row.")]
        [SerializeField] private Sprite icon;

        public override Reward Create(System.Random rng)
        {
            if (pool == null)
            {
                Debug.LogWarning("TileChoiceRewardSource: no Pool assigned, so no tile choice is offered.");
                return null;
            }

            List<TileRewardOffer> offers = pool.Roll(choices, rng);
            if (offers.Count == 0)
            {
                Debug.LogWarning($"TileChoiceRewardSource: {pool.name} has no entries with a tile, so no tile choice is offered.", pool);
                return null;
            }
            return new TileChoiceReward(offers, icon);
        }
    }
}
