using System.Collections.Generic;
using Animancer;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// A list of rewards not tied to one enemy, e.g. the tile choice every win gives. Assigned to
    /// <see cref="EncounterView"/>'s Global Rewards, which adds them after the enemy's own rewards.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Reward List", fileName = "new Reward List")]
    public class RewardListSO : ScriptableObject
    {
        [Tooltip("Shown on the reward screen after every win, in this order.")]
        [SerializeReference, Polymorphic] private List<RewardSource> rewards = new List<RewardSource>();

        public IReadOnlyList<RewardSource> Rewards => rewards;

        /// <summary>Rolls each reward for one win into <paramref name="into"/>. Sources that offer nothing are left out.</summary>
        public void CreateRewards(System.Random rng, List<Reward> into)
        {
            RewardSource.CreateAll(rewards, rng, into);
        }
    }
}
