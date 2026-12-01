using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>Removes debuff stacks from the tile's owner, newest debuff first (see <see cref="CleanseAction"/>).</summary>
    [Serializable]
    public class CleanseEffect : CombatTileEffect
    {
        [Tooltip("Debuff stacks to remove, taken from the most recently applied debuff first.")]
        [Min(1)]
        [SerializeField] private int stacks = 1;

        protected override CombatAction CreateAction(TileEffectContext context)
        {
            return stacks > 0 ? new CleanseAction(context.Owner, stacks) : null;
        }

        public override void Describe(EffectDescriber describer)
        {
            describer.AddLine(stacks == 1 ? "Remove 1 debuff stack." : $"Remove {stacks} debuff stacks.");
        }
    }
}
