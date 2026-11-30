using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>One entry of an enemy's random intent pool: an intent (by label) and its weight.</summary>
    [Serializable]
    public class WeightedIntentRef
    {
        [SerializeField] private IntentRef intent = new IntentRef();

        [Min(1)]
        [Tooltip("Relative chance of being picked. Weight 2 is picked twice as often as weight 1.")]
        [SerializeField] private int weight = 1;

        public IntentRef Intent => intent;

        /// <summary>The weight, at least 1 (a new list entry's 0 counts as 1).</summary>
        public int Weight => Mathf.Max(1, weight);
    }
}
