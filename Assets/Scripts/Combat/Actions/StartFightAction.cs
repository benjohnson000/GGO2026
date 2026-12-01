namespace ggo2026
{
    /// <summary>
    /// Marks the start of a fight, after starting statuses and before the enemy's first intent. Fires
    /// <see cref="CombatListener.OnFightStarted"/> for every listener. Queued by <see cref="Encounter.Begin"/>.
    /// </summary>
    public class StartFightAction : CombatAction
    {
        internal override void Execute(Combat combat) => combat.ResolveStartFight();
    }
}
