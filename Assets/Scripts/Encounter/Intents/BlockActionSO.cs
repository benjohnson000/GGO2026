using UnityEngine;

namespace ggo2026
{
    /// <summary>The enemy gains the entry's amount of block. It lasts until the start of the enemy's next turn.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Intent Action/Block", fileName = "new BlockAction")]
    public class BlockActionSO : IntentActionSO
    {
        public override CombatAction CreateAction(Combat combat, Combatant enemy, IntentActionEntry entry)
        {
            return new GainBlockAction(enemy, Mathf.Max(0, entry.Amount));
        }

        public override string Describe(IntentActionEntry entry) => $"Block {entry.Amount}";

        public override void DescribeTooltip(EffectDescriber describer, IntentActionEntry entry)
        {
            int amount = entry.Amount;
            int live = describer.Combat != null ? describer.Combat.PreviewBlockGained(describer.Owner, amount) : amount;
            describer.AddLine($"Gain {describer.Number(amount, live)} Block.");
        }
    }
}
