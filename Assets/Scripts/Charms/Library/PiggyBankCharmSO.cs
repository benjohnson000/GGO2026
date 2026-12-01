using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Every N tiles destroyed, gain X coins": counts every tile that leaves the board (matched or hit by an effect) and
    /// on every <see cref="TilesPerPayout"/>th gains <see cref="Coins"/> coins, flying from the charm's icon. The icon's
    /// counter shows the tiles left. The count restarts each fight.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Piggy Bank", fileName = "Piggy Bank")]
    public class PiggyBankCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Tiles destroyed per payout.")]
        [SerializeField] private int tilesPerPayout = 10;

        [Min(1)]
        [Tooltip("Coins gained per payout.")]
        [SerializeField] private int coins = 1;

        [Tooltip("Optional. How the coins fly from the charm's icon to the counter. Empty uses the counter's default.")]
        [SerializeField] private ProjectileStyleSO coinProjectile;

        public int TilesPerPayout => tilesPerPayout;
        public int Coins => coins;
        public ProjectileStyleSO CoinProjectile => coinProjectile;

        public override Charm CreateCharm() => new PiggyBankCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (!string.IsNullOrEmpty(card.Body)) return;

            string gain = coins == 1 ? "1 coin" : $"{coins} coins";
            card.Body = $"Every {tilesPerPayout} tiles destroyed, gain {gain}.";
        }
    }
}
