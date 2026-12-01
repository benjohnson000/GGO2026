using System.Collections.Generic;

namespace ggo2026
{
    /// <summary>A group of tiles matched. Followed by a <see cref="TileDestroyedEvent"/> for each of its tiles.</summary>
    public class MatchEvent : BoardEvent
    {
        private static readonly CombatEvent[] NoCombatEvents = new CombatEvent[0];

        public MatchGroup Group { get; }

        /// <summary>0 for matches made directly by the swap, 1 for the first cascade, and so on.</summary>
        public int Cascade { get; }

        /// <summary>
        /// What listeners (charms) did in response to this match (<see cref="CombatListener.OnMatch"/>), in order. Set by
        /// the board; empty if nothing.
        /// </summary>
        public IReadOnlyList<CombatEvent> CombatEvents { get; internal set; } = NoCombatEvents;

        public MatchEvent(MatchGroup group, int cascade)
        {
            Group = group;
            Cascade = cascade;
        }
    }
}
