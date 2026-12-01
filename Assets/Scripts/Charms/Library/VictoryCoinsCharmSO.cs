using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "After defeating an enemy, gain X coins": when the enemy dies (and the player is still alive), gains
    /// <see cref="Coins"/> coins, flying from the charm's icon to the counter.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Victory Coins", fileName = "Victory Coins")]
    public class VictoryCoinsCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Coins gained when the player defeats an enemy.")]
        [SerializeField] private int coins = 8;

        [Tooltip("Optional. How the coins fly from the charm's icon to the counter. Empty uses the counter's default.")]
        [SerializeField] private ProjectileStyleSO coinProjectile;

        public int Coins => coins;
        public ProjectileStyleSO CoinProjectile => coinProjectile;

        public override Charm CreateCharm() => new VictoryCoinsCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"After defeating an enemy, gain {coins} coins.";
        }
    }
}
