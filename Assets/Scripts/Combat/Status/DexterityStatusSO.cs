using UnityEngine;

namespace ggo2026
{
    /// <summary>Dexterity: each block gain of its owner's gets +1 block per stack, so every block tile in a match gets it.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Dexterity", fileName = "Dexterity")]
    public class DexterityStatusSO : StatusDataSO
    {
        public override StatusEffect CreateEffect() => new DexterityStatus();

        protected override string GenerateDescription() => "Gains 1 more block per stack each time it gains block.";
    }
}
