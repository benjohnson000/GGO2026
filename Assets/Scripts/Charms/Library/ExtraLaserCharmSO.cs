using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Laser tiles fire an additional laser": every laser tile the player's board fires shoots <see cref="ExtraLasers"/>
    /// more lasers, from the tile itself (<see cref="CombatListener.ModifyLaserCount"/>), so tooltips show the raised
    /// count too. Lasers a charm fires (no tile) are unchanged.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Extra Laser", fileName = "Extra Laser")]
    public class ExtraLaserCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Extra lasers each laser tile fires.")]
        [SerializeField] private int extraLasers = 1;

        public int ExtraLasers => extraLasers;

        public override Charm CreateCharm() => new ExtraLaserCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"Laser tiles fire {extraLasers} more {(extraLasers == 1 ? "laser" : "lasers")}.";
        }
    }
}
