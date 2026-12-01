using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Removes the opponent's block, ignoring modifiers. Put it first in a tile's effect list so that tile's own hits
    /// land on health; other tiles in the same match may fire before it.
    /// </summary>
    [Serializable]
    public class ShatterEffect : CombatTileEffect
    {
        [Tooltip("Block to remove. 0 removes all of it.")]
        [Min(0)]
        [SerializeField] private int amount;

        protected override CombatAction CreateAction(TileEffectContext context)
        {
            // Actions resolve right after each effect fires, so this block is up to date.
            if (context.Opponent == null || context.Opponent.Block <= 0) return null;
            return new RemoveBlockAction(context.Opponent, amount);
        }

        public override void Describe(EffectDescriber describer)
        {
            describer.AddLine(amount <= 0 ? "Remove all enemy block." : $"Remove {amount} enemy block.");
        }
    }
}
