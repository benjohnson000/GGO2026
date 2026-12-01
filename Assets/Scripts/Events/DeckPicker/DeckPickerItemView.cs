using System;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// One copy of a tile in the <see cref="DeckPickerScreen"/>. Clicking it selects or deselects it. Goes on the root
    /// of the DeckPickerItem prefab.
    /// </summary>
    public class DeckPickerItemView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TileImage tileImage;

        [Tooltip("Shown while the tile is selected, e.g. a highlight frame or a tick.")]
        [SerializeField] private GameObject selectedMark;

        private Action<DeckPickerItemView> clicked;
        private bool selected;

        /// <summary>The copy's position in <see cref="Deck.Tiles"/>.</summary>
        public int DeckIndex { get; private set; }

        public bool Selected
        {
            get => selected;
            set
            {
                selected = value;
                if (selectedMark != null) selectedMark.SetActive(value);
            }
        }

        /// <summary>Shows the copy at <paramref name="deckIndex"/> and calls <paramref name="onClicked"/> with this item when it is clicked.</summary>
        public void Bind(TileDataSO data, int deckIndex, Action<DeckPickerItemView> onClicked)
        {
            DeckIndex = deckIndex;
            clicked = onClicked;
            if (tileImage != null) tileImage.Show(data);
            Selected = false;
        }

        private void OnEnable()
        {
            if (button != null) button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            if (button != null) button.onClick.RemoveListener(OnClicked);
        }

        private void OnClicked()
        {
            clicked?.Invoke(this);
        }
    }
}
