using System;
using System.Collections.Generic;
using Animancer;

namespace ggo2026
{
    /// <summary>
    /// Authoring data for one reward, listed on an <see cref="EnemyDataSO"/> with <c>[SerializeReference]</c> like
    /// intent actions. Instances are shared by every fight against that enemy, so keep only tuning values in fields
    /// and roll anything random in <see cref="Create"/>. Subclasses need <c>[Serializable]</c> and a parameterless
    /// constructor; they then appear in the inspector's type picker.
    /// </summary>
    [Serializable]
    public abstract class RewardSource : IPolymorphic
    {
        /// <summary>A new reward for one win, or null to give nothing (e.g. nothing to offer).</summary>
        public abstract Reward Create(System.Random rng);

        /// <summary>Rolls each of <paramref name="sources"/> in order into <paramref name="into"/>, leaving out null sources and those that offer nothing.</summary>
        public static void CreateAll(IReadOnlyList<RewardSource> sources, System.Random rng, List<Reward> into)
        {
            if (sources == null) return;
            foreach (RewardSource source in sources)
            {
                Reward reward = source?.Create(rng);
                if (reward != null) into.Add(reward);
            }
        }
    }
}
