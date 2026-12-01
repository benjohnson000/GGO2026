using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Every time a tile deals direct damage, this charm deals X damage": after each hit a tile's damage effect lands on
    /// the enemy (<see cref="DamageInfo.SourceTile"/>, even if block absorbs it), deals <see cref="Damage"/> more, flown
    /// from the charm's icon once the tile's hit has landed. Its own hits come from no tile, so they never set it off again.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Tile Hit Damage", fileName = "Tile Hit Damage")]
    public class TileHitDamageCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Damage dealt after each tile hit. An attack, so Strength and other modifiers apply.")]
        [SerializeField] private int damage = 1;

        [Tooltip("Optional. Flown from the charm's icon to the enemy for each hit. Empty uses the encounter's default projectile.")]
        [SerializeField] private ProjectileStyleSO projectile;

        [Tooltip("Tints the projectile, if its style allows tinting.")]
        [SerializeField] private Color projectileColour = Color.white;

        [Min(0f)]
        [Tooltip("Minimum seconds between shots. Hits that come faster wait their turn, so they fly one after another.")]
        [SerializeField] private float shotInterval = 0.1f;

        public int Damage => damage;

        public override ProjectileStyleSO HitProjectile => projectile;
        public override Color HitProjectileColour => projectileColour;
        public override float HitInterval => shotInterval;

        public override Charm CreateCharm() => new TileHitDamageCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"Whenever a tile deals damage, deal {damage} more.";
        }
    }
}
