using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "When an enemy attack countdown reaches 1, gain X block": when the enemy's countdown ticks down to 1 while its
    /// intent includes an attack, the player gains <see cref="Block"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Countdown Block", fileName = "Countdown Block")]
    public class CountdownBlockCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Block gained when an attack's countdown reaches 1. Dexterity and Frail apply.")]
        [SerializeField] private int block = 3;

        public int Block => block;

        public override Charm CreateCharm() => new CountdownBlockCharm(this);
    }
}
