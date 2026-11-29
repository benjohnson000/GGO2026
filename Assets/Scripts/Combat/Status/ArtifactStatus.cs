namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="ArtifactStatusSO"/>. <see cref="Combat"/> removes the used stack.</summary>
    public class ArtifactStatus : StatusEffect
    {
        public override bool NegatesStatus(Combat combat, StatusDataSO status, int stacks)
        {
            return Stacks > 0 && status.IsDebuff;
        }
    }
}
