using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// One event card in the <see cref="EventPicker"/>: the event's icon, name and optional description on a button.
    /// Clicking it picks the event. Goes on the root of the EventView prefab.
    /// </summary>
    public class EventView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text titleText;

        [Tooltip("Optional. Hidden when the event has no icon.")]
        [SerializeField] private Image icon;

        [Tooltip("Optional. Hidden when the event has no description.")]
        [SerializeField] private TMP_Text descriptionText;

        private Action<EventView> clicked;

        public EventDataSO Event { get; private set; }

        /// <summary>Shows <paramref name="eventData"/> and calls <paramref name="onClicked"/> with this card when it is clicked.</summary>
        public void Bind(EventDataSO eventData, Action<EventView> onClicked)
        {
            Event = eventData;
            clicked = onClicked;

            if (button != null)
            {
                // ColorBlock is a struct: copy, change, assign back.
                ColorBlock colours = button.colors;
                colours.normalColor = eventData.Colour;
                button.colors = colours;
            }
            if (titleText != null) titleText.text = eventData.DisplayName;
            if (icon != null)
            {
                icon.sprite = eventData.Icon;
                icon.gameObject.SetActive(eventData.Icon != null);
            }
            if (descriptionText != null)
            {
                descriptionText.text = eventData.Description;
                descriptionText.gameObject.SetActive(!string.IsNullOrEmpty(eventData.Description));
            }
        }

        /// <summary>True from <see cref="SlideAway"/> until the card is destroyed.</summary>
        public bool IsLeaving { get; private set; }

        private Coroutine slideIn;
        private Vector2 slideInTarget;
        private bool clicksStopped;

        /// <summary>
        /// Stops the card taking clicks from now on, e.g. as soon as its event is done, before it starts to
        /// <see cref="SlideAway"/>. The button keeps its look; the pointer just goes through it.
        /// </summary>
        public void StopClicks()
        {
            clicksStopped = true;
            clicked = null;
            GetCanvasGroup().blocksRaycasts = false;
        }

        /// <summary>
        /// Slides the card in to where it is now from <paramref name="offset"/> away (in its parent's units) while fading
        /// it in over <paramref name="duration"/> seconds. Call it once the card has been laid out. It can't be clicked
        /// until it arrives. Inactive, or with no duration, it just stays where it is.
        /// </summary>
        public void SlideIn(Vector2 offset, float duration, AnimationCurve curve)
        {
            if (IsLeaving || duration <= 0f || !isActiveAndEnabled) return;

            if (slideIn != null) StopCoroutine(slideIn);
            slideIn = StartCoroutine(SlideInRoutine(offset, duration, curve));
        }

        private IEnumerator SlideInRoutine(Vector2 offset, float duration, AnimationCurve curve)
        {
            RectTransform rect = (RectTransform)transform;
            slideInTarget = rect.anchoredPosition;
            CanvasGroup group = GetCanvasGroup();
            group.blocksRaycasts = false;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float eased = curve != null ? curve.Evaluate(t) : t;
                rect.anchoredPosition = slideInTarget + offset * (1f - eased);
                group.alpha = t;
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            FinishSlideIn();
        }

        /// <summary>Puts the card where it was sliding to, fully visible and clickable.</summary>
        private void FinishSlideIn()
        {
            ((RectTransform)transform).anchoredPosition = slideInTarget;
            CanvasGroup group = GetCanvasGroup();
            group.alpha = 1f;
            group.blocksRaycasts = !clicksStopped;
            slideIn = null;
        }

        private CanvasGroup GetCanvasGroup()
        {
            if (!TryGetComponent(out CanvasGroup group)) group = gameObject.AddComponent<CanvasGroup>();
            return group;
        }

        /// <summary>
        /// Takes the card out of the layout (the cards after it close the gap), slides it by <paramref name="offset"/>
        /// (in its parent's units) while fading it out over <paramref name="duration"/> seconds, then destroys it. It
        /// can't be clicked meanwhile. Inactive, or with no duration, it is destroyed at once.
        /// </summary>
        public void SlideAway(Vector2 offset, float duration, AnimationCurve curve)
        {
            if (IsLeaving) return;
            IsLeaving = true;
            clicked = null;
            if (slideIn != null)
            {
                StopCoroutine(slideIn);
                FinishSlideIn();
            }

            if (duration <= 0f || !isActiveAndEnabled)
            {
                Destroy(gameObject);
                return;
            }
            StartCoroutine(Slide(offset, duration, curve));
        }

        private IEnumerator Slide(Vector2 offset, float duration, AnimationCurve curve)
        {
            RectTransform rect = (RectTransform)transform;
            Vector2 start = rect.anchoredPosition;

            CanvasGroup group = GetCanvasGroup();
            group.blocksRaycasts = false;
            if (!TryGetComponent(out LayoutElement layout)) layout = gameObject.AddComponent<LayoutElement>();
            // Stays where it is; the layout no longer places it.
            layout.ignoreLayout = true;

            // Unscaled, like MenuPanel, so it still plays while the game is paused.
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float eased = curve != null ? curve.Evaluate(t) : t;
                rect.anchoredPosition = start + offset * eased;
                group.alpha = 1f - t;
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            Destroy(gameObject);
        }

        private void OnEnable()
        {
            if (button != null) button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            if (button != null) button.onClick.RemoveListener(OnClicked);
            // Hidden while sliding in: the coroutine has stopped, so finish in place rather than come back stuck.
            if (slideIn != null) FinishSlideIn();
            // Hidden mid-slide (e.g. the panel closed for the next event): don't come back half-faded.
            if (IsLeaving) Destroy(gameObject);
        }

        private void OnClicked()
        {
            clicked?.Invoke(this);
        }
    }
}
