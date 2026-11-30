using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace benjohnson
{
    /// <summary>
    /// One card of the tooltip, on the root of the card prefab. The prefab decides the look and layout; this fills in a
    /// <see cref="TooltipCard"/> and hides the parts it leaves empty.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class TooltipCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;

        [Tooltip("Optional. Hidden when the card has no subtitle.")]
        [SerializeField] private TMP_Text subtitleText;

        [Tooltip("Hidden when the card has no body.")]
        [SerializeField] private TMP_Text bodyText;

        [Tooltip("Optional. Hidden when the card has no icon.")]
        [SerializeField] private Image iconImage;

        public void Bind(TooltipCard card)
        {
            SetText(titleText, card.Title);
            SetText(subtitleText, card.Subtitle);
            SetText(bodyText, card.Body);

            if (iconImage == null) return;

            bool hasIcon = card.Icon != null;
            iconImage.gameObject.SetActive(hasIcon);
            if (!hasIcon) return;

            iconImage.sprite = card.Icon;
            iconImage.color = card.IconColour;
        }

        private static void SetText(TMP_Text label, string value)
        {
            if (label == null) return;

            bool hasText = !string.IsNullOrEmpty(value);
            label.gameObject.SetActive(hasText);
            if (hasText) label.text = value;
        }
    }
}
