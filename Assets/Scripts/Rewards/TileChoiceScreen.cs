using System;
using System.Collections.Generic;
using benjohnson;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// The pick-3 screen: one <see cref="TileRewardItemView"/> card per offer. Clicking a card picks it; Skip closes the
    /// screen without picking, so the reward stays in the list. Hides the reward list while open. Assign it to the
    /// <see cref="RewardScreen"/>'s Tile Choice Screen field.
    /// </summary>
    public class TileChoiceScreen : MonoBehaviour, ITileChoicePresenter
    {
        [Tooltip("The panel shown and hidden, e.g. Pick3Reward. Hidden on Awake. Must not be this object, which needs to stay active.")]
        [SerializeField] private GameObject panel;

        [Tooltip("Parent for the cards, e.g. LayoutRoot (with a layout group).")]
        [SerializeField] private Transform layoutRoot;

        [SerializeField] private TileRewardItemView itemPrefab;

        [Tooltip("Closes the screen without picking. Give it a MenuPanel (Is Menu off, with a Show Delay) to slide it in after the panel.")]
        [SerializeField] private Button skipButton;

        [Tooltip("Optional. Hidden while this screen is open, e.g. RewardsList.")]
        [SerializeField] private GameObject hideWhileOpen;

        private readonly List<TileRewardItemView> items = new List<TileRewardItemView>();
        private Action<TileChoicePick> picked;
        private bool restoreHidden;
        private MenuPanel skipSlide;

        /// <summary>True while the cards are shown or sliding in.</summary>
        public bool IsOpen => MenuPanel.GetShown(panel);

        private void Awake()
        {
            if (panel == null || layoutRoot == null || itemPrefab == null)
            {
                Debug.LogError($"{name}: TileChoiceScreen needs Panel, Layout Root and Item Prefab assigned.", this);
            }
            if (panel == gameObject)
            {
                Debug.LogError($"{name}: Panel must be a child, not the TileChoiceScreen object itself, or the screen can't reopen.", this);
            }

            if (skipButton != null) skipButton.TryGetComponent(out skipSlide);
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (skipButton != null) skipButton.onClick.AddListener(OnSkipClicked);
        }

        private void OnDisable()
        {
            if (skipButton != null) skipButton.onClick.RemoveListener(OnSkipClicked);
        }

        private void OnDestroy()
        {
            ClearItems();
        }

        public void Show(IReadOnlyList<TileRewardOffer> options, Action<TileChoicePick> onPicked)
        {
            // A choice still open is backed out of first, so its reward isn't left waiting. Its cards go now, since
            // showing again cancels the clean-up a slide-out would have done.
            InvokePicked(null);
            ClearItems();
            picked = onPicked;

            if (options != null && itemPrefab != null && layoutRoot != null)
            {
                foreach (TileRewardOffer offer in options)
                {
                    if (offer == null || offer.Tile == null) continue;
                    TileRewardItemView item = Instantiate(itemPrefab, layoutRoot);
                    item.Bind(offer, OnItemClicked);
                    items.Add(item);
                }
            }

            if (MenuPanel.GetShown(hideWhileOpen))
            {
                MenuPanel.SetShown(hideWhileOpen, false);
                restoreHidden = true;
            }
            // Reset first, so the button slides in again after its delay even if it was left active.
            if (skipSlide != null) skipSlide.HideImmediate();
            MenuPanel.SetShown(panel, true);
            if (skipSlide != null) skipSlide.Show();
        }

        public void Hide()
        {
            picked = null;
            Close(null);
        }

        private void OnItemClicked(TileRewardItemView item)
        {
            Close(new TileChoicePick(item.Offer, item.RewardTileOrigin, item.PlainTileOrigin));
        }

        private void OnSkipClicked()
        {
            Close(null);
        }

        /// <summary>
        /// Hides the screen (the cards are removed once it has slid out), brings the reward list back, then calls back
        /// once with <paramref name="choice"/> (null when nothing was picked).
        /// </summary>
        private void Close(TileChoicePick choice)
        {
            if (restoreHidden) MenuPanel.SetShown(hideWhileOpen, true);
            restoreHidden = false;
            if (skipSlide != null) skipSlide.Hide();
            MenuPanel.SetShown(panel, false, ClearItems);
            InvokePicked(choice);
        }

        private void InvokePicked(TileChoicePick choice)
        {
            Action<TileChoicePick> callback = picked;
            picked = null;
            callback?.Invoke(choice);
        }

        private void ClearItems()
        {
            foreach (TileRewardItemView item in items)
            {
                if (item != null) Destroy(item.gameObject);
            }
            items.Clear();
        }
    }
}
