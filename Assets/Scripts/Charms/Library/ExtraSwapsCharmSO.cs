using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "+X swaps each turn": the player gets <see cref="ExtraSwaps"/> more swaps in every turn, through
    /// <see cref="CombatListener.ModifySwapsPerTurn"/>, so the turn counter starts higher. Copies add up.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Extra Swaps", fileName = "Extra Swaps")]
    public class ExtraSwapsCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Swaps added to each of your turns.")]
        [SerializeField] private int extraSwaps = 1;

        public int ExtraSwaps => extraSwaps;

        public override Charm CreateCharm() => new ExtraSwapsCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"Get {extraSwaps} more {(extraSwaps == 1 ? "swap" : "swaps")} each turn.";
        }
    }
}
