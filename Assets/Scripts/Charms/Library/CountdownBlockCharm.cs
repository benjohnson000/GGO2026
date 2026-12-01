namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="CountdownBlockCharmSO"/>.</summary>
    public class CountdownBlockCharm : Charm
    {
        private readonly CountdownBlockCharmSO settings;

        public CountdownBlockCharm(CountdownBlockCharmSO settings)
        {
            this.settings = settings;
        }

        public override void OnCountdownChanged(Combat combat, CountdownChangedEvent countdownEvent)
        {
            Combatant enemy = countdownEvent.Target;
            if (enemy == Owner || countdownEvent.NewCountdown != 1 || countdownEvent.OldCountdown <= 1) return;
            if (!IsAttack(enemy.Intent)) return;

            Trigger(combat);
            combat.Enqueue(new GainBlockAction(Owner, settings.Block));
        }

        private static bool IsAttack(EnemyIntent intent)
        {
            if (intent == null) return false;
            foreach (IntentActionEntry entry in intent.Actions)
            {
                if (entry != null && entry.Action is AttackActionSO) return true;
            }
            return false;
        }
    }
}
