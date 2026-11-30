using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// One action's icon and number in an <see cref="IntentView"/>, e.g. a sword and "6". The intent view copies its
    /// slot template once per action. Pops in, punches when the action fires and stays dimmed until the next intent.
    /// Its position is where that action's projectile launches from.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class IntentSlotView : MonoBehaviour
    {
        [Tooltip("Gets the action's sprite from the Intent Icons asset.")]
        [SerializeField] private Image icon;

        [Tooltip("Optional. Shows the action's number, e.g. the damage. Hidden for actions without one.")]
        [SerializeField] private TMP_Text amountText;

        private CanvasGroup group;
        private Vector3 restScale = Vector3.one;
        private float currentScale = 1f;
        private Coroutine routine;
        private bool initialised;

        /// <summary>Shows <paramref name="sprite"/> and <paramref name="amount"/> (empty hides the number), fully visible.</summary>
        public void Set(Sprite sprite, string amount)
        {
            Init();
            if (icon != null)
            {
                icon.sprite = sprite;
                icon.enabled = sprite != null;
            }
            if (amountText != null)
            {
                amountText.text = amount;
                amountText.gameObject.SetActive(!string.IsNullOrEmpty(amount));
            }
            group.alpha = 1f;
        }

        /// <summary>Grows in from nothing after <paramref name="delay"/> seconds, swelling by <paramref name="bump"/>.</summary>
        public void PopIn(float delay, float bump, float duration)
        {
            Init();
            SetScale(0f);
            StartAnimation(Animate(delay, 0f, 1f, bump, duration, 1f));
        }

        /// <summary>Swells by <paramref name="bump"/> and back, fading to <paramref name="endAlpha"/> on the way.</summary>
        public void Fire(float bump, float duration, float endAlpha)
        {
            Init();
            StartAnimation(Animate(0f, currentScale, 1f, bump, duration, endAlpha));
        }

        private void Init()
        {
            if (initialised) return;

            initialised = true;
            group = GetComponent<CanvasGroup>();
            restScale = transform.localScale;
        }

        private void OnDisable()
        {
            // Disabling stops coroutines, so jump to the resting size.
            routine = null;
            if (initialised) SetScale(1f);
        }

        private void StartAnimation(IEnumerator animation)
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            if (!isActiveAndEnabled)
            {
                SetScale(1f);
                return;
            }
            routine = StartCoroutine(animation);
        }

        private IEnumerator Animate(float delay, float startScale, float targetScale, float bump, float duration, float endAlpha)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            float startAlpha = group.alpha;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float t = elapsed / duration;
                SetScale(Mathf.SmoothStep(startScale, targetScale, t) + Mathf.Sin(t * Mathf.PI) * bump);
                group.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
                yield return null;
            }

            SetScale(targetScale);
            group.alpha = endAlpha;
            routine = null;
        }

        private void SetScale(float scale)
        {
            currentScale = scale;
            transform.localScale = restScale * scale;
        }
    }
}
