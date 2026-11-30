using UnityEngine;

namespace benjohnson
{
    /// <summary>Timing and placement for the <see cref="TooltipController"/>. Distances are in the tooltip canvas's units.</summary>
    [CreateAssetMenu(menuName = "Tooltip Settings", fileName = "Tooltip Settings")]
    public class TooltipSettingsSO : ScriptableObject
    {
        [Min(0f)]
        [Tooltip("Seconds the pointer must rest on something before its tooltip opens.")]
        [SerializeField] private float showDelay = 0.3f;

        [Min(0f)]
        [Tooltip("A tooltip closed less than this many seconds ago lets the next one open without the delay, so moving across a row of icons feels instant.")]
        [SerializeField] private float switchWindow = 0.2f;

        [Min(0f)]
        [Tooltip("Seconds to fade in. 0 appears at once.")]
        [SerializeField] private float fadeDuration = 0.08f;

        [Tooltip("Open to the right of the hovered thing, flipping left when there's no room. Off prefers the left.")]
        [SerializeField] private bool preferRight = true;

        [Min(0f)]
        [Tooltip("Gap between the hovered thing and the tooltip.")]
        [SerializeField] private float gap = 0.25f;

        [Min(0f)]
        [Tooltip("Closest the tooltip may come to the canvas edges.")]
        [SerializeField] private float edgePadding = 0.25f;

        [Header("Live numbers")]
        [Tooltip("Colour for a number raised by modifiers (e.g. damage with Strength).")]
        [SerializeField] private Color increasedColour = new Color(0.45f, 0.9f, 0.4f);

        [Tooltip("Colour for a number lowered by modifiers (e.g. damage while Weak).")]
        [SerializeField] private Color decreasedColour = new Color(0.95f, 0.4f, 0.35f);

        public float ShowDelay => showDelay;
        public Color IncreasedColour => increasedColour;
        public Color DecreasedColour => decreasedColour;
        public float SwitchWindow => switchWindow;
        public float FadeDuration => fadeDuration;
        public bool PreferRight => preferRight;
        public float Gap => gap;
        public float EdgePadding => edgePadding;
    }
}
