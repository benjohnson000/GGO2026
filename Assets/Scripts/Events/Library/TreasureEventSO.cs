using System;
using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>Gives the player a random charm from a pool, never one they already have.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Events/Treasure", fileName = "Treasure")]
    public class TreasureEventSO : EventDataSO
    {
        [Tooltip("Charms the treasure can hold.")]
        [SerializeField] private List<CharmDataSO> charms = new List<CharmDataSO>();

        [Tooltip("Shown with the charm. {0} is its name, {1} its description.")]
        [TextArea]
        [SerializeField] private string resultFormat = "You found <b>{0}</b>.\n{1}";

        public override bool CanOffer(EventContext context)
        {
            return context.Charms != null && PickableCharms(context).Count > 0;
        }

        public override void Run(EventContext context, Action<bool> onFinished)
        {
            List<CharmDataSO> pickable = PickableCharms(context);
            if (context.Charms == null || pickable.Count == 0)
            {
                Debug.LogWarning($"{name}: no charm to give (no PlayerCharms, or the player has them all).", this);
                onFinished(true);
                return;
            }

            CharmDataSO charm = pickable[context.Rng.Next(pickable.Count)];
            context.Charms.Add(charm);

            string body = string.Format(resultFormat, charm.DisplayName, charm.Description);
            EventMessageScreen.ShowOrSkip(context.Message, DisplayName, body, charm.Icon, () => onFinished(true));
        }

        /// <summary>The pool's charms the player doesn't have yet, each once.</summary>
        private List<CharmDataSO> PickableCharms(EventContext context)
        {
            List<CharmDataSO> pickable = new List<CharmDataSO>();
            foreach (CharmDataSO charm in charms)
            {
                if (charm == null || pickable.Contains(charm) || context.HasCharm(charm)) continue;
                pickable.Add(charm);
            }
            return pickable;
        }
    }
}
