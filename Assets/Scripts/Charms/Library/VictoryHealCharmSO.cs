using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "After defeating an enemy, gain X life": when the enemy dies (and the player is still alive), heals the player
    /// <see cref="Heal"/>, up to max health.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Victory Heal", fileName = "Victory Heal")]
    public class VictoryHealCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Health gained when the player defeats an enemy.")]
        [SerializeField] private int heal = 6;

        public int Heal => heal;

        public override Charm CreateCharm() => new VictoryHealCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"After defeating an enemy, gain {heal} health.";
        }
    }
}
