using System.Collections;
using benjohnson;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// One charm in the <see cref="CharmBarView"/>, on the root of the bar's icon prefab. The prefab decides the size
    /// and look; this fills in the charm's sprite and colour, pulses (and optionally flashes) when the charm triggers,
    /// and shows the charm's tooltip on hover.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CharmIconView : MonoBehaviour, ITooltipSource
    {
        [Tooltip("Gets the charm's icon and colour. Must be a raycast target for the tooltip. A charm without an icon is a square of its colour.")]
        [SerializeField] private Image iconImage;

        [Tooltip("Optional. Flashes when the charm triggers, e.g. a Graphic Flash on the icon Image.")]
        [SerializeField] private GraphicFlash flash;

        [Tooltip("Scale at the top of the pulse when the charm triggers.")]
        [Min(1f)]
        [SerializeField] private float pulseScale = 1.4f;

        [Tooltip("Seconds the trigger pulse takes, out and back.")]
        [Min(0f)]
        [SerializeField] private float pulseDuration = 0.3f;

        private Vector3 restScale;
        private Coroutine pulse;

        public CharmDataSO Charm { get; private set; }

        /// <summary>Creates a copy of <paramref name="prefab"/> under <paramref name="parent"/>, showing <paramref name="charm"/>.</summary>
        public static CharmIconView Create(CharmIconView prefab, Transform parent, CharmDataSO charm)
        {
            CharmIconView view = Instantiate(prefab, parent, false);
            view.name = $"Charm ({charm.DisplayName})";
            view.Init(charm);
            return view;
        }

        private void Init(CharmDataSO shownCharm)
        {
            Charm = shownCharm;
            restScale = transform.localScale;

            // Finds this view as its source. One added to the prefab is used as it is.
            if (!TryGetComponent(out TooltipTrigger _)) gameObject.AddComponent<TooltipTrigger>();

            if (iconImage == null)
            {
                Debug.LogError($"{name}: CharmIconView has no Icon Image assigned.", this);
                return;
            }
            iconImage.sprite = Charm.Icon;
            iconImage.color = Charm.Colour;
        }

        /// <summary>Pulses the icon (and flashes it, with a <see cref="flash"/>) to show the charm just did something.</summary>
        public void PlayTrigger()
        {
            if (!isActiveAndEnabled) return;

            if (flash != null) flash.Flash();
            if (pulse != null) StopCoroutine(pulse);
            pulse = StartCoroutine(Pulse());
        }

        private IEnumerator Pulse()
        {
            float elapsed = 0f;
            while (elapsed < pulseDuration)
            {
                // Up and back down along a sine arch.
                float t = Mathf.Sin(elapsed / pulseDuration * Mathf.PI);
                transform.localScale = restScale * Mathf.Lerp(1f, pulseScale, t);
                yield return null;
                elapsed += Time.deltaTime;
            }
            transform.localScale = restScale;
            pulse = null;
        }

        private void OnDisable()
        {
            // A stopped pulse would otherwise leave the icon enlarged.
            pulse = null;
            if (Charm != null) transform.localScale = restScale;
        }

        public void BuildTooltip(TooltipContent content)
        {
            if (Charm != null) content.SetMain(Charm);
        }
    }
}
