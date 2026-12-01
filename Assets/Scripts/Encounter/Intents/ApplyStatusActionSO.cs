using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Adds the entry's amount of stacks of the entry's status to the player or to the enemy itself, e.g. "Apply
    /// Poison" or "Gain Strength". A negative amount removes stacks. The status is set per entry, so one asset per
    /// target serves every status.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Intent Action/Apply Status", fileName = "new ApplyStatusAction")]
    public class ApplyStatusActionSO : IntentActionSO
    {
        [Header("Status")]
        [Tooltip("Opponent is the player; Owner is the enemy itself.")]
        [SerializeField] private TileEffectTarget target = TileEffectTarget.Opponent;

        public override bool UsesStatus => true;

        public override CombatAction CreateAction(Combat combat, Combatant enemy, IntentActionEntry entry)
        {
            StatusDataSO status = entry.Status;
            if (status == null)
            {
                Debug.LogError($"{name}: an intent entry using this Apply Status action has no status assigned.", this);
                return null;
            }

            Combatant combatant = target == TileEffectTarget.Owner ? enemy : combat.GetOpponent(enemy);
            return new ApplyStatusAction(combatant, status, entry.Amount);
        }

        public override string Describe(IntentActionEntry entry)
        {
            string statusName = entry.Status != null ? entry.Status.DisplayName : "?";
            return target == TileEffectTarget.Owner ? $"Gain {statusName} {entry.Amount}" : $"{statusName} {entry.Amount}";
        }

        public override string DescribeAmount(IntentActionEntry entry) => Mathf.Abs(entry.Amount).ToString();

        public override void DescribeTooltip(EffectDescriber describer, IntentActionEntry entry)
        {
            StatusDataSO status = entry.Status;
            int amount = entry.Amount;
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
