using UnityEngine;

namespace ggo2026
{
    /// <summary>Deals the entry's amount as damage to the player, once per hit. Each hit flies as its own projectile.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Intent Action/Attack", fileName = "new AttackAction")]
    public class AttackActionSO : IntentActionSO
    {
        public override bool UsesHits => true;

        public override CombatAction CreateAction(Combat combat, Combatant enemy, IntentActionEntry entry)
        {
            return new DealDamageAction(enemy, combat.GetOpponent(enemy), Mathf.Max(0, entry.Amount));
        }

        public override string Describe(IntentActionEntry entry)
        {
            return entry.Hits > 1 ? $"Attack {entry.Amount}x{entry.Hits}" : $"Attack {entry.Amount}";
        }

        public override void DescribeTooltip(EffectDescriber describer, IntentActionEntry entry)
        {
            int amount = entry.Amount;
            int live = describer.Combat != null ? describer.Combat.PreviewDamageDealt(describer.Owner, describer.Opponent, amount) : amount;
            string times = entry.Hits > 1 ? $" {entry.Hits} times" : string.Empty;
            describer.AddLine($"Deal {describer.Number(amount, live)} damage to you{times}.");
        }
    }
}
