using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Start each fight with X of status Y": applies <see cref="Stacks"/> of <see cref="Status"/> to the player as the
    /// fight starts (<see cref="CombatListener.OnFightStarted"/>), after their starting statuses. Goes through the normal
    /// status pipeline, so e.g. Artifact can negate a debuff.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Starting Status", fileName = "Starting Status")]
    public class StartingStatusCharmSO : CharmDataSO
    {
        [Tooltip("The status the player starts each fight with.")]
        [SerializeField] private StatusDataSO status;

        [Min(1)]
        [Tooltip("Stacks applied at the start of each fight.")]
        [SerializeField] private int stacks = 1;

        public StatusDataSO Status => status;
        public int Stacks => stacks;

        public override Charm CreateCharm() => new StartingStatusCharm(this);

        /// <summary>Uses the asset's description, or "Start each fight with X Y." if it has none.</summary>
        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body) && status != null)
                card.Body = $"Start each fight with {stacks} {status.DisplayName}.";
        }
    }
}
