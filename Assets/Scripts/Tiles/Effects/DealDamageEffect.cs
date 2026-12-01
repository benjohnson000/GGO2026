using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>Deals damage from the tile's owner to the opponent, tagged with the tile's colour (for weaknesses and resistances).</summary>
    [Serializable]
    public class DealDamageEffect : CombatTileEffect
    {
        [Min(0)]
        [SerializeField] private int amount = 3;

        protected override CombatAction CreateAction(TileEffectContext context)
        {
            // Fired by a charm, there is no tile, so the damage has no colour.
            TileColour colour = context.Tile != null ? context.Tile.Colour : TileColour.None;
            return new DealDamageAction(new DamageInfo(context.Owner, context.Opponent, amount, DamageKind.Attack, colour)
            {
                SourceTile = context.Tile,
            });
        }

        public override void Describe(EffectDescriber describer)
        {
            int live = describer.Combat != null
                ? describer.Combat.PreviewDamageDealt(describer.Owner, describer.Opponent, amount, DamageKind.Attack, describer.Colour)
                : amount;
            describer.AddLine($"Deal {describer.Number(amount, live)} damage.");
        }
    }
}
