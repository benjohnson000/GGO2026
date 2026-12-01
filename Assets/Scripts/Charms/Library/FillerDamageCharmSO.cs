using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Filler tiles deal X damage when matched": each filler tile matched (not one hit by another tile's effect) deals
    /// <see cref="Damage"/> to the enemy, flying from the tile. Rewards thin decks, which draw more fillers.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Filler Damage", fileName = "Filler Damage")]
    public class FillerDamageCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Damage each matched filler tile deals. An attack, so Strength and other modifiers apply.")]
        [SerializeField] private int damage = 1;

        public int Damage => damage;

        public override Charm CreateCharm() => new FillerDamageCharm(this);
    }
}
