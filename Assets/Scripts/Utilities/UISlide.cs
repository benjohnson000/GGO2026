using System.Collections;
using UnityEngine;

namespace benjohnson
{
    /// <summary>
    /// Coroutine helpers that slide a UI element (its anchored position) while fading it (a <see cref="CanvasGroup"/>),
    /// for menu pieces that animate in and out one after another. Run them with the owner's StartCoroutine. They use
    /// unscaled time, like <see cref="MenuPanel"/>. If the element sits in an active layout group, turn the group off
    /// first, or the layout may put it back mid-slide.
    /// </summary>
    public static class UISlide
    {
        /// <summary>The element's <see cref="CanvasGroup"/>, added if it has none.</summary>
        public static CanvasGroup GetGroup(Component target)
        {
            if (!target.TryGetComponent(out CanvasGroup group)) group = target.gameObject.AddComponent<CanvasGroup>();
            return group;
        }

        /// <summary>
        /// Puts <paramref name="rect"/> at <paramref name="rest"/> + <paramref name="offset"/>, invisible and not taking
        /// clicks, ready for <see cref="In"/>.
        /// </summary>
        public static void SetHidden(RectTransform rect, Vector2 rest, Vector2 offset)
        {
            rect.anchoredPosition = rest + offset;
            CanvasGroup group = GetGroup(rect);
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        /// <summary>Puts <paramref name="rect"/> at <paramref name="rest"/>, fully visible and taking clicks.</summary>
        public static void SetShown(RectTransform rect, Vector2 rest)
        {
            rect.anchoredPosition = rest;
            CanvasGroup group = GetGroup(rect);
            group.alpha = 1f;
            group.blocksRaycasts = true;
        }

        /// <summary>
        /// Slides <paramref name="rect"/> from where it is to <paramref name="rest"/> and fades it in, over
        /// <paramref name="duration"/> seconds along <paramref name="curve"/> (linear when null). It takes clicks once
        /// it arrives.
        /// </summary>
        public static IEnumerator In(RectTransform rect, Vector2 rest, float duration, AnimationCurve curve)
        {
            CanvasGroup group = GetGroup(rect);
            group.blocksRaycasts = false;
            yield return Move(rect, group, rest, 1f, duration, curve);
            if (rect != null) SetShown(rect, rest);
        }

        /// <summary>
        /// Slides <paramref name="rect"/> from where it is to <paramref name="rest"/> + <paramref name="offset"/> and
        /// fades it out, over <paramref name="duration"/> seconds along <paramref name="curve"/> (linear when null). It
        /// stops taking clicks straight away.
        /// </summary>
        public static IEnumerator Out(RectTransform rect, Vector2 rest, Vector2 offset, float duration, AnimationCurve curve)
        {
            CanvasGroup group = GetGroup(rect);
            group.blocksRaycasts = false;
            yield return Move(rect, group, rest + offset, 0f, duration, curve);
        }

        private static IEnumerator Move(RectTransform rect, CanvasGroup group, Vector2 to, float toAlpha, float duration, AnimationCurve curve)
        {
            Vector2 from = rect.anchoredPosition;
            float fromAlpha = group.alpha;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                // The element may be destroyed mid-slide, e.g. with its scene.
                if (rect == null) yield break;

                float t = elapsed / duration;
                float eased = curve != null ? curve.Evaluate(t) : t;
                rect.anchoredPosition = Vector2.LerpUnclamped(from, to, eased);
                group.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }

            if (rect == null) yield break;
            rect.anchoredPosition = to;
            group.alpha = toAlpha;
        }
    }
}
