using TMPro;
using UnityEngine;

namespace ggo2026
{
    /// <summary>A tile drawn in UI (<see cref="TileImage"/>) with a count badge, e.g. one entry in the deck menu. Goes on the root of the TileView prefab.</summary>
    public class TileCountView : MonoBehaviour
    {
        [SerializeField] private TileImage tileImage;

        [Tooltip("Optional. The count badge's text.")]
        [SerializeField] private TMP_Text countText;

        [Tooltip("Optional. Hidden when the count is 1 and Hide Single Count is on; defaults to the count text's object.")]
        [SerializeField] private GameObject countRoot;

        [Tooltip("Format for the count; {0} is the number.")]
        [SerializeField] private string countFormat = "x{0}";

        [Tooltip("Hide the badge for a single copy.")]
        [SerializeField] private bool hideSingleCount;

        public TileDataSO Data { get; private set; }

        /// <summary>Shows <paramref name="data"/> with <paramref name="count"/> on the badge.</summary>
        public void Show(TileDataSO data, int count)
        {
            Data = data;
            if (tileImage != null) tileImage.Show(data);

            GameObject badge = countRoot != null ? countRoot : countText != null ? countText.gameObject : null;
            if (badge != null) badge.SetActive(!(hideSingleCount && count == 1));
            if (countText != null) countText.text = string.Format(countFormat, count);
        }
    }
}
