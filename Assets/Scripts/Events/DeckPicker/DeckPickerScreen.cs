using System;
using System.Collections.Generic;
using benjohnson;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// Shows every copy in the deck (sorted like the deck menu) and lets the player select up to a number of them,
    /// e.g. to remove or recolour. Confirm returns the selected copies' deck positions; Cancel returns null.
    /// </summary>
    public class DeckPickerScreen : MonoBehaviour
    {
        [Tooltip("The panel shown and hidden. Hidden on Awake. Must not be this object, which needs to stay active.")]
        [SerializeField] private GameObject panel;

        [SerializeField] private TMP_Text titleText;

        [Tooltip("Parent for the tiles (with a grid layout).")]
        [SerializeField] private Transform layoutRoot;

        [SerializeField] private DeckPickerItemView itemPrefab;

        [Tooltip("Confirms the selection. Only clickable with at least one tile selected.")]
        [SerializeField] private Button confirmButton;

        [Tooltip("Optional. The confirm button's label.")]
        [SerializeField] private TMP_Text confirmLabel;

        [Tooltip("Confirm label. {0} is the action (e.g. Remove), {1} the tiles selected, {2} the most allowed.")]
        [SerializeField] private string confirmFormat = "{0} ({1}/{2})";

        [Tooltip("Backs out without picking.")]
        [SerializeField] private Button cancelButton;

        private readonly List<DeckPickerItemView> items = new List<DeckPickerItemView>();
        private readonly List<DeckPickerItemView> selection = new List<DeckPickerItemView>();
        private Action<List<int>> picked;
        private int maxPicks;
        private string confirmText;

        private void Awake()
        {
            if (panel == null || layoutRoot == null || itemPrefab == null || confirmButton == null || cancelButton == null)
            {
                Debug.LogError($"{name}: DeckPickerScreen needs Panel, Layout Root, Item Prefab, Confirm Button and Cancel Button assigned.", this);
            }
            if (panel == gameObject)
            {
                Debug.LogError($"{name}: Panel must be a child, not the DeckPickerScreen object itself, or it can't reopen.", this);
            }
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (confirmButton != null) confirmButton.onClick.AddListener(OnConfirmClicked);
            if (cancelButton != null) cancelButton.onClick.AddListener(OnCancelClicked);
        }

        private void OnDisable()
        {
            if (confirmButton != null) confirmButton.onClick.RemoveListener(OnConfirmClicked);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(OnCancelClicked);
        }

        private void OnDestroy()
        {
            ClearItems();
        }

        /// <summary>
        /// Opens the picker on <paramref name="deck"/>'s copies that <paramref name="filter"/> accepts (all when null).
        /// Once the panel has hidden, calls <paramref name="onPicked"/> with the selected copies' positions in
        /// <see cref="Deck.Tiles"/>, or null when cancelled.
        /// </summary>
        public void Show(Deck deck, string title, int maxSelected, Predicate<TileDataSO> filter, string confirmAction, Action<List<int>> onPicked)
        {
            ClearItems();
            picked = onPicked;
            maxPicks = Mathf.Max(1, maxSelected);
            confirmText = confirmAction;
            if (titleText != null) titleText.text = title;

            if (deck != null && itemPrefab != null && layoutRoot != null)
            {
                List<int> order = new List<int>();
                for (int i = 0; i < deck.Count; i++)
                {
                    TileDataSO tile = deck.Tiles[i];
                    if (tile != null && (filter == null || filter(tile))) order.Add(i);
                }
                // Like the deck menu; equal tiles keep deck order.
                order.Sort((a, b) =>
                {
                    int byTile = DeckScreen.CompareTiles(deck.Tiles[a], deck.Tiles[b]);
                    return byTile != 0 ? byTile : a.CompareTo(b);
                });

                foreach (int index in order)
                {
                    DeckPickerItemView item = Instantiate(itemPrefab, layoutRoot);
                    item.Bind(deck.Tiles[index], index, OnItemClicked);
                    items.Add(item);
                }
            }

            RefreshConfirm();
            MenuPanel.SetShown(panel, true);
        }

        private void OnItemClicked(DeckPickerItemView item)
        {
            if (item.Selected)
            {
                item.Selected = false;
                selection.Remove(item);
            }
            else
            {
                // At the limit, the oldest selection makes way, so a full selection can still be changed with one click.
                if (selection.Count >= maxPicks)
                {
                    selection[0].Selected = false;
                    selection.RemoveAt(0);
                }
                item.Selected = true;
                selection.Add(item);
            }
            RefreshConfirm();
        }

        private void OnConfirmClicked()
        {
            if (selection.Count == 0) return;

            List<int> indices = new List<int>(selection.Count);
            foreach (DeckPickerItemView item in selection) indices.Add(item.DeckIndex);
            Close(indices);
        }

        private void OnCancelClicked()
        {
            Close(null);
        }

        private void Close(List<int> result)
        {
            Action<List<int>> callback = picked;
            picked = null;
            if (callback == null) return;

            MenuPanel.SetShown(panel, false, () =>
            {
                ClearItems();
                callback(result);
            });
        }

        private void RefreshConfirm()
        {
            if (confirmButton != null) confirmButton.interactable = selection.Count > 0;
            if (confirmLabel != null) confirmLabel.text = string.Format(confirmFormat, confirmText, selection.Count, maxPicks);
        }

        private void ClearItems()
        {
            selection.Clear();
            foreach (DeckPickerItemView item in items)
            {
                if (item == null) continue;
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
            items.Clear();
        }
    }
}
