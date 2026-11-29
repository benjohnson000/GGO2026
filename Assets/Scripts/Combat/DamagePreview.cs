using System;
using System.Collections.Generic;

namespace ggo2026
{
    /// <summary>
    /// The health a combatant is set to lose to its statuses when its next turn starts, after modifiers and any block
    /// it keeps, plus any health threshold a status will kill it at (Dread). A snapshot: see <see cref="Combat.PreviewDamage"/>.
    /// </summary>
    public class DamagePreview
    {
        /// <summary>One entry per status that will cost health, in the order they will hit.</summary>
        public IReadOnlyList<PreviewedDamage> Hits { get; }

        /// <summary>The combatant dies if its health is at or below this when the status checks (0 = none). See <see cref="StatusEffect.KillThreshold"/>.</summary>
        public int KillThreshold { get; }

        /// <summary>The status with the highest <see cref="KillThreshold"/>, or null.</summary>
        public StatusDataSO KillStatus { get; }

        internal static readonly DamagePreview None = new DamagePreview(Array.Empty<PreviewedDamage>());

        internal DamagePreview(IReadOnlyList<PreviewedDamage> hits, int killThreshold = 0, StatusDataSO killStatus = null)
        {
            Hits = hits;
            KillThreshold = killThreshold;
            KillStatus = killStatus;
        }
    }
}
