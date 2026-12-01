using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// One kind of event the Events scene can offer between fights (Rest, Shop, Purge, ...). Subclasses keep their tuning
    /// values as serialized fields and implement <see cref="Run"/>. Shared by every visit, so roll anything random in
    /// <see cref="Run"/>, not in fields.
    /// </summary>
    public abstract class EventDataSO : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;

        [Tooltip("The card button's normal colour (its Color Tint). Hover, pressed and disabled keep the prefab's colours.")]
        [SerializeField] private Color colour = new Color(0.34901962f, 0.5019608f, 0.8f, 1f);

        [Tooltip("Optional. Shown on the event's card. TextMesh Pro rich text is allowed.")]
        [TextArea]
        [SerializeField] private string description;

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public Sprite Icon => icon;

        /// <summary>The card button's normal colour.</summary>
        public Color Colour => colour;
        public string Description => description;

        /// <summary>Whether the event has anything to offer right now, e.g. Treasure needs a charm the player doesn't have. Events that can't are left out of the picker.</summary>
        public virtual bool CanOffer(EventContext context) => true;

        /// <summary>
        /// Plays the event. Call <paramref name="onFinished"/> exactly once: true when it is done (the pick is used),
        /// false when the player backed out before anything happened (the picker shows the same choices again). An
        /// event that leaves the scene (the fight) never calls it.
        /// </summary>
        public abstract void Run(EventContext context, Action<bool> onFinished);
    }
}
