using UnityEngine;

namespace ggo2026
{
    /// <summary>Frail: gains less block. Stacks are turns; loses 1 at the start of its owner's turn.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Frail", fileName = "Frail")]
    public class FrailStatusSO : DurationStatusSO
    {
        [Min(0f)]
        [Tooltip("Block gained is multiplied by this (0.75 = 25% less), after Dexterity. Rounded down.")]
        [SerializeField] private float blockGainedMultiplier = 0.75f;

        public float BlockGainedMultiplier => blockGainedMultiplier;

        public override StatusEffect CreateEffect() => new FrailStatus(this);

        protected override string GenerateDescription() =>
            $"Gains {PercentChangeText(blockGainedMultiplier)} block.{DurationText}";
    }
}
