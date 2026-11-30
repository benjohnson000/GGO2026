namespace ggo2026
{
    /// <summary>
    /// A status was applied, gained or lost stacks, or was removed (<see cref="WasRemoved"/>). A status that
    /// <see cref="StatusEffect.StaysAtZeroStacks"/> can reach 0 stacks, and come back from it, without being removed
    /// or applied again.
    /// </summary>
    public class StatusChangedEvent : CombatEvent
    {
        public StatusDataSO Status { get; }
        public int OldStacks { get; }
        public int NewStacks { get; }

        /// <summary>
        /// True when the change only follows from something else, e.g. Interrupt counting down from a hit. Views show it
        /// as soon as what caused it has been shown, without a projectile of its own.
        /// </summary>
        public bool IsReaction { get; }

        /// <summary>True when the combatant didn't have the status before.</summary>
        public bool WasApplied { get; }

        /// <summary>True when the status was taken off the combatant.</summary>
        public bool WasRemoved { get; }

        /// <param name="isApplied">Whether the status is new on the combatant. Defaults to "had 0 stacks".</param>
        /// <param name="isRemoved">Whether the status was taken off. Defaults to "reached 0 stacks".</param>
        public StatusChangedEvent(Combatant target, StatusDataSO status, int oldStacks, int newStacks, bool isReaction = false,
                                  bool? isApplied = null, bool? isRemoved = null) : base(target)
        {
            Status = status;
            OldStacks = oldStacks;
            NewStacks = newStacks;
            IsReaction = isReaction;
            WasApplied = isApplied ?? oldStacks == 0;
            WasRemoved = isRemoved ?? newStacks == 0;
        }
    }
}
