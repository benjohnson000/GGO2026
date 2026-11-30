using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// One move an enemy can telegraph: what it does when it fires at the end of the player's turn. Listed on an
    /// <see cref="EnemyDataSO"/>, whose startup, interrupt and random lists decide when it is shown.
    /// </summary>
    [Serializable]
    public class EnemyIntent
    {
        [Tooltip("Name shown in the tooltip instead of the generated description, e.g. \"Crushing Blow\". The enemy's intent " +
                 "lists pick intents by it, so every intent they use needs a unique label.")]
        [SerializeField] private string label;

        [Tooltip("What the intent does when it fires, in order. Each line is an action asset and its amount.")]
        [SerializeField] private List<IntentActionEntry> actions = new List<IntentActionEntry>();

        /// <summary>The optional name, or empty.</summary>
        public string Label => label;

        public IReadOnlyList<IntentActionEntry> Actions => actions;

        /// <summary>The label, or the actions' descriptions joined, e.g. "Attack 6, Block 4".</summary>
        public string Describe()
        {
            if (!string.IsNullOrEmpty(label)) return label;

            StringBuilder builder = new StringBuilder();
            foreach (IntentActionEntry entry in actions)
            {
                if (entry == null || entry.Action == null) continue;
                if (builder.Length > 0) builder.Append(", ");
                builder.Append(entry.Describe());
            }
            return builder.Length > 0 ? builder.ToString() : "Wait";
        }
    }
}
