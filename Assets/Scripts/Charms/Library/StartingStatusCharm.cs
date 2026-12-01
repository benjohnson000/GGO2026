using UnityEngine;

namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="StartingStatusCharmSO"/>.</summary>
    public class StartingStatusCharm : Charm
    {
        private readonly StartingStatusCharmSO settings;

        public StartingStatusCharm(StartingStatusCharmSO settings)
        {
            this.settings = settings;
            if (settings.Status == null) Debug.LogError($"{settings.name}: Starting Status charm has no status picked, so it does nothing.", settings);
        }

        public override void OnFightStarted(Combat combat)
        {
            if (settings.Status == null) return;

            Trigger(combat);
            combat.Enqueue(new ApplyStatusAction(Owner, settings.Status, settings.Stacks));
        }
    }
}
