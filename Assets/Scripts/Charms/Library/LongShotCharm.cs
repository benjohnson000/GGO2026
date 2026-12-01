namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="LongShotCharmSO"/>.</summary>
    public class LongShotCharm : Charm
    {
        private readonly LongShotCharmSO settings;

        // Tiles in the current swap's own matches (cascade 0).
        private int swapTiles;

        public LongShotCharm(LongShotCharmSO settings)
        {
            this.settings = settings;
        }

        public override void OnMatch(Combat combat, MatchEvent matchEvent)
        {
            if (matchEvent.Cascade == 0) swapTiles += matchEvent.Group.Tiles.Count;
        }

        // Runs before the swap's countdown tick, so the bonus cancels it out. Added here rather than at the match so
        // the swap still counts as the turn's last for charms such as Second Wind.
        public override void OnSwapEnded(Combat combat)
        {
            int tiles = swapTiles;
            swapTiles = 0;
            if (tiles < settings.MinTiles) return;

            Trigger(combat);
            combat.Enqueue(new ChangeCountdownAction(combat.GetOpponent(Owner), settings.BonusSwaps));
        }
    }
}
