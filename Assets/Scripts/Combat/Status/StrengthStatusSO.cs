using UnityEngine;

namespace ggo2026
{
    /// <summary>Strength: each attack hit its owner deals gets +1 damage per stack, so every damage tile in a match gets it.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Strength", fileName = "Strength")]
    public class StrengthStatusSO : StatusDataSO
    {
        public override StatusEffect CreateEffect() => new StrengthStatus();

        protected override string GenerateDescription() => "Each attack hit deals 1 more damage per stack.";
    }
}
