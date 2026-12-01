using benjohnson;
using UnityEngine;
using UnityEngine.Serialization;

namespace ggo2026
{
    /// <summary>
    /// "Every N tiles destroyed, shoot X arrows": counts every tile that leaves the board (matched, hit by an effect or
    /// by this charm's own arrows) and on every <see cref="TilesPerShot"/>th fires <see cref="Arrows"/> lasers at random
    /// tiles from the charm's icon (<see cref="Charm.FireBoardEffect"/>), destroying them. The icon's counter shows the
    /// tiles left. The count restarts each fight.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Bow", fileName = "Bow")]
    public class BowCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Tiles destroyed per volley.")]
        [FormerlySerializedAs("tilesPerTrigger")]
        [FormerlySerializedAs("tilesPerLaser")]
        [SerializeField] private int tilesPerShot = 12;

        [Min(1)]
        [Tooltip("Arrows per volley, each at a different random tile.")]
        [SerializeField] private int arrows = 2;

        [Tooltip("On: arrows aim at tiles with effects first, so they set off chains. Off: any tile.")]
        [SerializeField] private bool preferTilesWithEffects = true;

        [Tooltip("Optional. How the arrows fly. Empty uses the board's laser projectile.")]
        [SerializeField] private ProjectileStyleSO arrowProjectile;

        [Tooltip("Tints the arrows, if their style allows tinting.")]
        [SerializeField] private Color projectileColour = Color.white;

        private LaserEffect effect;

        public int TilesPerShot => tilesPerShot;
        public int Arrows => arrows;
        public bool PreferTilesWithEffects => preferTilesWithEffects;
        public Color ProjectileColour => projectileColour;

        /// <summary>The volley as a board effect, built from the fields above (rebuilt when they change in the inspector).</summary>
        public LaserEffect Effect => effect ??= new LaserEffect(arrows, preferTilesWithEffects, arrowProjectile);

        public override Charm CreateCharm() => new BowCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (!string.IsNullOrEmpty(card.Body)) return;

            string shots = arrows == 1 ? "an arrow at a random tile" : $"{arrows} arrows at random tiles";
            string aim = preferTilesWithEffects ? ", aiming for tiles with effects first" : "";
            card.Body = $"Every {tilesPerShot} tiles destroyed, shoot {shots}{aim}.";
        }

        private void OnValidate()
        {
            effect = null;
        }
    }
}
