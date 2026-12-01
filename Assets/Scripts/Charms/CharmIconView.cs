using System.Collections;
using benjohnson;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// One charm in the <see cref="CharmBarView"/>, on the root of the bar's icon prefab. The prefab decides the size
    /// and look; this fills in the charm's sprite and colour, pulses (and optionally flashes) when the charm triggers,
    /// shows the charm's counter if it has one (<see cref="ggo2026.Charm.SetCounter"/>), and shows the charm's tooltip
    /// on hover.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CharmIconView : MonoBehaviour, ITooltipSource
    {
        [Tooltip("Gets the charm's icon, untinted (the Image keeps its own colour). Must be a raycast target for the tooltip.")]
        [SerializeField] private Image iconImage;

        [Tooltip("Optional. Flashes when the charm triggers, e.g. a Graphic Flash on the icon Image.")]
        [SerializeField] private GraphicFlash flash;

        [Tooltip("Optional. Shows the charm's counter, e.g. tiles until it next fires.")]
        [SerializeField] private TMP_Text countText;

        [Tooltip("Optional. Shown only while the charm has a counter (e.g. the count's background). Hidden otherwise.")]
        [SerializeField] private GameObject countRoot;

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

        /// <summary>Shows <paramref name="charm"/> on a view already in place (e.g. inside a shop item), rather than one made with <see cref="Create"/>.</summary>
        public void Show(CharmDataSO charm)
        {
            Init(charm);
        }

        private void Init(CharmDataSO shownCharm)
        {
            Charm = shownCharm;
            restScale = transform.localScale;

            // Finds this view as its source. One added to the prefab is used as it is.
            if (!TryGetComponent(out TooltipTrigger _)) gameObject.AddComponent<TooltipTrigger>();

            // Most charms have no counter; one that does shows it once the fight sets it.
            SetCount(null);

            if (iconImage == null)
            {
                Debug.LogError($"{name}: CharmIconView has no Icon Image assigned.", this);
                return;
            }
            // Shown untinted, in the icon art's own colours.
            iconImage.sprite = Charm.Icon;
        }

        /// <summary>Shows <paramref name="count"/> on the icon, or hides the counter when it is null.</summary>
        public void SetCount(int? count)
        {
            if (countRoot != null) countRoot.SetActive(count.HasValue);
            if (countText != null)
            {
                countText.gameObject.SetActive(count.HasValue);
                countText.text = count.HasValue ? count.Value.ToString() : string.Empty;
            }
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
