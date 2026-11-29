using UnityEngine;

namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="RitualStatusSO"/>.</summary>
    public class RitualStatus : StatusEffect
    {
        private readonly RitualStatusSO settings;

        public RitualStatus(RitualStatusSO settings)
        {
            this.settings = settings;
        }

        public override void OnTurnStarted(Combat combat, Combatant combatant)
        {
            if (combatant != Owner || Stacks <= 0) return;
            if (settings.Strength == null)
            {
                Debug.LogError($"{settings.name}: no Strength status assigned.", settings);
                return;
            }

            combat.Enqueue(new ApplyStatusAction(Owner, settings.Strength, Stacks));
        }
    }
}
