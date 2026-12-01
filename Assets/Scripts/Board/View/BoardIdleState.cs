using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The board accepts input. <see cref="BoardView"/> checks for this state before starting a drag.
    /// While idle it counts towards the swap hint, which is cleared whenever the board leaves this state.
    /// </summary>
    public class BoardIdleState : BaseState<EBoardState>
    {
        private readonly BoardView view;

        public BoardIdleState(EBoardState key, BoardView view) : base(key, view)
        {
            this.view = view;
        }

        // The pointer may have come to rest on a tile while the board was animating.
        public override void Enter()
        {
            view.ClearHint();
            view.UpdateHover();
        }

        public override void Update()
        {
            // An autoplayed swap leaves this state, so there's no hint to tick.
            if (view.UpdateAutoplay()) return;
            view.UpdateHint(Time.deltaTime);
        }

        // Tiles are about to move, so hinted tiles go back to their resting pose first.
        public override void Exit()
        {
            view.ClearHint();
        }
    }
}
