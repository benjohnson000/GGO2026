namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="VictoryCoinsCharmSO"/>.</summary>
    public class VictoryCoinsCharm : Charm
    {
        private readonly VictoryCoinsCharmSO settings;

        public VictoryCoinsCharm(VictoryCoinsCharmSO settings)
        {
            this.settings = settings;
        }

        // Death fires once per combatant (later overkill hits trigger nothing), so this pays once per fight.
        public override void OnCombatantDied(Combat combat, CombatantDiedEvent diedEvent)
        {
            if (diedEvent.Target != combat.GetOpponent(Owner) || Owner.IsDead) return;

            Trigger(combat);
            GainCoins(combat, settings.Coins, settings.CoinProjectile);
        }
    }
}
