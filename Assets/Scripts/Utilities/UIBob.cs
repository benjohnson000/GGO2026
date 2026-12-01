using UnityEngine;

namespace benjohnson
{
    /// <summary>
    /// UI version of <see cref="Bob"/>. Bobs a RectTransform up and down on a sine wave around its
    /// starting anchored position, with the amplitude in canvas units and optional snapping to whole
    /// units so pixel art and text don't shimmer at sub-pixel offsets.
    /// Layout groups overwrite their children's positions, so put this on a child of a layout element
    /// (or on an element no layout group controls), not on the layout child itself.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIBob : MonoBehaviour
    {
        [Tooltip("Distance above and below the start position, in canvas units (reference pixels).")]
        [SerializeField] private float amplitude = 4f;
        [Tooltip("Seconds for one full up-and-down cycle.")]
        [SerializeField] private float period = 3f;
        [Tooltip("Randomly lengthens or shortens the period by up to this fraction (0.1 = ±10%), picked once on Awake.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float periodVariance = 0.1f;
        [Tooltip("Start each object at a random point in the cycle so several of them don't move in sync.")]
        [SerializeField] private bool randomizePhase = true;
        [Tooltip("Round the offset to whole multiples of Snap Step so the element moves in clean steps instead of blurring between pixels.")]
        [SerializeField] private bool snap = true;
        [Tooltip("Step size for snapping, in canvas units.")]
        [Min(0.01f)]
        [SerializeField] private float snapStep = 1f;
        [Tooltip("Keep bobbing while the game is paused (Time.timeScale = 0).")]
        [SerializeField] private bool useUnscaledTime = true;

        private RectTransform rectTransform;
        private Vector2 startPosition;
        private float phase;
        private float actualPeriod;

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            actualPeriod = period * (1f + Random.Range(-periodVariance, periodVariance));
            if (randomizePhase) phase = Random.value * Mathf.PI * 2f;
        }

        private void OnEnable()
        {
            startPosition = rectTransform.anchoredPosition;
        }

        private void Update()
        {
            if (actualPeriod <= 0f) return;

            float time = useUnscaledTime ? Time.unscaledTime : Time.time;
            float y = Mathf.Sin(time * Mathf.PI * 2f / actualPeriod + phase) * amplitude;
            if (snap) y = Mathf.Round(y / snapStep) * snapStep;
            rectTransform.anchoredPosition = startPosition + new Vector2(0f, y);
        }

        private void OnDisable()
        {
            rectTransform.anchoredPosition = startPosition;
        }
    }
}
