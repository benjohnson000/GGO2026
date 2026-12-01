using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "At the end of your turn, deal X damage": when the player's turn ends (after the last swap or End Turn), deals
    /// <see cref="Damage"/> to the enemy as an attack, flying from the charm's icon.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Spark Plug", fileName = "Spark Plug")]
    public class SparkPlugCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Damage dealt at the end of each of your turns. An attack, so Strength and other modifiers apply.")]
        [SerializeField] private int damage = 2;

        [Tooltip("Optional. Flown from the charm's icon to the enemy. Empty uses the encounter's default projectile.")]
        [SerializeField] private ProjectileStyleSO projectile;

        [Tooltip("Tints the projectile, if its style allows tinting.")]
        [SerializeField] private Color projectileColour = Color.white;

        public int Damage => damage;

        public override ProjectileStyleSO HitProjectile => projectile;
        public override Color HitProjectileColour => projectileColour;

        public override Charm CreateCharm() => new SparkPlugCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"At the end of your turn, deal {damage} damage.";
        }
    }
}
