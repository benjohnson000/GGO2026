namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="DexterityStatusSO"/>.</summary>
    public class DexterityStatus : StatusEffect
    {
        public override int ModifyBlockGained(Combat combat, int amount) => amount + Stacks;
    }
}
