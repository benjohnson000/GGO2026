using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>Heals the player by a share of their max health.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Events/Rest", fileName = "Rest")]
    public class RestEventSO : EventDataSO
    {
        [Tooltip("Share of max health healed, e.g. 0.3 heals 30%. Rounded up.")]
        [Range(0f, 1f)]
        [SerializeField] private float healPercent = 0.3f;

        [Tooltip("Shown after resting. {0} is the health healed, {1} the health now, {2} max health.")]
        [TextArea]
        [SerializeField] private string resultFormat = "You heal {0}.\nHealth: {1} / {2}";

        /// <summary>
        /// Health a rest heals at <paramref name="maxHealth"/>, after the held charms' bonuses
        /// (<see cref="PlayerCharms.GetRestHeal"/>) when <paramref name="charms"/> is given.
        /// </summary>
        public int HealAmount(int maxHealth, PlayerCharms charms = null)
        {
            int heal = Mathf.CeilToInt(maxHealth * healPercent);
            return charms != null ? charms.GetRestHeal(heal, maxHealth) : heal;
        }

        /// <summary>Only offered while the player is below max health.</summary>
        public override bool CanOffer(EventContext context)
        {
            return context.Health != null && context.Health.Current < context.Health.Max;
        }

        public override void Run(EventContext context, Action<bool> onFinished)
        {
            PlayerHealth health = context.Health;
            if (health == null)
            {
                Debug.LogWarning($"{name}: no PlayerHealth found (is the UI scene loaded?), so resting heals nothing.", this);
                onFinished(true);
                return;
            }

            int healed = health.Heal(HealAmount(health.Max, context.Charms));
            string body = string.Format(resultFormat, healed, health.Current, health.Max);
            EventMessageScreen.ShowOrSkip(context.Message, DisplayName, body, Icon, () => onFinished(true));
        }
    }
}
