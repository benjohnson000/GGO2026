using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Your board is X columns wider" (or "X rows taller"): every fight's board is built <see cref="Extra"/> bigger along
    /// <see cref="Axis"/> (<see cref="CharmDataSO.ModifyBoardSize"/>). Copies add up. No fight behaviour.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Board Size", fileName = "Board Size")]
    public class BoardSizeCharmSO : CharmDataSO
    {
        public enum BoardAxis
        {
            Width,
            Height,
        }

        [Tooltip("Which side of the board grows: Width adds columns, Height adds rows.")]
        [SerializeField] private BoardAxis axis = BoardAxis.Width;

        [Min(1)]
        [Tooltip("Columns or rows added.")]
        [SerializeField] private int extra = 1;

        public BoardAxis Axis => axis;
        public int Extra => extra;

        public override Vector2Int ModifyBoardSize(Vector2Int size)
        {
            if (axis == BoardAxis.Width) size.x += extra;
            else size.y += extra;
            return size;
        }

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (!string.IsNullOrEmpty(card.Body)) return;

            string lines = axis == BoardAxis.Width
                ? (extra == 1 ? "1 column wider" : $"{extra} columns wider")
                : (extra == 1 ? "1 row taller" : $"{extra} rows taller");
            card.Body = $"Your board is {lines}.";
        }
    }
}
