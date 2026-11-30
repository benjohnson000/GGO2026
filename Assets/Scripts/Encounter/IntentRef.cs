using System;
using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Points at another intent of the same enemy by its <see cref="EnemyIntent.Label"/>. The inspector shows a
    /// dropdown of the enemy's labelled intents (IntentRefDrawer). Empty means none.
    /// </summary>
    [Serializable]
    public class IntentRef
    {
        [SerializeField] private string label;

        public string Label => label;
        public bool IsSet => !string.IsNullOrEmpty(label);

        /// <summary>The intent in <paramref name="intents"/> with this label, or null (warning once if it is set but missing).</summary>
        public EnemyIntent Resolve(IReadOnlyList<EnemyIntent> intents, string context)
        {
            if (!IsSet) return null;

            foreach (EnemyIntent intent in intents)
            {
                if (intent != null && intent.Label == label) return intent;
            }
            Debug.LogWarning($"{context}: no intent is labelled \"{label}\".");
            return null;
        }
    }
}
