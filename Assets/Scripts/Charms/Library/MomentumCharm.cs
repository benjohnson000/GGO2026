namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="MomentumCharmSO"/>.</summary>
    public class MomentumCharm : Charm
    {
        // Cascade 0 is the swap's own matches and 1 the first cascade, so payouts start at 2.
        private const int FirstPayingCascade = 2;

        private readonly MomentumCharmSO settings;

        // The highest cascade already paid for in this swap, so a cascade with several matches pays once.
        private int lastPaidCascade;

        public MomentumCharm(MomentumCharmSO settings)
        {
            this.settings = settings;
        }

        public override void OnMatch(Combat combat, MatchEvent matchEvent)
        {
            int cascade = matchEvent.Cascade;
            // A new swap's matches start back at 0.
            if (cascade == 0) lastPaidCascade = 0;
            if (cascade < FirstPayingCascade || cascade <= lastPaidCascade) return;

            lastPaidCascade = cascade;
            Trigger(combat);
            // Tagged with this charm, so it flies from the charm's icon.
            combat.Enqueue(new DealDamageAction(new DamageInfo(Owner, combat.GetOpponent(Owner), settings.Damage) { SourceCharm = settings }));
        }

        public override void OnSwapEnded(Combat combat)
        {
            lastPaidCascade = 0;
        }
    }
}
