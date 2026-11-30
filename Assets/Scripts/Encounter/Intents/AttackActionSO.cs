using UnityEngine;

namespace ggo2026
{
    /// <summary>Deals the entry's amount as damage to the player, once per hit. Each hit flies as its own projectile.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Intent Action/Attack", fileName = "new AttackAction")]
    public class AttackActionSO : IntentActionSO
    {
        public override bool UsesHits => true;

        public override CombatAction CreateAction(Combat combat, Combatant enemy, int amount)
        {
            return new DealDamageAction(enemy, combat.GetOpponent(enemy), Mathf.Max(0, amount));
        }

        public override string Describe(int amount, int hits)
        {
            return hits > 1 ? $"Attack {amount}x{hits}" : $"Attack {amount}";
        }

        public override void DescribeTooltip(EffectDescriber describer, int amount, int hits)
        {
            int live = describer.Combat != null ? describer.Combat.PreviewDamageDealt(describer.Owner, describer.Opponent, amount) : amount;
            string times = hits > 1 ? $" {hits} times" : string.Empty;
            describer.AddLine($"Deal {describer.Number(amount, live)} damage to you{times}.");
        }
    }
}
