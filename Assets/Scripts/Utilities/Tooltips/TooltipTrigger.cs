using UnityEngine;
using UnityEngine.EventSystems;

namespace benjohnson
{
    /// <summary>
    /// Shows a tooltip while the pointer is over this UI object (any raycast-target Graphic on it or its children).
    /// The content comes from an <see cref="ITooltipSource"/> on the same object, or one given with <see cref="SetSource"/>.
    /// The tooltip opens next to this object's rect.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private ITooltipSource source;
        private bool hovered;

        /// <summary>Uses <paramref name="newSource"/> instead of the one found on this object.</summary>
        public void SetSource(ITooltipSource newSource)
        {
            if (newSource == source) return;

            if (hovered) HideTooltip();
            source = newSource;
            if (hovered) ShowTooltip();
        }

        private void Awake()
        {
            if (source == null) source = GetComponent<ITooltipSource>();
        }

        private void OnDisable()
        {
            // Covers the object being hidden or destroyed under the pointer, which sends no exit event.
            if (hovered) HideTooltip();
            hovered = false;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            ShowTooltip();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            HideTooltip();
        }

        private void ShowTooltip()
        {
            if (source == null || TooltipController.instance == null) return;
            TooltipController.instance.Show(source, (RectTransform)transform);
        }

        private void HideTooltip()
        {
            if (source == null || TooltipController.instance == null) return;
            TooltipController.instance.Hide(source);
        }
    }
}
