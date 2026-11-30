using System.Collections.Generic;

namespace ggo2026
{
    /// <summary>
    /// A run of events from <see cref="Encounter.AdvanceSwap"/>, so views can tell which events one hit of an intent
    /// action caused (to fly them from its icon) from the rest (the countdown, turn starts and ends, the next intent).
    /// </summary>
    public class EncounterStep
    {
        /// <summary>The intent's line that caused these events, with every reaction to them, or null for the rest.</summary>
        public IntentActionEntry Entry { get; }

        /// <summary>The entry's action asset, or null when <see cref="Entry"/> is null.</summary>
        public IntentActionSO Action => Entry?.Action;

        /// <summary>The entry's index in its intent's <see cref="EnemyIntent.Actions"/>, or -1 when <see cref="Entry"/> is null.</summary>
        public int ActionIndex { get; }

        /// <summary>Which hit of the entry this is, from 0. Always 0 for actions without hits.</summary>
        public int Hit { get; }

        /// <summary>How many hits the entry has; 1 for actions without hits.</summary>
        public int HitCount { get; }

        /// <summary>True for the entry's last hit (or only use).</summary>
        public bool IsLastHit => Hit >= HitCount - 1;

        public List<CombatEvent> Events { get; }

        /// <summary>Events not caused by an intent action.</summary>
        public EncounterStep(List<CombatEvent> events) : this(null, -1, 0, 1, events) { }

        public EncounterStep(IntentActionEntry entry, int actionIndex, int hit, int hitCount, List<CombatEvent> events)
        {
            Entry = entry;
            ActionIndex = entry != null ? actionIndex : -1;
            Hit = hit;
            HitCount = hitCount;
            Events = events ?? new List<CombatEvent>();
        }
    }
}
