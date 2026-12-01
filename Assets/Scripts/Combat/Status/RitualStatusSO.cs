using UnityEngine;

namespace ggo2026
{
    /// <summary>Ritual: at the start of each of its owner's turns, gains Strength equal to its stacks. Never decays.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Ritual", fileName = "Ritual")]
    public class RitualStatusSO : StatusDataSO
    {
        [Tooltip("The Strength status asset to apply.")]
        [SerializeField] private StatusDataSO strength;

        public StatusDataSO Strength => strength;

        public override StatusEffect CreateEffect() => new RitualStatus(this);

        protected override string GenerateDescription() =>
            $"At the start of its turn, gains 1 {(strength != null ? strength.DisplayName : "Strength")} per stack.";
    }
}
