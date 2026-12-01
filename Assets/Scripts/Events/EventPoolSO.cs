using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The events the Events scene offers between fights. Every event in <see cref="Events"/> that can be offered is
    /// shown at once, and each can be done once per visit. <see cref="FightEvent"/> is always shown too and starts the
    /// next fight.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Events/Event Pool", fileName = "new Event Pool")]
    public class EventPoolSO : ScriptableObject
    {
        [Tooltip("Events offered after every fight, in card order. Each can be done once per visit.")]
        [SerializeField] private List<EventDataSO> events = new List<EventDataSO>();

        [Tooltip("Always offered, after the other events. Starts the next fight.")]
        [SerializeField] private EventDataSO fightEvent;

        public IReadOnlyList<EventDataSO> Events => events;
        public EventDataSO FightEvent => fightEvent;
    }
}
