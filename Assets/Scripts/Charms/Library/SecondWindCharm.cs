namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="SecondWindCharmSO"/>.</summary>
    public class SecondWindCharm : Charm
    {
        private readonly SecondWindCharmSO settings;
        private bool flashedThisSwap;

        public SecondWindCharm(SecondWindCharmSO settings)
        {
            this.settings = settings;
        }

        // The countdown is the swaps left including the one being made; it ticks only after the swap has resolved
        // (Encounter.AdvanceSwap), so it reads 1 throughout the last swap and its cascades.
        private bool IsLastSwap(Combat combat) => combat.GetOpponent(Owner).IntentCountdown == 1;

        private static bool IsTileAttack(DamageInfo damage) => damage.SourceTile != null && damage.Kind == DamageKind.Attack;

        public override float GetOutgoingDamageMultiplier(Combat combat, DamageInfo damage)
        {
            return IsTileAttack(damage) && IsLastSwap(combat) ? settings.Multiplier : 1f;
        }

        // The multiplier can't flash, so flash after the first boosted hit of the swap.
        public override void OnDamageDealt(Combat combat, DamageEvent damageEvent)
        {
            if (flashedThisSwap || damageEvent.Source != Owner || !IsTileAttack(damageEvent.Damage) || !IsLastSwap(combat)) return;

            flashedThisSwap = true;
            Trigger(combat);
        }

        public override void OnSwapEnded(Combat combat)
        {
            flashedThisSwap = false;
        }
    }
}
