using UnityEngine;

namespace ggo2026
{
    /// <summary>Metallicize: at the end of its owner's turn, gains block equal to its stacks. Never decays.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Metallicize", fileName = "Metallicize")]
    public class MetallicizeStatusSO : StatusDataSO
    {
        public override StatusEffect CreateEffect() => new MetallicizeStatus();

        protected override string GenerateDescription() => "At the end of its turn, gains 1 block per stack.";
    }
}
