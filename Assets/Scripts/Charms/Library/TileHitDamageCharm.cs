namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="TileHitDamageCharmSO"/>.</summary>
    public class TileHitDamageCharm : Charm
    {
        private readonly TileHitDamageCharmSO settings;

        public TileHitDamageCharm(TileHitDamageCharmSO settings)
        {
            this.settings = settings;
        }

        public override void OnDamageDealt(Combat combat, DamageEvent damageEvent)
        {
            DamageInfo damage = damageEvent.Damage;
            if (damage.SourceTile == null || damage.Source != Owner || damage.Kind != DamageKind.Attack) return;

            Trigger(combat);
            // Tagged with this charm, so it flies from the charm's icon once the tile's hit has landed.
            combat.Enqueue(new DealDamageAction(new DamageInfo(Owner, damage.Target, settings.Damage) { SourceCharm = settings }));
        }
    }
}
