namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="ThornsStatusSO"/>.</summary>
    public class ThornsStatus : StatusEffect
    {
        public override void OnDamageDealt(Combat combat, DamageEvent damageEvent)
        {
            if (damageEvent.Target != Owner || Stacks <= 0) return;
            // Only attacks, so Thorns never answers poison or another Thorns.
            if (damageEvent.Damage.Kind != DamageKind.Attack || damageEvent.Source == null || damageEvent.Source == Owner) return;
            // A killing blow gets no answer, so a dying enemy can't also take the player down with it.
            if (Owner.Health <= 0) return;

            combat.Enqueue(new DealDamageAction(new DamageInfo(Owner, damageEvent.Source, Stacks, DamageKind.Thorns) { SourceStatus = Data }));
        }
    }
}
