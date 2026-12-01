namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="TurnStartMaxHealthCharmSO"/>.</summary>
    public class TurnStartMaxHealthCharm : Charm
    {
        private readonly TurnStartMaxHealthCharmSO settings;

        // Only used without a PlayerCharms (testing the Game scene alone): the uses then last one fight.
        private int localUses;

        public TurnStartMaxHealthCharm(TurnStartMaxHealthCharmSO settings)
        {
            this.settings = settings;
            localUses = settings.Uses;
        }

        private PlayerCharms RunCharms => Context?.Charms;

        private int UsesLeft => RunCharms != null ? RunCharms.GetUsesLeft(settings, settings.Uses) : localUses;

        // The fight's start isn't a turn start, but it begins the player's first turn, so that counts too.
        public override void OnFightStarted(Combat combat)
        {
            SetCounter(combat, UsesLeft);
            TryFire(combat);
        }

        public override void OnTurnStarted(Combat combat, Combatant combatant)
        {
            if (combatant == Owner) TryFire(combat);
        }

        private void TryFire(Combat combat)
        {
            if (RunCharms != null)
            {
                if (!RunCharms.SpendUse(settings, settings.Uses)) return;
            }
            else
            {
                if (localUses <= 0) return;
                localUses--;
            }

            Trigger(combat);
            combat.Enqueue(new GainMaxHealthAction(Owner, settings.MaxHealth));
            SetCounter(combat, UsesLeft);
        }
    }
}
