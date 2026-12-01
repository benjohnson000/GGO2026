using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Base for statuses whose stacks are a duration in turns (Vulnerable, Weak, Frail): they lose 1 stack at the start
    /// of their owner's turn. See <see cref="DurationStatus"/>.
    /// </summary>
    public abstract class DurationStatusSO : StatusDataSO
    {
        [Tooltip("When first applied, skip the next turn-start decrement, so N stacks last through the owner's next N turns. " +
                 "Without it, Weak 1 on the enemy runs out at its turn start, before its attack lands.")]
        [SerializeField] private bool skipFirstTurnStart = true;

        public bool SkipFirstTurnStart => skipFirstTurnStart;

        /// <summary>Appended to a duration status's generated description.</summary>
        protected const string DurationText = " Lasts 1 turn per stack.";
    }
}
