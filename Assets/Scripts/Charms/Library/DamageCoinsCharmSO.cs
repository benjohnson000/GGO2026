using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Whenever you take unblocked damage, gain that many coins": after each hit on the player that costs health, gains
    /// coins equal to the health lost (after block and anything that softens it, such as Small Hits). Any damage kind
    /// counts. The coins fly from the charm's icon to the coin counter.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Damage Coins", fileName = "Damage Coins")]
    public class DamageCoinsCharmSO : CharmDataSO
    {
        [Tooltip("Optional. How the coins fly from the charm's icon to the counter. Empty uses the counter's default.")]
        [SerializeField] private ProjectileStyleSO coinProjectile;

        public ProjectileStyleSO CoinProjectile => coinProjectile;

        public override Charm CreateCharm() => new DamageCoinsCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = "Whenever you lose health to a hit, gain that many coins.";
        }
    }
}
