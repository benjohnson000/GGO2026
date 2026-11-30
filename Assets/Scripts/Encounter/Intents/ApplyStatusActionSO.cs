using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Adds the entry's amount of stacks of a status to the player or to the enemy itself, e.g. "Apply Poison" or
    /// "Gain Strength". A negative amount removes stacks.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Intent Action/Apply Status", fileName = "new ApplyStatusAction")]
    public class ApplyStatusActionSO : IntentActionSO
    {
        [Header("Status")]
        [Tooltip("The status asset to apply.")]
        [SerializeField] private StatusDataSO status;

        [Tooltip("Opponent is the player; Owner is the enemy itself.")]
        [SerializeField] private TileEffectTarget target = TileEffectTarget.Opponent;

        public override CombatAction CreateAction(Combat combat, Combatant enemy, int amount)
        {
            if (status == null)
            {
                Debug.LogError($"{name}: ApplyStatusActionSO has no status assigned.", this);
                return null;
            }

            Combatant combatant = target == TileEffectTarget.Owner ? enemy : combat.GetOpponent(enemy);
            return new ApplyStatusAction(combatant, status, amount);
        }

        public override string Describe(int amount, int hits)
        {
            string statusName = status != null ? status.DisplayName : "?";
            return target == TileEffectTarget.Owner ? $"Gain {statusName} {amount}" : $"{statusName} {amount}";
        }

        public override string DescribeAmount(int amount, int hits) => Mathf.Abs(amount).ToString();

        public override void DescribeTooltip(EffectDescriber describer, int amount, int hits)
        {
            if (status == null || amount == 0) return;

            string statusName = status.DisplayName;
            int count = Mathf.Abs(amount);
            bool onSelf = target == TileEffectTarget.Owner;
            if (amount > 0) describer.AddLine(onSelf ? $"Gain {count} {statusName}." : $"Apply {count} {statusName} to you.");
            else describer.AddLine(onSelf ? $"Lose {count} {statusName}." : $"Remove {count} {statusName} from you.");

            describer.AddKeyword(status);
        }
    }
}
