using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Damage Cap: its owner can't lose more than its starting stacks of health per turn, e.g. "can't take more than 30
    /// damage per turn". The stacks are the health it can still lose this turn: they count down as it loses health
    /// (block doesn't count), stay on at 0 (any further health loss is ignored), and refill when the owner's own turn
    /// starts. For an enemy, that budget covers its own turn (e.g. Thorns) and the player's turn after it. Usually a
    /// starting status (<see cref="CombatantDataSO"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Damage Cap", fileName = "DamageCap")]
    public class DamageCapStatusSO : StatusDataSO
    {
        public override StatusEffect CreateEffect() => new DamageCapStatus();

        protected override string GenerateDescription() =>
            "Can lose at most 1 health per stack this turn; any more is ignored. Refills at the start of each of its turns.";
    }
}
