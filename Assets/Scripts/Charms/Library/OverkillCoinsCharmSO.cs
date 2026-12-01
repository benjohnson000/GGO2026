using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Overkill damage becomes coins": once a won fight has fully played out (the victory finale included), gains 1
    /// coin for every <see cref="DamagePerCoin"/> damage the enemy took past 0 health, rounded down
    /// (<see cref="Charm.OnVictory"/>). The coins fly from the charm's icon to the counter.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Overkill Coins", fileName = "Overkill Coins")]
    public class OverkillCoinsCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Overkill damage needed for each coin. Leftover damage is lost.")]
        [SerializeField] private int damagePerCoin = 5;

        [Tooltip("Optional. How the coins fly from the charm's icon to the counter. Empty uses the counter's default.")]
        [SerializeField] private ProjectileStyleSO coinProjectile;

        public int DamagePerCoin => damagePerCoin;
        public ProjectileStyleSO CoinProjectile => coinProjectile;

        public override Charm CreateCharm() => new OverkillCoinsCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body))
            {
                card.Body = damagePerCoin == 1
                    ? "After winning a fight, gain 1 coin for each overkill damage."
                    : $"After winning a fight, gain 1 coin for every {damagePerCoin} overkill damage.";
            }
        }
    }
}
