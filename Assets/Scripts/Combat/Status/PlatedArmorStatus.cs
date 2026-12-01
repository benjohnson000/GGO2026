namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="PlatedArmorStatusSO"/>.</summary>
    public class PlatedArmorStatus : StatusEffect
    {
        private readonly PlatedArmorStatusSO settings;

        public PlatedArmorStatus(PlatedArmorStatusSO settings)
        {
            this.settings = settings;
        }

        public override void OnTurnEnded(Combat combat, Combatant combatant)
        {
            if (combatant != Owner || Stacks <= 0) return;

            // Like Slay the Spire, Dexterity and Frail don't change it.
            combat.Enqueue(new GainBlockAction(Owner, Stacks, ignoresModifiers: true));
        }

        public override void OnDamageDealt(Combat combat, DamageEvent damageEvent)
        {
            if (damageEvent.Target != Owner || Stacks <= 0) return;
            // Only attack damage that got through block wears the plating down.
            if (damageEvent.Damage.Kind != DamageKind.Attack || damageEvent.HealthLost <= 0) return;

            combat.Enqueue(new ApplyStatusAction(Owner, Data, -settings.StacksLostPerUnblockedHit));
        }
    }
}
