using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// One line of an <see cref="EnemyIntent"/>: which <see cref="IntentActionSO"/> to use and its numbers, e.g.
    /// "Attack 6 x2" or "Apply Status Poison 3". The action asset holds the rules and presentation.
    /// </summary>
    [Serializable]
    public class IntentActionEntry
    {
        [Tooltip("The kind of move, e.g. an Attack or Apply Status asset (Create › GGO2026 › Intent Action).")]
        [SerializeField] private IntentActionSO action;

        [Tooltip("Damage per hit, block gained, or status stacks (negative removes stacks).")]
        [SerializeField] private int amount;

        [Min(1)]
        [Tooltip("Attacks only: how many times the amount hits.")]
        [SerializeField] private int hits = 1;

        [Tooltip("Status actions only: the status asset to apply.")]
        [SerializeField] private StatusDataSO status;

        public IntentActionSO Action => action;
        public int Amount => amount;

        /// <summary>How many times the action runs: the entry's hits for actions that use them, otherwise 1.</summary>
        public int Hits => action != null && action.UsesHits ? Mathf.Max(1, hits) : 1;

        /// <summary>The status for actions that use one (<see cref="IntentActionSO.UsesStatus"/>), otherwise null.</summary>
        public StatusDataSO Status => action != null && action.UsesStatus ? status : null;

        /// <summary>Short text, e.g. "Attack 6x2", or empty without an action.</summary>
        public string Describe() => action != null ? action.Describe(this) : string.Empty;

        /// <summary>The number shown beside the icon, e.g. "6x2".</summary>
        public string DescribeAmount() => action != null ? action.DescribeAmount(this) : string.Empty;

        /// <summary>Adds this entry's tooltip line. Does nothing without an action.</summary>
        public void DescribeTooltip(EffectDescriber describer)
        {
            if (action != null) action.DescribeTooltip(describer, this);
        }
    }
}
