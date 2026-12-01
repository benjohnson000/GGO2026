using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Deals damage scaled by the player's coins: <see cref="damagePerStep"/> for every <see cref="coinsPerStep"/> coins,
    /// counted when the effect fires. Tagged with the tile's colour like <see cref="DealDamageEffect"/>. Does nothing
    /// without a purse (e.g. fired by a charm) or when the player has too few coins.
    /// </summary>
    [Serializable]
    public class PaydayEffect : CombatTileEffect
    {
        [Tooltip("Coins needed for each step of damage.")]
        [Min(1)]
        [SerializeField] private int coinsPerStep = 10;

        [Tooltip("Damage dealt per step.")]
        [Min(0)]
        [SerializeField] private int damagePerStep = 1;

        protected override CombatAction CreateAction(TileEffectContext context)
        {
            if (context.Coins == null) return null;

            int amount = context.Coins.Amount / Mathf.Max(1, coinsPerStep) * damagePerStep;
            if (amount <= 0) return null;

            TileColour colour = context.Tile != null ? context.Tile.Colour : TileColour.None;
            return new DealDamageAction(new DamageInfo(context.Owner, context.Opponent, amount, DamageKind.Attack, colour)
            {
                SourceTile = context.Tile,
            });
        }

        // The describer has no purse, so this shows the rate rather than a live total.
        public override void Describe(EffectDescriber describer)
        {
            string coins = coinsPerStep == 1 ? "coin" : $"{coinsPerStep} coins";
            describer.AddLine($"Deal {damagePerStep} damage per {coins} you have.");
        }
    }
}
