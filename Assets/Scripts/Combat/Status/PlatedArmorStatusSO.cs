using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Plated Armor: at the end of its owner's turn, gains block equal to its stacks. Loses stacks each time an attack
    /// hit gets through its owner's block.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Plated Armor", fileName = "Plated Armor")]
    public class PlatedArmorStatusSO : StatusDataSO
    {
        [Min(1)]
        [Tooltip("Stacks lost each time an attack hit deals health damage to the owner.")]
        [SerializeField] private int stacksLostPerUnblockedHit = 1;

        public int StacksLostPerUnblockedHit => stacksLostPerUnblockedHit;

        public override StatusEffect CreateEffect() => new PlatedArmorStatus(this);

        protected override string GenerateDescription() =>
            $"At the end of its turn, gains 1 block per stack. Loses {StacksText(stacksLostPerUnblockedHit)} each time an attack gets through its block.";
    }
}
