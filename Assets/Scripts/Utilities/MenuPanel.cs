using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace benjohnson
{
    /// <summary>
    /// A UI panel that slides in from past one edge of its canvas to show (from below by default, see
    /// <see cref="SlideFrom"/>) and back out the same way to hide. Put it on the
    /// panel object that is shown and hidden; it activates the object on <see cref="Show"/> and deactivates it once
    /// <see cref="Hide"/> has finished. Where it rests when shown is wherever the panel sits in the editor.
    /// Clicks are blocked (via the <see cref="CanvasGroup"/>) while it moves.
    /// <para>Only the most recently shown panel takes clicks: panels opened earlier and still shown stop blocking
    /// raycasts until the ones above them are hidden, so a menu opened over another is the only one interactable.
    /// A panel with Hides Panels Below goes further: it hides the panels already shown while it is open and shows
    /// them again when it hides.</para>
    /// <para>An optional Close Button is also pressed by back (Escape) while this is the top panel. Back never
    /// reaches a panel below the top one, and does nothing when the top panel has no Close Button.</para>
    /// <para>With Is Menu off the panel is a HUD piece: it only slides, and none of the menu rules above apply.</para>
    /// <para>Code that may or may not have a MenuPanel on its object can use <see cref="SetShown"/> and
    /// <see cref="GetShown"/>, which fall back to SetActive.</para>
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class MenuPanel : MonoBehaviour
    {
        /// <summary>The canvas edge a panel slides in from and back out to.</summary>
        public enum Edge
        {
            Bottom,
            Top,
            Left,
            Right,
        }

        [Tooltip("The canvas edge the panel slides in from and back out to.")]
        [SerializeField] private Edge slideFrom = Edge.Bottom;

        [Min(0f)]
        [Tooltip("Seconds to slide in or out. 0 shows and hides instantly.")]
        [SerializeField] private float duration = 0.35f;

        [Min(0f)]
        [Tooltip("Seconds to wait out of view before sliding in, e.g. on a button that should follow its panel in. Hiding isn't delayed.")]
        [SerializeField] private float showDelay;

        [Tooltip("Progress over time (0 to 1) when sliding in. The default eases out.")]
        [SerializeField] private AnimationCurve showCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 2f), new Keyframe(1f, 1f, 0f, 0f));

        [Tooltip("Progress over time (0 to 1) when sliding out. The default eases in.")]
        [SerializeField] private AnimationCurve hideCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 0f));

        [Min(0f)]
        [Tooltip("How far past the canvas edge the panel's far side goes when hidden, in the parent's units. Raise it if shadows or outlines peek in.")]
        [SerializeField] private float extraDistance = 0.5f;

        [Tooltip("Animate with unscaled time, so it still moves while the game is paused.")]
        [SerializeField] private bool useUnscaledTime = true;

        [Tooltip("Off for HUD pieces that slide in and out but aren't menus (e.g. the swap counter): they don't block game input, stack with menus, get hidden by Hides Panels Below or answer back, and take clicks whenever they're not sliding.")]
        [SerializeField] private bool isMenu = true;

        [Tooltip("While this panel is active, IsInputBlocked is true, so gameplay input (e.g. board swaps) can ignore the pointer. Ignored when Is Menu is off.")]
        [SerializeField] private bool blocksGameInput = true;

        [Tooltip("Optional. The menu's close button. Back (Escape) presses it while this is the top panel. Leave empty on screens back shouldn't close, e.g. ones whose only way out skips something.")]
        [SerializeField] private Button closeButton;

        [Tooltip("Hide this panel when the Close Button is clicked. Turn off if a script already closes the menu from that button and needs to do more than hide it.")]
        [SerializeField] private bool closeButtonHides = true;

        [Tooltip("Hide the panels already shown when this one shows, and show them again when it hides, e.g. on the deck menu so it replaces the reward screen while open.")]
        [SerializeField] private bool hidesPanelsBelow;

        private static readonly Vector3[] Corners = new Vector3[4];
        private static readonly HashSet<MenuPanel> Blocking = new HashSet<MenuPanel>();

        // Shown panels in the order they were shown; only the last one takes clicks.
        private static readonly List<MenuPanel> Stack = new List<MenuPanel>();

        // Covered panels aren't shown again while the game shuts down.
        private static bool quitting;

        // The frame back last closed a menu, so one press can't close the panel that comes up underneath as well.
        private static int lastBackFrame = -1;

        /// <summary>True while any active panel with Blocks Game Input is open (including while it slides). Gameplay input should check it.</summary>
        public static bool IsInputBlocked => Blocking.Count > 0;

        // Static state survives entering Play mode when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Blocking.Clear();
            Stack.Clear();
            quitting = false;
            lastBackFrame = -1;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        private static void OnQuitting() => quitting = true;

        private RectTransform rect;
        private CanvasGroup group;
        private Vector2 shownPosition;
        private bool hasShownPosition;
        private Coroutine slide;
        private Action pendingHidden;

        // MenuPanels above this one, whose slides this one cancels out so it only moves its own way.
        private readonly List<MenuPanel> parentPanels = new List<MenuPanel>();

        // Panels this one hid on showing (Hides Panels Below), shown again when it hides; and the panel hiding this one.
        private readonly List<MenuPanel> covered = new List<MenuPanel>();
        private MenuPanel coveredBy;
        private InputManager subscribedInput;

        /// <summary>True from <see cref="Show"/> until <see cref="Hide"/>, including while sliding in. False while covered.</summary>
        public bool IsShown { get; private set; }

        /// <summary>True while hidden by a panel with Hides Panels Below, which will show this one again when it hides.</summary>
        public bool IsCovered => coveredBy != null;

        public bool IsAnimating => slide != null;

        /// <summary>The canvas edge the panel slides in from and back out to. A change takes effect from the next show or hide.</summary>
        public Edge SlideFrom
        {
            get => slideFrom;
            set => slideFrom = value;
        }

        /// <summary>The menu's close button, pressed by back while this is the top panel. May be null.</summary>
        public Button CloseButton
        {
            get => closeButton;
            set
            {
                if (closeButton == value) return;
                if (isActiveAndEnabled && closeButton != null) closeButton.onClick.RemoveListener(OnCloseClicked);
                closeButton = value;
                if (isActiveAndEnabled && closeButton != null) closeButton.onClick.AddListener(OnCloseClicked);
            }
        }

        /// <summary>True while this is the most recently shown panel still shown, the only one that takes clicks.</summary>
        public bool IsTopmost => Stack.Count > 0 && Stack[Stack.Count - 1] == this;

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
            if (isMenu && blocksGameInput) Blocking.Add(this);
            BringToFront();

            if (!isMenu) return;
            if (closeButton != null) closeButton.onClick.AddListener(OnCloseClicked);
            subscribedInput = InputManager.instance;
            if (subscribedInput != null) subscribedInput.BackPressed += OnBackPressed;
        }

        private void OnDisable()
        {
            // Deactivated from outside (or by a scene unload): stop where it is; the pending callback is dropped.
            Blocking.Remove(this);
            if (closeButton != null) closeButton.onClick.RemoveListener(OnCloseClicked);
            if (subscribedInput != null) subscribedInput.BackPressed -= OnBackPressed;
            subscribedInput = null;
            RemoveFromStack();
            RestoreCovered();
            StopAnimation();
            pendingHidden = null;
            if (group != null) group.blocksRaycasts = true;
            if (hasShownPosition) rect.anchoredPosition = shownPosition;
            IsShown = false;
        }

        /// <summary>
        /// Activates the panel and slides it in from past the <see cref="SlideFrom"/> edge of the canvas. Cancels a
        /// hide in progress, whose callback is then not called. A covered panel shows on top and is no longer covered.
        /// </summary>
        public void Show()
        {
            Uncover();
            ShowInternal();
        }

        private void ShowInternal()
        {
            CacheComponents();
            pendingHidden = null;
            if (gameObject.activeSelf && IsShown) // Already shown or sliding in.
            {
                BringToFront();
                return;
            }

            bool wasVisible = gameObject.activeSelf && IsAnimating; // Mid-hide: slide back from where it is.
            if (isMenu && hidesPanelsBelow) CoverShownPanels();
            IsShown = true;
            gameObject.SetActive(true);
            BringToFront(); // OnEnable doesn't run when reversing a hide in progress.

            RefreshParentPanels();
            if (!wasVisible) rect.anchoredPosition = HiddenPosition() - ParentOffset();
            // Reversing a hide slides straight back; only a show from hidden waits.
            float delay = wasVisible ? 0f : showDelay;
            if ((duration <= 0f && delay <= 0f) || !isActiveAndEnabled)
            {
                Finish(true);
                return;
            }
            Animate(shownPosition, showCurve, true, delay);
        }

        /// <summary>
        /// Slides the panel out past the <see cref="SlideFrom"/> edge of the canvas, then deactivates it and calls <paramref name="onHidden"/> (unless
        /// <see cref="Show"/> is called first). Already hidden: calls back straight away. A covered panel stays hidden
        /// and is no longer covered.
        /// </summary>
        public void Hide(Action onHidden = null)
        {
            Uncover();
            HideInternal(onHidden);
        }

        private void HideInternal(Action onHidden)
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
            RemoveFromStack(); // The panel below takes clicks again as this one starts sliding out.
            RestoreCovered();
            RefreshParentPanels();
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
            Uncover();
            RestoreCovered();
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

        /// <summary>
        /// Whether <paramref name="target"/> is shown (or showing): its MenuPanel's <see cref="IsShown"/>, also true while
        /// it is <see cref="IsCovered"/> (only out of the way for now); otherwise activeSelf.
        /// </summary>
        public static bool GetShown(GameObject target)
        {
            if (target == null) return false;
            if (target.TryGetComponent(out MenuPanel panel)) return panel.IsCovered || (panel.gameObject.activeSelf && panel.IsShown);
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

        /// <summary>
        /// The anchored position that puts the whole panel just past the <see cref="SlideFrom"/> edge of the root
        /// canvas, as if every <see cref="MenuPanel"/> above it were at rest (subtract <see cref="ParentOffset"/> to place it).
        /// </summary>
        private Vector2 HiddenPosition()
        {
            Canvas canvas = GetComponentInParent<Canvas>(true);
            RectTransform parent = rect.parent as RectTransform;
            if (canvas == null || parent == null) return shownPosition;

            // The canvas bounds in the parent's space, with the parent panels at rest.
            RectTransform root = (RectTransform)canvas.rootCanvas.transform;
            root.GetWorldCorners(Corners);
            Vector2 a = parent.InverseTransformPoint(Corners[0]);
            Vector2 b = parent.InverseTransformPoint(Corners[2]);
            Vector2 offset = ParentOffset();
            Vector2 canvasMin = Vector2.Min(a, b) + offset;
            Vector2 canvasMax = Vector2.Max(a, b) + offset;

            // The panel's bounds when shown, in the parent's space (it may be mid-slide right now).
            Vector2 shownLocal = (Vector2)rect.localPosition + (shownPosition - rect.anchoredPosition);
            Rect r = rect.rect;
            Vector2 scale = rect.localScale;
            Vector2 shownMin = shownLocal + Vector2.Scale(r.min, scale);
            Vector2 shownMax = shownLocal + Vector2.Scale(r.max, scale);

            switch (slideFrom)
            {
                case Edge.Top:
                    return shownPosition + new Vector2(0f, Mathf.Max(0f, canvasMax.y - shownMin.y) + extraDistance);
                case Edge.Left:
                    return shownPosition - new Vector2(Mathf.Max(0f, shownMax.x - canvasMin.x) + extraDistance, 0f);
                case Edge.Right:
                    return shownPosition + new Vector2(Mathf.Max(0f, canvasMax.x - shownMin.x) + extraDistance, 0f);
                default:
                    return shownPosition - new Vector2(0f, Mathf.Max(0f, shownMax.y - canvasMin.y) + extraDistance);
            }
        }

        private void Animate(Vector2 target, AnimationCurve curve, bool showing, float delay = 0f)
        {
            StopAnimation();
            group.blocksRaycasts = false;
            // Positions in the slide are as if the parent panels were at rest; ParentOffset is taken off each frame.
            slide = StartCoroutine(Slide(rect.anchoredPosition + ParentOffset(), target, curve, showing, delay));
        }

        private IEnumerator Slide(Vector2 from, Vector2 to, AnimationCurve curve, bool showing, float delay)
        {
            if (delay > 0f)
            {
                // Kept just out of view while waiting, also if a parent panel is still sliding, and starts from there.
                float waited = 0f;
                while (waited < delay)
                {
                    rect.anchoredPosition = HiddenPosition() - ParentOffset();
                    yield return null;
                    waited += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                }
                from = HiddenPosition();
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                float t = curve != null ? curve.Evaluate(Mathf.Clamp01(elapsed / duration)) : elapsed / duration;
                rect.anchoredPosition = Vector2.LerpUnclamped(from, to, t) - ParentOffset();
            }

            // Arrived before a parent panel: held still until it arrives too, so it doesn't then ride along with it.
            while (showing && ParentAnimating())
            {
                rect.anchoredPosition = to - ParentOffset();
                yield return null;
            }

            slide = null;
            Finish(showing);
        }

        private void RefreshParentPanels()
        {
            parentPanels.Clear();
            if (transform.parent != null) transform.parent.GetComponentsInParent(true, parentPanels);
        }

        /// <summary>
        /// How far the <see cref="MenuPanel"/>s above this one are from where they rest, in this panel's parent's
        /// space. Taking it off keeps this panel's slide in its own direction while they slide too.
        /// </summary>
        private Vector2 ParentOffset()
        {
            Transform parent = rect.parent;
            if (parent == null || parentPanels.Count == 0) return Vector2.zero;

            Vector3 world = Vector3.zero;
            foreach (MenuPanel panel in parentPanels)
            {
                if (panel == null || !panel.hasShownPosition || panel.rect.parent == null) continue;
                world += panel.rect.parent.TransformVector(panel.rect.anchoredPosition - panel.shownPosition);
            }
            return parent.InverseTransformVector(world);
        }

        private bool ParentAnimating()
        {
            foreach (MenuPanel panel in parentPanels)
            {
                if (panel != null && panel.IsAnimating) return true;
            }
            return false;
        }

        private void Finish(bool showing)
        {
            StopAnimation();
            ApplyRaycasts();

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

        private void OnCloseClicked()
        {
            // Skipped if a script on the same button has already hidden it, so its own Hide callback isn't dropped.
            if (closeButtonHides && IsShown) Hide();
        }

        /// <summary>Back presses the Close Button, only on the top panel and only when it could be clicked.</summary>
        private void OnBackPressed()
        {
            if (lastBackFrame == Time.frameCount) return;
            if (!IsTopmost || IsAnimating || closeButton == null) return;
            if (!closeButton.isActiveAndEnabled || !closeButton.IsInteractable()) return;

            lastBackFrame = Time.frameCount;
            closeButton.onClick.Invoke();
        }

        /// <summary>Hides every other panel shown right now, to show them again in <see cref="RestoreCovered"/>.</summary>
        private void CoverShownPanels()
        {
            // Copied first: hiding a panel takes it off the stack.
            List<MenuPanel> below = new List<MenuPanel>(Stack);
            foreach (MenuPanel panel in below)
            {
                if (panel == null || panel == this || !panel.IsShown) continue;
                panel.coveredBy = this;
                covered.Add(panel);
                panel.HideInternal(null);
            }
        }

        /// <summary>Shows the panels this one covered again, in the order they were shown.</summary>
        private void RestoreCovered()
        {
            if (covered.Count == 0) return;

            List<MenuPanel> restore = new List<MenuPanel>(covered);
            covered.Clear();
            foreach (MenuPanel panel in restore)
            {
                // Skipped if destroyed, or shown or hidden by other code since (which uncovers it).
                if (panel == null || panel.coveredBy != this) continue;
                panel.coveredBy = null;
                // Not while the game quits or the panel's scene unloads, when it is about to be destroyed anyway.
                if (quitting || !panel.gameObject.scene.isLoaded) continue;
                panel.ShowInternal();
            }
        }

        /// <summary>Called when other code shows or hides this panel, which takes over from whoever covered it.</summary>
        private void Uncover()
        {
            if (coveredBy == null) return;
            coveredBy.covered.Remove(this);
            coveredBy = null;
        }

        private void BringToFront()
        {
            if (!isMenu)
            {
                ApplyRaycasts();
                return;
            }

            Stack.Remove(this);
            Stack.Add(this);
            RefreshStack();
        }

        private void RemoveFromStack()
        {
            if (Stack.Remove(this)) RefreshStack();
        }

        private static void RefreshStack()
        {
            Stack.RemoveAll(panel => panel == null);
            foreach (MenuPanel panel in Stack)
            {
                panel.ApplyRaycasts();
            }
        }

        /// <summary>Takes clicks only when resting (not sliding) and, for a menu, on top of every other shown panel.</summary>
        private void ApplyRaycasts()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group == null) return;
            group.blocksRaycasts = !IsAnimating && (!isMenu || IsTopmost);
        }

        private void StopAnimation()
        {
            if (slide == null) return;
            StopCoroutine(slide);
            slide = null;
        }
    }
}
