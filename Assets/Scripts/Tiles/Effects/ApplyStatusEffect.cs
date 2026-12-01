using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>Adds stacks of a status (e.g. poison) to the opponent or to the tile's owner.</summary>
    [Serializable]
    public class ApplyStatusEffect : CombatTileEffect
    {
        [Tooltip("The status asset to apply.")]
        [SerializeField] private StatusDataSO status;

        [Tooltip("Stacks to add. Negative removes stacks.")]
        [SerializeField] private int stacks = 3;

        [SerializeField] private TileEffectTarget target = TileEffectTarget.Opponent;

        protected override CombatAction CreateAction(TileEffectContext context)
        {
            if (status == null)
            {
                // Data is set: only tiles with data have effects. A charm's effect has no tile.
                if (context.Tile != null) Debug.LogError($"{context.Tile.Data.name}: ApplyStatusEffect has no status assigned.", context.Tile.Data);
                else Debug.LogError("A charm's ApplyStatusEffect has no status assigned.");
                return null;
            }

            Combatant combatant = target == TileEffectTarget.Owner ? context.Owner : context.Opponent;
            return new ApplyStatusAction(combatant, status, stacks);
        }

        // Stacks have no modifiers (Artifact cancels an application rather than changing it), so they are shown as set.
        public override void Describe(EffectDescriber describer)
        {
            if (status == null || stacks == 0) return;

            string name = status.DisplayName;
            int count = Mathf.Abs(stacks);
            bool onOwner = target == TileEffectTarget.Owner;
            if (stacks > 0) describer.AddLine(onOwner ? $"Gain {count} {name}." : $"Apply {count} {name}.");
            else describer.AddLine(onOwner ? $"Lose {count} {name}." : $"Remove {count} {name} from the enemy.");

            describer.AddKeyword(status);
        }
    }
}
