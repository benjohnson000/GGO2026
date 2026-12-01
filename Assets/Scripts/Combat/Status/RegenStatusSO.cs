using UnityEngine;

namespace ggo2026
{
    /// <summary>Regen: at the start of its owner's turn, heals health equal to its stacks, then loses some stacks.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Regen", fileName = "Regen")]
    public class RegenStatusSO : StatusDataSO
    {
        [Min(1)]
        [Tooltip("Stacks lost after each heal.")]
        [SerializeField] private int stacksLostPerTick = 1;

        public int StacksLostPerTick => stacksLostPerTick;

        public override StatusEffect CreateEffect() => new RegenStatus(this);

        protected override string GenerateDescription() =>
            $"At the start of its turn, heals 1 health per stack, then loses {StacksText(stacksLostPerTick)}.";
    }
}
