namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="SlingshotCharmSO"/>.</summary>
    public class SlingshotCharm : Charm
    {
        private readonly SlingshotCharmSO settings;

        // The player's current turn this fight; the fight's start begins turn 1.
        private int turn;

        public SlingshotCharm(SlingshotCharmSO settings)
        {
            this.settings = settings;
        }

        public override void OnFightStarted(Combat combat)
        {
            StartTurn(combat);
        }

        public override void OnTurnStarted(Combat combat, Combatant combatant)
        {
            if (combatant == Owner) StartTurn(combat);
        }

        private void StartTurn(Combat combat)
        {
            turn++;
            int step = turn % settings.TurnsPerShot;
            SetCounter(combat, settings.TurnsPerShot - step);
            if (step != 0) return;

            Trigger(combat);
            // Waits for the next swap's resolve, the only time the board can change.
            FireBoardEffect(combat, settings.Effect, settings.ProjectileColour);
        }
    }
}
