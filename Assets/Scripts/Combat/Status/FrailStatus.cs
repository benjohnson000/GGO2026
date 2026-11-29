namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="FrailStatusSO"/>.</summary>
    public class FrailStatus : DurationStatus
    {
        private readonly FrailStatusSO settings;

        public FrailStatus(FrailStatusSO settings) : base(settings)
        {
            this.settings = settings;
        }

        public override float GetBlockGainedMultiplier(Combat combat, int amount) => settings.BlockGainedMultiplier;
    }
}
