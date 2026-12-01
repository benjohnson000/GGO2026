using UnityEngine;

namespace ggo2026
{
    /// <summary>Thorns: each attack hit on its owner deals damage equal to its stacks back to the attacker, even a blocked hit.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Thorns", fileName = "Thorns")]
    public class ThornsStatusSO : StatusDataSO
    {
        [Tooltip("Optional. Flown from the Thorns owner to the attacker once the hit that set it off has landed, tinted with this " +
                 "status's bar colour. Empty uses the EncounterView's default projectile; with neither, the damage shows instantly.")]
        [SerializeField] private ProjectileStyleSO projectile;

        /// <summary>Presentation only: the rules never read it.</summary>
        public ProjectileStyleSO Projectile => projectile;

        public override StatusEffect CreateEffect() => new ThornsStatus();

        protected override string GenerateDescription() =>
            "When hit by an attack, even a blocked one, deals 1 damage per stack back to the attacker.";
    }
}
