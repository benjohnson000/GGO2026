using UnityEngine;

namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="CounterEffectCharmSO"/>.</summary>
    public class CounterEffectCharm : Charm
    {
        private readonly CounterEffectCharmSO settings;
        private int remaining;

        public CounterEffectCharm(CounterEffectCharmSO settings)
        {
            this.settings = settings;
            remaining = settings.TilesPerTrigger;
            if (settings.Effect == null) Debug.LogError($"{settings.name}: Counter Effect charm has no effect picked, so it does nothing.", settings);
        }

        public override void OnFightStarted(Combat combat)
        {
            SetCounter(combat, remaining);
        }

        public override void OnTileDestroyed(Combat combat, TileDestroyedEvent destroyedEvent)
        {
            remaining--;
            if (remaining > 0)
            {
                SetCounter(combat, remaining);
                return;
            }

            remaining = settings.TilesPerTrigger;
            SetCounter(combat, remaining);
            if (settings.Effect == null) return;

            Trigger(combat);
            FireBoardEffect(combat, settings.Effect, settings.ProjectileColour);
        }
    }
}
