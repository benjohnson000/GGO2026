namespace ggo2026
{
    /// <summary>
    /// A status on one combatant: a stack count plus behaviour through the <see cref="CombatListener"/> hooks.
    /// Created by <see cref="StatusDataSO.CreateEffect"/> the first time the status is applied; stacks are changed
    /// only through <see cref="ApplyStatusAction"/>. This base class has no behaviour, so it suits plain counters.
    /// </summary>
    public class StatusEffect : CombatListener
    {
        public StatusDataSO Data { get; internal set; }
        public int Stacks { get; internal set; }

        /// <summary>
        /// The hit this status would deal at the start of its owner's next turn, or null. The health bar previews it,
        /// so a status that deals such damage should build its real hit with this too (see <see cref="PoisonStatus"/>).
        /// Must return a new <see cref="DamageInfo"/> each call and change nothing.
        /// </summary>
        public virtual DamageInfo CreateTurnStartDamage() => null;

        /// <summary>
        /// The health at or below which this status will kill its owner (e.g. Dread), or 0. The health bar shows it as a
        /// band from the empty end. Must change nothing.
        /// </summary>
        public virtual int KillThreshold => 0;

        /// <summary>
        /// True to stay on the combatant (and its icon showing "0") when its stacks reach 0, e.g. a damage cap that
        /// refills each turn. Otherwise a status at 0 stacks is removed.
        /// </summary>
        public virtual bool StaysAtZeroStacks => false;
    }
}
