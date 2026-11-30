using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>The tile's owner gains block.</summary>
    [Serializable]
    public class GainBlockEffect : CombatTileEffect
    {
        [Min(0)]
        [SerializeField] private int amount = 3;

        protected override CombatAction CreateAction(TileEffectContext context)
        {
            return new GainBlockAction(context.Owner, amount);
        }

        public override void Describe(EffectDescriber describer)
        {
            int live = describer.Combat != null ? describer.Combat.PreviewBlockGained(describer.Owner, amount) : amount;
            describer.AddLine($"Gain {describer.Number(amount, live)} Block.");
        }
    }
}
