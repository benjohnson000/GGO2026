using Animancer;
using UnityEngine;
using UnityEngine.Serialization;

namespace ggo2026
{
    /// <summary>
    /// "Every N tiles destroyed, fire an effect from the charm": counts every tile that leaves the board (matched, hit by
    /// an effect or by this charm's own effect) and on every <see cref="TilesPerTrigger"/>th fires <see cref="Effect"/>
    /// as a board effect (<see cref="Charm.FireBoardEffect"/>), e.g. a laser at random tiles. Its projectiles fly from
    /// the charm's icon in the effect's own projectile style, tinted <see cref="ProjectileColour"/>. The icon's counter
    /// shows the tiles left. The count restarts each fight.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Counter Effect", fileName = "Counter Effect")]
    public class CounterEffectCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Tiles destroyed per firing.")]
        [FormerlySerializedAs("tilesPerLaser")]
        [SerializeField] private int tilesPerTrigger = 8;

        [Tooltip("What fires, with its own tuning and Projectile style (empty uses the default for its kind, e.g. the " +
                 "board's laser projectile). It has no tile: lasers, colour bombs, damage, block, statuses and coins work; " +
                 "line clears and explosions fire from just above the board.")]
        [SerializeReference, Polymorphic] private TileEffect effect = new LaserEffect();

        [Tooltip("Tints the effect's projectiles, if their style allows tinting.")]
        [SerializeField] private Color projectileColour = Color.white;

        public int TilesPerTrigger => tilesPerTrigger;

        /// <summary>The effect to fire, or null if none was picked in the inspector.</summary>
        public TileEffect Effect => effect;

        public Color ProjectileColour => projectileColour;

        public override Charm CreateCharm() => new CounterEffectCharm(this);
    }
}
