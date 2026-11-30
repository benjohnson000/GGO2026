using benjohnson;

namespace ggo2026
{
    /// <summary>The board accepts input. <see cref="BoardView"/> checks for this state before starting a drag.</summary>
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
            view.UpdateHover();
        }

        public override void Update() { }

        public override void Exit() { }
    }
}
