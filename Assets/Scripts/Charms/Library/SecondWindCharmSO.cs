using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Your last swap each turn deals double damage": while the player is on the last swap of their turn (the enemy's
    /// countdown is at 1), attack damage from tiles is multiplied by <see cref="Multiplier"/>, cascades included. A
    /// multiplier through <see cref="CombatListener.GetOutgoingDamageMultiplier"/>, so tile tooltips show the doubled
    /// numbers on that swap. Flashes once per swap it boosts.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Second Wind", fileName = "Second Wind")]
    public class SecondWindCharmSO : CharmDataSO
    {
        [Min(1f)]
        [Tooltip("Multiplies tile attack damage on the last swap of each turn. 2 = double.")]
        [SerializeField] private float multiplier = 2f;

        public float Multiplier => multiplier;

        public override Charm CreateCharm() => new SecondWindCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (!string.IsNullOrEmpty(card.Body)) return;

            string amount = Mathf.Approximately(multiplier, 2f) ? "double" : $"{multiplier:0.##}x";
            card.Body = $"Your last swap each turn deals {amount} damage.";
        }
    }
}
