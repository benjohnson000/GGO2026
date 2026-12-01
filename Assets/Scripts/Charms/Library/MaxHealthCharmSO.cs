using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Raise your max health by X": when gained, raises <see cref="PlayerHealth"/>'s max health by <see cref="Amount"/>
    /// and heals that much (<see cref="PlayerHealth.ChangeMax"/>); when lost, lowers it again. Copies add up. The next
    /// fight starts with the new max. No fight behaviour.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Max Health", fileName = "Max Health")]
    public class MaxHealthCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Max health gained (and healed) when the charm is gained.")]
        [SerializeField] private int amount = 10;

        public int Amount => amount;

        public override void OnGained(CharmContext context)
        {
            if (context.Health != null) context.Health.ChangeMax(amount);
            else Debug.LogWarning($"{name}: no PlayerHealth found (is the UI scene loaded?), so max health isn't raised.", this);
        }

        public override void OnLost(CharmContext context)
        {
            if (context.Health != null) context.Health.ChangeMax(-amount);
        }

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"Raise your max health by {amount}.";
        }
    }
}
