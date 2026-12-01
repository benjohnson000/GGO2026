using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "A swap that matches X+ tiles gives +1 swap this turn": counts the tiles in the swap's own matches
    /// (<see cref="MatchEvent.Cascade"/> 0; cascades and tiles destroyed by effects don't count). If they reach
    /// <see cref="MinTiles"/>, adds <see cref="BonusSwaps"/> to the swaps left once the swap has resolved, so that swap
    /// doesn't use one up.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Long Shot", fileName = "Long Shot")]
    public class LongShotCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Tiles the swap's own matches must clear (cascades don't count).")]
        [SerializeField] private int minTiles = 6;

        [Min(1)]
        [Tooltip("Swaps added to this turn when it triggers.")]
        [SerializeField] private int bonusSwaps = 1;

        public int MinTiles => minTiles;
        public int BonusSwaps => bonusSwaps;

        public override Charm CreateCharm() => new LongShotCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (!string.IsNullOrEmpty(card.Body)) return;

            string swaps = bonusSwaps == 1 ? "1 swap" : $"{bonusSwaps} swaps";
            card.Body = $"If a swap's own matches clear {minTiles} or more tiles, gain {swaps} this turn. Cascades don't count.";
        }
    }
}
