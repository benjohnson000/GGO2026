using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="TurnEndEffectCharmSO"/>.</summary>
    public class TurnEndEffectCharm : Charm
    {
        private readonly TurnEndEffectCharmSO settings;

        public TurnEndEffectCharm(TurnEndEffectCharmSO settings)
        {
            this.settings = settings;
            if (!HasEffects()) Debug.LogError($"{settings.name}: Turn End Effect charm has no effects picked, so it does nothing.", settings);
        }

        public override void OnTurnEnded(Combat combat, Combatant combatant)
        {
            if (combatant != Owner || !HasEffects()) return;

            Trigger(combat);
            foreach (TileEffect effect in settings.Effects)
            {
                if (effect == null) continue;

                if (effect is CombatTileEffect combatEffect)
                {
                    CombatAction action = combatEffect.CreateCharmAction(combat, settings);
                    if (action != null) combat.Enqueue(action);
                }
                else
                {
                    // Board effects need the board, which only takes requests while a swap resolves.
                    FireBoardEffect(combat, effect, settings.ProjectileColour);
                }
            }
        }

        private bool HasEffects()
        {
            IReadOnlyList<TileEffect> effects = settings.Effects;
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] != null) return true;
            }
            return false;
        }
    }
}
