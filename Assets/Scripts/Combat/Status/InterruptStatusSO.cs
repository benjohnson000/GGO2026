using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Interrupt: its stacks are the health the enemy can lose before its current intent is interrupted, e.g. "deal 120
    /// damage to interrupt". Usually a starting status (<see cref="CombatantDataSO"/>). The stacks count down each time
    /// the owner loses health (block doesn't count) and carry over between turns. At 0 the intent showing is replaced
    /// by the first of the enemy's Interrupt Intents (<see cref="EnemyDataSO"/>), e.g. a Snooze, and the rest follow in
    /// order. Make one asset per behaviour.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Interrupt", fileName = "Interrupt")]
    public class InterruptStatusSO : StatusDataSO
    {
        [Tooltip("On: the hit that interrupts deals its full damage. Off: it can't take the enemy past the threshold, so it " +
                 "loses exactly the remaining stacks' worth of health on that hit.")]
        [SerializeField] private bool overkill = true;

        [Tooltip("Off: gone for the rest of the fight once it interrupts. On: stays at 0, then refills to its starting stacks " +
                 "at the end of the enemy's next turn (once the first interrupt intent, e.g. Snooze, has fired), ready to interrupt " +
                 "again. Interrupting again restarts the interrupt intents from the first.")]
        [SerializeField] private bool resetAfterTurn;

        public bool Overkill => overkill;
        public bool ResetAfterTurn => resetAfterTurn;

        public override StatusEffect CreateEffect() => new InterruptStatus();

        protected override string GenerateDescription() =>
            "Losing 1 health per stack interrupts its current intent." +
            (resetAfterTurn ? " Refills after its next turn." : "");
    }
}
