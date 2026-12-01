using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Each cascade after the first deals X damage": in each swap, every cascade from the second on
    /// (<see cref="MatchEvent.Cascade"/> 2 and up) deals <see cref="Damage"/> to the enemy once, however many matches
    /// it has, as an attack flying from the charm's icon.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Momentum", fileName = "Momentum")]
    public class MomentumCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Damage dealt for each cascade after the first. An attack, so Strength and other modifiers apply.")]
        [SerializeField] private int damage = 1;

        [Tooltip("Optional. Flown from the charm's icon to the enemy. Empty uses the encounter's default projectile.")]
        [SerializeField] private ProjectileStyleSO projectile;

        [Tooltip("Tints the projectile, if its style allows tinting.")]
        [SerializeField] private Color projectileColour = Color.white;

        [Min(0f)]
        [Tooltip("Minimum seconds between shots, so a long chain's hits fly one after another.")]
        [SerializeField] private float shotInterval = 0.1f;

        public int Damage => damage;

        public override ProjectileStyleSO HitProjectile => projectile;
        public override Color HitProjectileColour => projectileColour;
        public override float HitInterval => shotInterval;

        public override Charm CreateCharm() => new MomentumCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"Each cascade after the first in a swap deals {damage} damage.";
        }
    }
}
