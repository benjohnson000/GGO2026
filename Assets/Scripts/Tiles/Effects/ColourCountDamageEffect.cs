using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Deals damage for every tile of this tile's colour on the board when it fires. Matched tiles are destroyed before
    /// effects fire, so the tiles in the same match (and this one) are not counted. Does nothing for colourless tiles or
    /// without a board (e.g. fired by a charm).
    /// </summary>
    [Serializable]
    public class ColourCountDamageEffect : CombatTileEffect
    {
        [Tooltip("Damage per tile of this colour on the board.")]
        [Min(0)]
        [SerializeField] private int damagePerTile = 1;

        protected override CombatAction CreateAction(TileEffectContext context)
        {
            if (context.Board == null || context.Tile == null) return null;

            TileColour colour = context.Tile.Colour;
            if (!TileColourUtils.IsMatchable(colour)) return null;

            int count = 0;
            Board board = context.Board;
            for (int x = 0; x < board.Width; x++)
            {
                for (int y = 0; y < board.Height; y++)
                {
                    Tile other = board.GetTile(new Vector2Int(x, y));
                    if (other != null && other.Colour == colour) count++;
                }
            }

            int amount = count * damagePerTile;
            if (amount <= 0) return null;

            return new DealDamageAction(new DamageInfo(context.Owner, context.Opponent, amount, DamageKind.Attack, colour)
            {
                SourceTile = context.Tile,
            });
        }

        public override void Describe(EffectDescriber describer)
        {
            string colour = TileColourUtils.IsMatchable(describer.Colour) ? describer.Colour.ToString().ToLowerInvariant() : "same-coloured";
            describer.AddLine($"Deal {damagePerTile} damage per other {colour} tile on the board.");
        }
    }
}
