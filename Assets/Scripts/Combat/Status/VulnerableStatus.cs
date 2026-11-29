namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="VulnerableStatusSO"/>.</summary>
    public class VulnerableStatus : DurationStatus
    {
        private readonly VulnerableStatusSO settings;

        public VulnerableStatus(VulnerableStatusSO settings) : base(settings)
        {
            this.settings = settings;
        }

        public override float GetIncomingDamageMultiplier(Combat combat, DamageInfo damage)
        {
            return damage.Kind == DamageKind.Attack ? settings.DamageTakenMultiplier : 1f;
        }
    }
}
