using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace benjohnson
{
    /// <summary>
    /// Shows one tooltip at a time, after a short delay, next to what is hovered. Cards are copies of
    /// <see cref="cardPrefab"/> created as children of this object, so a layout group here arranges them (e.g. a
    /// Vertical Layout Group whose spacing separates the cards). The whole stack is moved beside the hovered rect and
    /// kept inside the canvas. Works on any canvas render mode, including a world-space canvas matched to the camera;
    /// the hovered object may be on another canvas seen by the same camera. Hides when the pointer is pressed.
    /// Subclasses that override Awake MUST call base.Awake().
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class TooltipController : Singleton<TooltipController>
    {
        [SerializeField] private TooltipSettingsSO settings;

        [Tooltip("Copied under this object for each card: the main card first, then one per keyword.")]
        [SerializeField] private TooltipCardView cardPrefab;

        private readonly TooltipContent content = new TooltipContent();
        private readonly List<TooltipCardView> cards = new List<TooltipCardView>();
        private readonly Vector3[] corners = new Vector3[4];

        private RectTransform rect;
        private Canvas canvas;
        private RectTransform canvasRect;
        private CanvasGroup group;
        private InputManager input;
        private Coroutine routine;
        private ITooltipSource current;
        private RectTransform currentAnchor;
        private Bounds anchorBounds;
        private bool usesBounds;
        private bool visible;
        private int shownCards;
        private float lastClosedTime = float.NegativeInfinity;

        private bool IsReady => settings != null && cardPrefab != null && canvas != null;

        /// <summary>The tuning in use, e.g. for sources that colour live numbers. May be null if unassigned.</summary>
        public TooltipSettingsSO Settings => settings;

        protected override void Awake()
        {
            base.Awake();
            if (instance != this) return;

            rect = (RectTransform)transform;
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null)
            {
                canvas = parentCanvas.rootCanvas;
                canvasRect = (RectTransform)canvas.transform;
            }

            if (settings == null || cardPrefab == null)
                Debug.LogError($"{name}: TooltipController needs Settings and Card Prefab assigned, or no tooltips are shown.", this);
            if (canvas == null)
                Debug.LogError($"{name}: TooltipController must be under a Canvas.", this);

            if (!TryGetComponent(out group)) group = gameObject.AddComponent<CanvasGroup>();
            // The tooltip must never take the pointer, or it would hide what it describes and flicker.
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
        }

        // Placed again each frame while shown: the canvas may still settle the cards' layout after Open, and a UI
        // anchor can move (e.g. a status icon shifting along its row). Allocation-free.
        private void LateUpdate()
        {
            if (!visible) return;

            if (!usesBounds && currentAnchor == null)
            {
                Close();
                return;
            }
            Place();
        }

        private void OnDisable()
        {
            if (input != null) input.PointerPressed -= OnPointerPressed;
            input = null;
            Close();
        }

        /// <summary>
        /// Opens <paramref name="source"/>'s tooltip next to <paramref name="anchor"/> once the delay passes,
        /// replacing any other. Does nothing if it is already showing or waiting.
        /// </summary>
        public void Show(ITooltipSource source, RectTransform anchor)
        {
            if (anchor == null) return;
            Show(source, anchor, default);
        }

        /// <summary>
        /// Like <see cref="Show(ITooltipSource, RectTransform)"/>, for something that isn't UI (e.g. a tile sprite):
        /// the tooltip opens next to <paramref name="worldBounds"/>, as seen by the canvas's camera.
        /// </summary>
        public void Show(ITooltipSource source, Bounds worldBounds)
        {
            Show(source, null, worldBounds);
        }

        private void Show(ITooltipSource source, RectTransform anchor, Bounds worldBounds)
        {
            if (source == null || !IsReady) return;
            if (source == current) return;

            bool instant = visible || Time.unscaledTime - lastClosedTime <= settings.SwitchWindow;
            Close();
            current = source;
            currentAnchor = anchor;
            anchorBounds = worldBounds;
            usesBounds = anchor == null;

            if (instant) Open(false);
            else routine = StartCoroutine(OpenAfterDelay());
        }

        /// <summary>Closes the tooltip if it belongs to <paramref name="source"/>, or cancels it if still waiting.</summary>
        public void Hide(ITooltipSource source)
        {
            if (source != null && source == current) Close();
        }

        private void TrySubscribe()
        {
            if (input != null || instance != this) return;

            input = InputManager.instance;
            if (input != null) input.PointerPressed += OnPointerPressed;
        }

        private void OnPointerPressed(Vector2 screenPosition)
        {
            Close();
        }

        private IEnumerator OpenAfterDelay()
        {
            yield return new WaitForSecondsRealtime(settings.ShowDelay);
            routine = null;
            Open(true);
        }

        private void Open(bool fade)
        {
            if (current == null) return;

            // The anchor can be destroyed while waiting (its trigger normally hides the tooltip first).
            if (!usesBounds && currentAnchor == null)
            {
                Close();
                return;
            }

            content.Clear();
            current.BuildTooltip(content);
            BindCards();

            // Twice: with Content Size Fitters nested (text inside a card that fits its children), one pass works out
            // each card's height from its text's previous width, so the stack would be measured at the last tooltip's
            // size. The second pass starts from the widths the first one set.
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            Place();
            visible = true;

            StopRoutine();
            if (fade && settings.FadeDuration > 0f)
            {
                group.alpha = 0f;
                routine = StartCoroutine(FadeIn());
            }
            else
            {
                group.alpha = 1f;
            }
        }

        private void Close()
        {
            StopRoutine();
            if (visible) lastClosedTime = Time.unscaledTime;

            visible = false;
            current = null;
            currentAnchor = null;
            usesBounds = false;
            if (group != null) group.alpha = 0f;
            for (int i = 0; i < cards.Count; i++) cards[i].gameObject.SetActive(false);
            shownCards = 0;
        }

        private void BindCards()
        {
            shownCards = 1 + content.ExtraCount;
            while (cards.Count < shownCards) cards.Add(Instantiate(cardPrefab, rect, false));

            for (int i = 0; i < cards.Count; i++)
            {
                bool used = i < shownCards;
                cards[i].gameObject.SetActive(used);
                if (used) cards[i].Bind(i == 0 ? content.Main : content.GetExtra(i - 1));
            }
        }

        /// <summary>
        /// Moves the stack of cards beside the anchor, top edges level, flipping sides when it doesn't fit and keeping
        /// it inside the canvas. Measures the cards themselves, so it works with any layout on this object. Works in the
        /// root canvas's local space, reaching the anchor through screen space so it can be on any canvas.
        /// </summary>
        private void Place()
        {
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay && cam == null) cam = Camera.main;

            GetAnchorBounds(cam, out Vector2 anchorMin, out Vector2 anchorMax);
            GetCardBounds(out Vector2 stackMin, out Vector2 stackMax);

            Rect bounds = canvasRect.rect;
            Vector2 size = stackMax - stackMin;
            float pad = settings.EdgePadding;

            float right = anchorMax.x + settings.Gap;
            float left = anchorMin.x - settings.Gap - size.x;
            bool fitsRight = right + size.x <= bounds.xMax - pad;
            bool fitsLeft = left >= bounds.xMin + pad;
            bool useRight = settings.PreferRight ? fitsRight || !fitsLeft : !(fitsLeft || !fitsRight);

            float x = Mathf.Clamp(useRight ? right : left, bounds.xMin + pad, bounds.xMax - pad - size.x);
            float top = Mathf.Clamp(anchorMax.y, bounds.yMin + pad + size.y, bounds.yMax - pad);

            // Shift this object by however far the stack's top-left corner is from where it should be.
            Vector3 target = canvasRect.TransformPoint(new Vector3(x, top, 0f));
            Vector3 currentTopLeft = canvasRect.TransformPoint(new Vector3(stackMin.x, stackMax.y, 0f));
            rect.position += target - currentTopLeft;
        }

        private void GetAnchorBounds(Camera cam, out Vector2 min, out Vector2 max)
        {
            if (usesBounds)
            {
                // The rectangle facing the camera; depth doesn't matter once projected.
                Vector3 boundsMin = anchorBounds.min;
                Vector3 boundsMax = anchorBounds.max;
                float z = anchorBounds.center.z;
                corners[0] = new Vector3(boundsMin.x, boundsMin.y, z);
                corners[1] = new Vector3(boundsMin.x, boundsMax.y, z);
                corners[2] = new Vector3(boundsMax.x, boundsMax.y, z);
                corners[3] = new Vector3(boundsMax.x, boundsMin.y, z);
            }
            else
            {
                currentAnchor.GetWorldCorners(corners);
            }

            min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (Vector3 corner in corners)
            {
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, corner);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, cam, out Vector2 local);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
        }

        /// <summary>The rect around every shown card, in the root canvas's local space.</summary>
        private void GetCardBounds(out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < shownCards; i++)
            {
                ((RectTransform)cards[i].transform).GetWorldCorners(corners);
                foreach (Vector3 corner in corners)
                {
                    Vector2 local = canvasRect.InverseTransformPoint(corner);
                    min = Vector2.Min(min, local);
                    max = Vector2.Max(max, local);
                }
            }
        }

        private IEnumerator FadeIn()
        {
            float duration = settings.FadeDuration;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                group.alpha = elapsed / duration;
                yield return null;
            }

            group.alpha = 1f;
            routine = null;
        }

        private void StopRoutine()
        {
            if (routine == null) return;

            StopCoroutine(routine);
            routine = null;
        }
    }
}
