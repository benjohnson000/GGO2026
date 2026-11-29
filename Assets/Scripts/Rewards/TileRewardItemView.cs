using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// One card on the <see cref="TileChoiceScreen"/>: the reward tile and its count, and the plain tiles that come with
    /// it. Clicking it picks the offer. Goes on the root of the TileRewardItem prefab.
    /// </summary>
    public class TileRewardItemView : MonoBehaviour
    {
        [SerializeField] private Button button;

        [Tooltip("Draws the reward tile (e.g. tile1).")]
        [SerializeField] private TileImage rewardTile;

        [Tooltip("Copies of the reward tile, e.g. tile1's TextBox (Small) text.")]
        [SerializeField] private TMP_Text rewardCount;

        [Tooltip("Draws the plain tile (e.g. tile2).")]
        [SerializeField] private TileImage plainTile;

        [Tooltip("Copies of the plain tile, e.g. tile2's TextBox (Small) text.")]
        [SerializeField] private TMP_Text plainCount;

        [Tooltip("Optional. Hidden when the offer has no plain tiles; defaults to the plain tile's object.")]
        [SerializeField] private GameObject plainRoot;

        [Tooltip("Format for both counts; {0} is the number.")]
        [SerializeField] private string countFormat = "+{0}";

        private Action<TileRewardItemView> clicked;

        public TileRewardOffer Offer { get; private set; }

        /// <summary>World position of the reward tile, where its flight to the deck starts.</summary>
        public Vector3 RewardTileOrigin => rewardTile != null ? rewardTile.transform.position : transform.position;

        /// <summary>World position of the plain tile, where its flight to the deck starts.</summary>
        public Vector3 PlainTileOrigin => plainTile != null ? plainTile.transform.position : transform.position;

        /// <summary>Shows <paramref name="offer"/> and calls <paramref name="onClicked"/> with this card when it is clicked.</summary>
        public void Bind(TileRewardOffer offer, Action<TileRewardItemView> onClicked)
        {
            Offer = offer;
            clicked = onClicked;

            if (rewardTile != null) rewardTile.Show(offer.Tile);
            if (rewardCount != null) rewardCount.text = string.Format(countFormat, offer.Count);

            GameObject plain = plainRoot != null ? plainRoot : plainTile != null ? plainTile.gameObject : null;
            if (plain != null) plain.SetActive(offer.HasPlainTiles);
            if (!offer.HasPlainTiles) return;

            if (plainTile != null) plainTile.Show(offer.PlainTile);
            if (plainCount != null) plainCount.text = string.Format(countFormat, offer.PlainCount);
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
