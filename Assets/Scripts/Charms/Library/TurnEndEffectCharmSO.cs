using System.Collections.Generic;
using Animancer;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "At the end of your turn, …": when the player's turn ends, fires each of <see cref="Effects"/> from the charm, in
    /// order. Combat effects (damage, block, heal, statuses) happen straight away; a hit flies from the charm's icon in
    /// <see cref="HitProjectile"/>. Board effects (lasers, colour bombs, coins…) can't change the board between swaps, so
    /// they fire as a <see cref="Charm.FireBoardEffect"/> when the next swap resolves.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Turn End Effect", fileName = "Turn End Effect")]
    public class TurnEndEffectCharmSO : CharmDataSO
    {
        [Tooltip("Fired in order at the end of each of your turns. Combat effects (Deal Damage, Gain Block, Heal, Apply " +
                 "Status) happen at once; board effects (Laser, Colour Bomb, Gain Coins…) wait for the next swap.")]
        [SerializeReference, Polymorphic] private List<TileEffect> effects = new List<TileEffect> { new DealDamageEffect() };

        [Tooltip("Optional. Flown from the charm's icon to the enemy for each hit. Empty uses the encounter's default projectile.")]
        [SerializeField] private ProjectileStyleSO projectile;

        [Tooltip("Tints the hit projectile and any board effect's projectiles, if their style allows tinting.")]
        [SerializeField] private Color projectileColour = Color.white;

        [Min(0f)]
        [Tooltip("Minimum seconds between hits, so several fly one after another.")]
        [SerializeField] private float shotInterval = 0.1f;

        /// <summary>The effects to fire, in order. Entries with no type picked are null.</summary>
        public IReadOnlyList<TileEffect> Effects => effects;

        public Color ProjectileColour => projectileColour;

        public override ProjectileStyleSO HitProjectile => projectile;
        public override Color HitProjectileColour => projectileColour;
        public override float HitInterval => shotInterval;

        public override Charm CreateCharm() => new TurnEndEffectCharm(this);
    }
}
