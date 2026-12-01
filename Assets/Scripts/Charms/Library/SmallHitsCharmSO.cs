using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Whenever you take X damage or less, reduce it to 1": a hit that would cost the player between 2 and
    /// <see cref="MaxDamage"/> health (after block) costs 1 instead. Any kind of damage counts (attacks, poison, thorns…).
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Small Hits", fileName = "Small Hits")]
    public class SmallHitsCharmSO : CharmDataSO
    {
        [Min(2)]
        [Tooltip("Hits that would cost this much health or less (after block) cost 1 instead.")]
        [SerializeField] private int maxDamage = 5;

        public int MaxDamage => maxDamage;

        public override Charm CreateCharm() => new SmallHitsCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"Whenever a hit would cost you {maxDamage} health or less, it costs 1 instead.";
        }
    }
}
