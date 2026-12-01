using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "At the start of your turn, gain X max HP (Y uses)": at the start of each of the player's turns (the fight's
    /// first turn included), while uses are left, raises max health by <see cref="MaxHealth"/> and heals that much
    /// (<see cref="GainMaxHealthAction"/>), spending a use. The <see cref="Uses"/> last the whole run
    /// (<see cref="PlayerCharms.GetUsesLeft"/>); the icon's counter shows those left. The new max carries over between
    /// fights through <see cref="PlayerHealth"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Turn Start Max Health", fileName = "Turn Start Max Health")]
    public class TurnStartMaxHealthCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Max health gained (and healed) each time it fires.")]
        [SerializeField] private int maxHealth = 1;

        [Min(1)]
        [Tooltip("How many times it fires in the whole run.")]
        [SerializeField] private int uses = 10;

        public int MaxHealth => maxHealth;
        public int Uses => uses;

        public override Charm CreateCharm() => new TurnStartMaxHealthCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (!string.IsNullOrEmpty(card.Body)) return;

            // Live uses left once the run has started counting them.
            PlayerCharms charms = PlayerCharms.instance;
            int left = charms != null ? charms.GetUsesLeft(this, uses) : uses;
            card.Body = $"At the start of your turn, gain {maxHealth} max HP. ({left} {(left == 1 ? "use" : "uses")} left.)";
        }
    }
}
