namespace ggo2026
{
    /// <summary>
    /// Tells listeners the board made a match (<see cref="CombatListener.OnMatch"/>). Queued by
    /// <see cref="Combat.NotifyMatch"/>, which the <see cref="Board"/> calls as it logs each <see cref="MatchEvent"/>.
    /// </summary>
    public class NotifyMatchAction : CombatAction
    {
        public MatchEvent Match { get; }

        public NotifyMatchAction(MatchEvent match)
        {
            Match = match;
        }

        internal override void Execute(Combat combat) => combat.ResolveMatch(Match);
    }
}
