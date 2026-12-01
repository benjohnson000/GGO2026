using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Intangible: each hit costs its owner at most 1 health, after block. Never wears off with time; each hit that costs
    /// health uses 1 stack. Dread's kill is not a hit, so it still kills.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Intangible", fileName = "Intangible")]
    public class IntangibleStatusSO : StatusDataSO
    {
        public override StatusEffect CreateEffect() => new IntangibleStatus();

        protected override string GenerateDescription() =>
            "Each hit costs at most 1 health. Each hit that costs health uses 1 stack.";
    }
}
