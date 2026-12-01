using UnityEngine;

namespace ggo2026
{
    /// <summary>Vulnerable: takes more attack damage. Stacks are turns; loses 1 at the start of its owner's turn.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Vulnerable", fileName = "Vulnerable")]
    public class VulnerableStatusSO : DurationStatusSO
    {
        [Min(0f)]
        [Tooltip("Attack damage taken is multiplied by this (1.5 = 50% more). Rounded down after every multiplier.")]
        [SerializeField] private float damageTakenMultiplier = 1.5f;

        public float DamageTakenMultiplier => damageTakenMultiplier;

        public override StatusEffect CreateEffect() => new VulnerableStatus(this);

        protected override string GenerateDescription() =>
            $"Takes {PercentChangeText(damageTakenMultiplier)} damage from attacks.{DurationText}";
    }
}
