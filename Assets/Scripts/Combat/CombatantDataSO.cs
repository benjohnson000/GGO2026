using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>Starting data for a player or enemy. Enemy intents and affixes will be added here or in a subclass later.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Combatant", fileName = "new Combatant")]
    public class CombatantDataSO : ScriptableObject
    {
        [SerializeField] private string displayName;

        [Min(1)]
        [SerializeField] private int maxHealth = 50;

        [Min(1)]
        [Tooltip("Player only: swaps in each turn before the enemy acts. Charms and statuses can change it during a fight.")]
        [SerializeField] private int swapsPerTurn = 4;

        [Tooltip("Applied when the fight begins, in this order, e.g. Interrupt 120 or Damage Cap 30 on an enemy.")]
        [SerializeField] private List<StatusStacks> startingStatuses = new List<StatusStacks>();

        [Tooltip("Portrait sprites for idle, attacking, getting hurt and defeat. Shown by the CombatantView's portrait.")]
        [SerializeField] private CombatantPoses poses = new CombatantPoses();

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public int MaxHealth => maxHealth;
        public int SwapsPerTurn => Mathf.Max(1, swapsPerTurn);
        public IReadOnlyList<StatusStacks> StartingStatuses => startingStatuses;
        public CombatantPoses Poses => poses;

        /// <param name="health">Health carried over from an earlier fight. Negative means full health.</param>
        /// <param name="maxHealthOverride">Max health to use instead of the asset's (e.g. raised by a charm). Below 1 uses the asset's.</param>
        public Combatant CreateCombatant(int health = -1, int maxHealthOverride = -1)
        {
            int max = maxHealthOverride >= 1 ? maxHealthOverride : maxHealth;
            return new Combatant(DisplayName, max, health) { SwapsPerTurn = SwapsPerTurn, StartingStatuses = startingStatuses };
        }
    }
}
