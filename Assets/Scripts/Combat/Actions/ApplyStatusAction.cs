namespace ggo2026
{
    /// <summary>
    /// Adds stacks of a status, creating it if needed. Negative stacks remove stacks; a status at 0 stacks is removed.
    /// </summary>
    public class ApplyStatusAction : CombatAction
    {
        public Combatant Target { get; }
        public StatusDataSO Status { get; }
        public int Stacks { get; }

        /// <summary>True when the change only follows from something else (see <see cref="StatusChangedEvent.IsReaction"/>).</summary>
        public bool IsReaction { get; }

        public ApplyStatusAction(Combatant target, StatusDataSO status, int stacks, bool isReaction = false)
        {
            Target = target;
            Status = status;
            Stacks = stacks;
            IsReaction = isReaction;
        }

        internal override void Execute(Combat combat) => combat.ResolveStatus(Target, Status, Stacks, IsReaction);
    }
}
