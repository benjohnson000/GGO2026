using UnityEngine;

namespace ggo2026
{
    /// <summary>Barricade: its owner keeps their block at the start of their turn.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Barricade", fileName = "Barricade")]
    public class BarricadeStatusSO : StatusDataSO
    {
        public override StatusEffect CreateEffect() => new BarricadeStatus();

        protected override string GenerateDescription() => "Block is not removed at the start of each turn.";
    }
}
