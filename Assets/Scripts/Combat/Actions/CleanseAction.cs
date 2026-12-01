using System.Collections.Generic;

namespace ggo2026
{
    /// <summary>
    /// Removes debuff stacks (<see cref="StatusDataSO.IsDebuff"/>) from a combatant, one at a time, always from the most
    /// recently applied debuff it still has. Debuffs are read when the action runs, not when it is queued.
    /// </summary>
    public class CleanseAction : CombatAction
    {
        public Combatant Target { get; }
        public int Stacks { get; }

        public CleanseAction(Combatant target, int stacks)
        {
            Target = target;
            Stacks = stacks;
        }

        internal override void Execute(Combat combat)
        {
            if (Target == null) return;

            for (int i = 0; i < Stacks; i++)
            {
                StatusDataSO debuff = FindNewestDebuff(Target.Statuses);
                if (debuff == null) return;

                combat.ResolveStatus(Target, debuff, -1);
            }
        }

        // Statuses are kept in the order they were first applied, so the last debuff is the newest. Zero-stack statuses
        // that stay on the combatant are skipped, since there is nothing to remove.
        private static StatusDataSO FindNewestDebuff(IReadOnlyList<StatusEffect> statuses)
        {
            for (int i = statuses.Count - 1; i >= 0; i--)
            {
                StatusEffect status = statuses[i];
                if (status.Data != null && status.Data.IsDebuff && status.Stacks > 0) return status.Data;
            }
            return null;
        }
    }
}
