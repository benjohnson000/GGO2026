using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Every Nth turn, shoot X arrows at tiles with effects": counts the player's turns (the fight's start is turn 1)
    /// and at the start of every <see cref="TurnsPerShot"/>th fires <see cref="Arrows"/> lasers from the charm's icon,
    /// aimed at tiles with effects first (<see cref="Charm.FireBoardEffect"/>). Board effects only fire while a swap
    /// resolves, so the arrows fly during that turn's first swap. The icon's counter shows the turns left.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Slingshot", fileName = "Slingshot")]
    public class SlingshotCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Fires at the start of every this-many-th turn (3 = turns 3, 6, 9…).")]
        [SerializeField] private int turnsPerShot = 3;

        [Min(1)]
        [Tooltip("Arrows per shot, each at a different tile.")]
        [SerializeField] private int arrows = 1;

        [Tooltip("Optional. How the arrows fly. Empty uses the board's laser projectile.")]
        [SerializeField] private ProjectileStyleSO arrowProjectile;

        [Tooltip("Tints the arrows, if their style allows tinting.")]
        [SerializeField] private Color projectileColour = Color.white;

        private LaserEffect effect;

        public int TurnsPerShot => turnsPerShot;
        public int Arrows => arrows;
        public Color ProjectileColour => projectileColour;

        /// <summary>The shot as a board effect, built from the fields above. Aims at tiles with effects first.</summary>
        public LaserEffect Effect => effect ??= new LaserEffect(arrows, true, arrowProjectile);

        public override Charm CreateCharm() => new SlingshotCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (!string.IsNullOrEmpty(card.Body)) return;

            string when = turnsPerShot == 1 ? "Every turn" : $"Every {Ordinal(turnsPerShot)} turn";
            string shots = arrows == 1 ? "an arrow at a tile" : $"{arrows} arrows at tiles";
            card.Body = $"{when}, shoot {shots} with an effect.";
        }

        private static string Ordinal(int n)
        {
            int lastTwo = n % 100;
            if (lastTwo >= 11 && lastTwo <= 13) return n + "th";
            switch (n % 10)
            {
                case 1: return n + "st";
                case 2: return n + "nd";
                case 3: return n + "rd";
                default: return n + "th";
            }
        }

        private void OnValidate()
        {
            effect = null;
        }
    }
}
