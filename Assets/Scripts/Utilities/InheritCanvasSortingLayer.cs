using UnityEngine;

namespace benjohnson
{
    /// <summary>
    /// Copies the sorting layer of the nearest parent Canvas onto this nested Canvas.
    /// A nested Canvas with Override Sorting enabled falls back to the Default sorting layer,
    /// and the Inspector does not expose the field for nested canvases.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class InheritCanvasSortingLayer : MonoBehaviour
    {
        private Canvas canvas;

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
        }

        private void OnEnable()
        {
            Sync();
        }

        private void OnTransformParentChanged()
        {
            Sync();
        }

        private void Sync()
        {
            if (transform.parent == null) return;

            Canvas parentCanvas = transform.parent.GetComponentInParent<Canvas>();
            if (parentCanvas == null) return;

            canvas.sortingLayerID = parentCanvas.sortingLayerID;
        }
    }
}
