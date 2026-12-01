namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="LazyShiftCharmSO"/>.</summary>
    public class LazyShiftCharm : Charm
    {
        private readonly LazyShiftCharmSO settings;

        public LazyShiftCharm(LazyShiftCharmSO settings)
        {
            this.settings = settings;
        }

        // The countdown still holds the unused swaps here; it drops to 0 just after (see CombatListener.OnTurnEnded).
        public override void OnTurnEnded(Combat combat, Combatant combatant)
        {
            if (combatant != Owner) return;

            int unused = combat.GetOpponent(Owner).IntentCountdown;
            if (unused <= 0) return;

            Trigger(combat);
            combat.Enqueue(new GainBlockAction(Owner, unused * settings.BlockPerSwap));
        }
    }
}
