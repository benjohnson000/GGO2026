using UnityEngine;

namespace ggo2026
{
    /// <summary>Weak: deals less attack damage. Stacks are turns; loses 1 at the start of its owner's turn.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Weak", fileName = "Weak")]
    public class WeakStatusSO : DurationStatusSO
    {
        [Min(0f)]
        [Tooltip("Attack damage dealt is multiplied by this (0.75 = 25% less). Rounded down after every multiplier.")]
        [SerializeField] private float damageDealtMultiplier = 0.75f;

        public float DamageDealtMultiplier => damageDealtMultiplier;

        public override StatusEffect CreateEffect() => new WeakStatus(this);

        protected override string GenerateDescription() =>
            $"Attacks deal {PercentChangeText(damageDealtMultiplier)} damage.{DurationText}";
    }
}
