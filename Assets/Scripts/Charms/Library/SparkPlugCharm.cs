namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="SparkPlugCharmSO"/>.</summary>
    public class SparkPlugCharm : Charm
    {
        private readonly SparkPlugCharmSO settings;

        public SparkPlugCharm(SparkPlugCharmSO settings)
        {
            this.settings = settings;
        }

        public override void OnTurnEnded(Combat combat, Combatant combatant)
        {
            if (combatant != Owner) return;

            Trigger(combat);
            // Tagged with this charm, so it flies from the charm's icon.
            combat.Enqueue(new DealDamageAction(new DamageInfo(Owner, combat.GetOpponent(Owner), settings.Damage) { SourceCharm = settings }));
        }
    }
}
