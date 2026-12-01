using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Matching your least common colour deals +X damage": every attack hit from a tile of the colour the deck has
    /// fewest of gets <see cref="Bonus"/> more damage, per tile like Strength. Only colours the deck has count, and a
    /// tie makes every tied colour the least common.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Least Common Colour", fileName = "Least Common Colour")]
    public class LeastCommonColourCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Damage added to each hit from a tile of the least common colour.")]
        [SerializeField] private int bonus = 2;

        public int Bonus => bonus;

        public override Charm CreateCharm() => new LeastCommonColourCharm(this);
    }
}
