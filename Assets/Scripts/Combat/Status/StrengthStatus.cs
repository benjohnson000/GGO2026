namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="StrengthStatusSO"/>.</summary>
    public class StrengthStatus : StatusEffect
    {
        public override void ModifyOutgoingDamage(Combat combat, DamageInfo damage)
        {
            if (damage.Kind == DamageKind.Attack) damage.Amount += Stacks;
        }
    }
}
