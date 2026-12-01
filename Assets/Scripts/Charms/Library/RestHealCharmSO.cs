using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Resting heals an extra X% of your max health": the Rest event heals <see cref="BonusPercent"/> of max health more,
    /// rounded up (<see cref="CharmDataSO.ModifyRestHeal"/>). No fight behaviour.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Rest Heal", fileName = "Rest Heal")]
    public class RestHealCharmSO : CharmDataSO
    {
        [Range(0f, 1f)]
        [Tooltip("Extra share of max health healed when resting, e.g. 0.1 for 10% more. Rounded up.")]
        [SerializeField] private float bonusPercent = 0.1f;

        public float BonusPercent => bonusPercent;

        public override int ModifyRestHeal(int heal, int maxHealth)
        {
            return heal + Mathf.CeilToInt(maxHealth * bonusPercent);
        }

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"Resting heals an extra {Mathf.RoundToInt(bonusPercent * 100f)}% of your max health.";
        }
    }
}
