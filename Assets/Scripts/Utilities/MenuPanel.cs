using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace benjohnson
{
    /// <summary>
    /// A UI panel that slides up from below the bottom of its canvas to show and back down to hide. Put it on the
    /// panel object that is shown and hidden; it activates the object on <see cref="Show"/> and deactivates it once
    /// <see cref="Hide"/> has finished. Where it rests when shown is wherever the panel sits in the editor.
    /// Clicks are blocked (via the <see cref="CanvasGroup"/>) while it moves.
    /// <para>Code that may or may not have a MenuPanel on its object can use <see cref="SetShown"/> and
    /// <see cref="GetShown"/>, which fall back to SetActive.</para>
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class MenuPanel : MonoBehaviour
    {
        [Min(0f)]
        [Tooltip("Seconds to slide in or out. 0 shows and hides instantly.")]
        [SerializeField] private float duration = 0.35f;

        [Tooltip("Progress over time (0 to 1) when sliding in. The default eases out.")]
        [SerializeField] private AnimationCurve showCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 2f), new Keyframe(1f, 1f, 0f, 0f));

        [Tooltip("Progress over time (0 to 1) when sliding out. The default eases in.")]
        [SerializeField] private AnimationCurve hideCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 0f));

        [Min(0f)]
        [Tooltip("How far past the bottom of the canvas the panel's top edge goes when hidden, in the parent's units. Raise it if shadows or outlines peek in.")]
        [SerializeField] private float extraDistance = 0.5f;

        [Tooltip("Animate with unscaled time, so it still moves while the game is paused.")]
        [SerializeField] private bool useUnscaledTime = true;

        [Tooltip("While this panel is active, IsInputBlocked is true, so gameplay input (e.g. board swaps) can ignore the pointer.")]
        [SerializeField] private bool blocksGameInput = true;

        private static readonly Vector3[] Corners = new Vector3[4];
        private static readonly HashSet<MenuPanel> Blocking = new HashSet<MenuPanel>();

        /// <summary>True while any active panel with Blocks Game Input is open (including while it slides). Gameplay input should check it.</summary>
        public static bool IsInputBlocked => Blocking.Count > 0;

        // Static state survives entering Play mode when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Blocking.Clear();

        private RectTransform rect;
        private CanvasGroup group;
        private Vector2 shownPosition;
        private bool hasShownPosition;
        private Coroutine slide;
        private Action pendingHidden;

        /// <summary>True from <see cref="Show"/> until <see cref="Hide"/>, including while sliding in.</summary>
        public bool IsShown { get; private set; }

        public bool IsAnimating => slide != null;

        /// <summary>Raised once the panel has finished sliding in.</summary>
        public event Action Shown;

        /// <summary>Raised once the panel has finished sliding out and been deactivated.</summary>
        public event Action Hidden;

        private void Awake()
        {
            CacheComponents();
        }

        private void OnEnable()
        {
            // Also covers being activated directly with SetActive, which shows it without a slide.
            IsShown = true;
            if (blocksGameInput) Blocking.Add(this);
        }

        private void OnDisable()
        {
            // Deactivated from outside (or by a scene unload): stop where it is; the pending callback is dropped.
            Blocking.Remove(this);
            StopAnimation();
            pendingHidden = null;
            if (group != null) group.blocksRaycasts = true;
            if (hasShownPosition) rect.anchoredPosition = shownPosition;
            IsShown = false;
        }

        /// <summary>Activates the panel and slides it in from below the canvas. Cancels a hide in progress, whose callback is then not called.</summary>
        public void Show()
        {
            CacheComponents();
            pendingHidden = null;
            if (gameObject.activeSelf && IsShown) return; // Already shown or sliding in.

            bool wasVisible = gameObject.activeSelf && IsAnimating; // Mid-hide: slide back from where it is.
            IsShown = true;
            gameObject.SetActive(true);

            if (!wasVisible) rect.anchoredPosition = HiddenPosition();
            if (duration <= 0f || !isActiveAndEnabled)
            {
                Finish(true);
                return;
            }
            Animate(shownPosition, showCurve, true);
        }

        /// <summary>
        /// Slides the panel out below the canvas, then deactivates it and calls <paramref name="onHidden"/> (unless
        /// <see cref="Show"/> is called first). Already hidden: calls back straight away.
        /// </summary>
        public void Hide(Action onHidden = null)
        {
            CacheComponents();
            if (!gameObject.activeSelf)
            {
                IsShown = false;
                onHidden?.Invoke();
                return;
            }

            IsShown = false;
            pendingHidden = onHidden;
            if (duration <= 0f || !isActiveAndEnabled)
            {
                Finish(false);
                return;
            }
            Animate(HiddenPosition(), hideCurve, false);
        }

        /// <summary>Hides at once, without sliding, and calls <paramref name="onHidden"/>.</summary>
        public void HideImmediate(Action onHidden = null)
        {
            CacheComponents();
            IsShown = false;
            pendingHidden = onHidden;
            Finish(false);
        }

        /// <summary>Shows or hides <paramref name="target"/>: animated if it has a MenuPanel, otherwise with SetActive.</summary>
        public static void SetShown(GameObject target, bool shown, Action onHidden = null)
        {
            if (target == null)
            {
                if (!shown) onHidden?.Invoke();
                return;
            }

            if (target.TryGetComponent(out MenuPanel panel))
            {
                if (shown) panel.Show();
                else panel.Hide(onHidden);
                return;
            }

            target.SetActive(shown);
            if (!shown) onHidden?.Invoke();
        }

        /// <summary>Whether <paramref name="target"/> is shown (or showing): its MenuPanel's <see cref="IsShown"/>, otherwise activeSelf.</summary>
        public static bool GetShown(GameObject target)
        {
            if (target == null) return false;
            if (target.TryGetComponent(out MenuPanel panel)) return panel.gameObject.activeSelf && panel.IsShown;
            return target.activeSelf;
        }

        private void CacheComponents()
        {
            if (rect == null) rect = (RectTransform)transform;
            if (group == null) group = GetComponent<CanvasGroup>();

            // Recorded the first time it is needed, before the panel is ever moved, so the editor layout is the
            // resting place. Panels that start inactive never run Awake before their first Show.
            if (!hasShownPosition)
            {
                shownPosition = rect.anchoredPosition;
                hasShownPosition = true;
            }
        }

        /// <summary>The anchored position that puts the panel's top edge just below the bottom of the root canvas.</summary>
        private Vector2 HiddenPosition()
        {
            Canvas canvas = GetComponentInParent<Canvas>(true);
            RectTransform parent = rect.parent as RectTransform;
            if (canvas == null || parent == null) return shownPosition;

            RectTransform root = (RectTransform)canvas.rootCanvas.transform;
            root.GetWorldCorners(Corners);
            float canvasBottom = parent.InverseTransformPoint(Corners[0]).y;

            // Where the top edge is when shown, in the parent's space (the panel may be mid-slide right now).
            float shownY = rect.localPosition.y + (shownPosition.y - rect.anchoredPosition.y);
            float shownTop = shownY + rect.rect.yMax * rect.localScale.y;

            float distance = Mathf.Max(0f, shownTop - canvasBottom) + extraDistance;
            return shownPosition - new Vector2(0f, distance);
        }

        private void Animate(Vector2 target, AnimationCurve curve, bool showing)
        {
            StopAnimation();
            group.blocksRaycasts = false;
            slide = StartCoroutine(Slide(rect.anchoredPosition, target, curve, showing));
        }

        private IEnumerator Slide(Vector2 from, Vector2 to, AnimationCurve curve, bool showing)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                float t = curve != null ? curve.Evaluate(Mathf.Clamp01(elapsed / duration)) : elapsed / duration;
                rect.anchoredPosition = Vector2.LerpUnclamped(from, to, t);
            }

            slide = null;
            Finish(showing);
        }

        private void Finish(bool showing)
        {
            StopAnimation();
            group.blocksRaycasts = true;

            if (showing)
            {
                rect.anchoredPosition = shownPosition;
                Shown?.Invoke();
                return;
            }

            // Back to the resting place while inactive, so layout and the next HiddenPosition start from it.
            rect.anchoredPosition = shownPosition;
            Action callback = pendingHidden;
            pendingHidden = null;
            gameObject.SetActive(false);
            callback?.Invoke();
            Hidden?.Invoke();
        }

        private void StopAnimation()
        {
            if (slide == null) return;
            StopCoroutine(slide);
            slide = null;
        }
    }
}
