using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>Which pose a <see cref="CombatantView"/> shows on the portrait.</summary>
    public enum CombatantPose
    {
        Idle,
        Attack,
        Hurt,
        Defeated,
    }

    /// <summary>
    /// The portrait sprites for one combatant, one per <see cref="CombatantPose"/>, and how long the brief ones are held.
    /// Presentation only: the combat rules never read it. An empty pose falls back to <see cref="idle"/>.
    /// </summary>
    [Serializable]
    public class CombatantPoses
    {
        [Tooltip("Shown at rest, and in place of any pose left empty. Empty keeps the portrait's own sprite.")]
        [SerializeField] private Sprite idle;

        [Tooltip("Shown when this combatant deals a hit: as a tile's projectile launches, or as an enemy attack is shown.")]
        [SerializeField] private Sprite attack;

        [Tooltip("Shown when a hit costs this combatant health, with the damage flash.")]
        [SerializeField] private Sprite hurt;

        [Tooltip("Shown from this combatant's death on. Never returns to idle.")]
        [SerializeField] private Sprite defeated;

        [Tooltip("Seconds the attack pose is held before returning to idle.")]
        [Min(0f)]
        [SerializeField] private float attackDuration = 0.4f;

        [Tooltip("Seconds the hurt pose is held before returning to idle.")]
        [Min(0f)]
        [SerializeField] private float hurtDuration = 0.4f;

        public float AttackDuration => attackDuration;
        public float HurtDuration => hurtDuration;

        /// <summary>The sprite for <paramref name="pose"/>, else the idle sprite, else null.</summary>
        public Sprite Get(CombatantPose pose)
        {
            Sprite sprite = pose switch
            {
                CombatantPose.Attack => attack,
                CombatantPose.Hurt => hurt,
                CombatantPose.Defeated => defeated,
                _ => idle,
            };
            return sprite != null ? sprite : idle;
        }
    }
}
