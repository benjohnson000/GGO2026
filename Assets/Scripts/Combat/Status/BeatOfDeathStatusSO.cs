using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Beat of Death: a debuff (meant for the player). After every accepted swap, its owner loses health equal to its
    /// stacks, ignoring block. Never decays.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Beat of Death", fileName = "Beat of Death")]
    public class BeatOfDeathStatusSO : StatusDataSO
    {
        public override StatusEffect CreateEffect() => new BeatOfDeathStatus();

        protected override string GenerateDescription() => "After every swap, loses 1 health per stack, ignoring block.";
    }
}
