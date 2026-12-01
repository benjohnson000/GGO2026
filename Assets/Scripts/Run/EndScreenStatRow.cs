using TMPro;
using UnityEngine;

namespace ggo2026
{
    /// <summary>One stat row on the <see cref="EndScreen"/>: a label and a value. Copied from the screen's row template.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class EndScreenStatRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private TMP_Text valueText;

        private CanvasGroup group;

        /// <summary>Fades the whole row, for the reveal.</summary>
        public CanvasGroup Group => group != null ? group : group = GetComponent<CanvasGroup>();

        public void Set(string label, string value)
        {
            if (labelText != null) labelText.text = label;
            if (valueText != null) valueText.text = value;
        }
    }
}
