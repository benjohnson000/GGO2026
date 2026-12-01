using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Gain X block for each swap you didn't use": when the player's turn ends, gains <see cref="BlockPerSwap"/> block
    /// per swap left unused (the swaps left on the enemy's countdown, so only End Turn leaves any). The block is gained
    /// at the end of the player's turn, so it lasts through the enemy's.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Lazy Shift", fileName = "Lazy Shift")]
    public class LazyShiftCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Block gained for each unused swap when the turn ends.")]
        [SerializeField] private int blockPerSwap = 3;

        public int BlockPerSwap => blockPerSwap;

        public override Charm CreateCharm() => new LazyShiftCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"When you end your turn, gain {blockPerSwap} block for each swap you didn't use.";
        }
    }
}
