namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="DreadStatusSO"/>.</summary>
    public class DreadStatus : StatusEffect
    {
        public override int KillThreshold => Stacks;

        public override void OnTurnEnded(Combat combat, Combatant combatant)
        {
            if (combatant != Owner || Stacks <= 0 || Owner.Health <= 0 || Stacks < Owner.Health) return;

            // A hit for all remaining health rather than a bare kill, so the health bar and hurt pose play as usual.
            combat.Enqueue(new DealDamageAction(new DamageInfo(null, Owner, Owner.Health, DamageKind.Dread) { IgnoresBlock = true, SourceStatus = Data }));
        }
    }
}
