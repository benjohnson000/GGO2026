namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="WeakStatusSO"/>.</summary>
    public class WeakStatus : DurationStatus
    {
        private readonly WeakStatusSO settings;

        public WeakStatus(WeakStatusSO settings) : base(settings)
        {
            this.settings = settings;
        }

        public override float GetOutgoingDamageMultiplier(Combat combat, DamageInfo damage)
        {
            return damage.Kind == DamageKind.Attack ? settings.DamageDealtMultiplier : 1f;
        }
    }
}
