namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="BeatOfDeathStatusSO"/>.</summary>
    public class BeatOfDeathStatus : StatusEffect
    {
        // Like per-swap poison, the health bar previews the hit the next swap will deal.
        public override DamageInfo CreateTurnStartDamage()
        {
            // Nobody deals it, so it gets no outgoing modifiers; it is not an attack, so Vulnerable and Thorns ignore it.
            return new DamageInfo(null, Owner, Stacks, DamageKind.Status) { IgnoresBlock = true, SourceStatus = Data };
        }

        public override void OnSwapEnded(Combat combat)
        {
            if (Stacks <= 0) return;
            combat.Enqueue(new DealDamageAction(CreateTurnStartDamage()));
        }
    }
}
