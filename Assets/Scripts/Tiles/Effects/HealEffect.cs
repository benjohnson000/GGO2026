using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>The tile's owner heals.</summary>
    [Serializable]
    public class HealEffect : CombatTileEffect
    {
        [Min(0)]
        [SerializeField] private int amount = 2;

        protected override CombatAction CreateAction(TileEffectContext context)
        {
            return new HealAction(context.Owner, amount);
        }

        // Healing has no modifiers yet, so the number is always the base one.
        public override void Describe(EffectDescriber describer)
        {
            describer.AddLine($"Heal {amount}.");
        }
    }
}
