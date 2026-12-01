namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="BarricadeStatusSO"/>.</summary>
    public class BarricadeStatus : StatusEffect
    {
        public override int ModifyBlockLost(Combat combat, int amount) => Stacks > 0 ? 0 : amount;
    }
}
