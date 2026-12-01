namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="VictoryHealCharmSO"/>.</summary>
    public class VictoryHealCharm : Charm
    {
        private readonly VictoryHealCharmSO settings;

        public VictoryHealCharm(VictoryHealCharmSO settings)
        {
            this.settings = settings;
        }

        // Death fires once per combatant (later overkill hits trigger nothing), so this heals once per fight.
        public override void OnCombatantDied(Combat combat, CombatantDiedEvent diedEvent)
        {
            if (diedEvent.Target != combat.GetOpponent(Owner) || Owner.IsDead) return;

            Trigger(combat);
            combat.Enqueue(new HealAction(Owner, settings.Heal));
        }
    }
}
