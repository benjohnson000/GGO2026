using System;
using System.Collections.Generic;
using benjohnson;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// Lets the player choose one tile colour, one button per colour (set up in the inspector), e.g. for Recolor.
    /// Cancel backs out.
    /// </summary>
    public class ColourPickerScreen : MonoBehaviour
    {
        [Serializable]
        private class ColourButton
        {
            [SerializeField] private TileColour colour = TileColour.Red;
            [SerializeField] private Button button;

            public TileColour Colour => colour;
            public Button Button => button;
        }

        [Tooltip("The panel shown and hidden. Hidden on Awake. Must not be this object, which needs to stay active.")]
        [SerializeField] private GameObject panel;

        [SerializeField] private TMP_Text titleText;

        [Tooltip("One button per colour the player can choose.")]
        [SerializeField] private List<ColourButton> colourButtons = new List<ColourButton>();

        [SerializeField] private Button cancelButton;

        // One per colour button, kept so OnDisable can remove the same delegates.
        private readonly List<UnityAction> listeners = new List<UnityAction>();
        private Action<TileColour?> picked;

        private void Awake()
        {
            if (panel == null || cancelButton == null || colourButtons.Count == 0)
            {
                Debug.LogError($"{name}: ColourPickerScreen needs Panel, Cancel Button and at least one Colour Button assigned.", this);
            }
            if (panel == gameObject)
            {
                Debug.LogError($"{name}: Panel must be a child, not the ColourPickerScreen object itself, or it can't reopen.", this);
            }
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable()
        {
            listeners.Clear();
            foreach (ColourButton entry in colourButtons)
            {
                TileColour colour = entry.Colour;
                UnityAction listener = () => Close(colour);
                listeners.Add(listener);
                if (entry.Button != null) entry.Button.onClick.AddListener(listener);
            }
            if (cancelButton != null) cancelButton.onClick.AddListener(OnCancelClicked);
        }

        private void OnDisable()
        {
            for (int i = 0; i < colourButtons.Count && i < listeners.Count; i++)
            {
                if (colourButtons[i].Button != null) colourButtons[i].Button.onClick.RemoveListener(listeners[i]);
            }
            listeners.Clear();
            if (cancelButton != null) cancelButton.onClick.RemoveListener(OnCancelClicked);
        }

        /// <summary>Opens the picker; once the panel has hidden, calls <paramref name="onPicked"/> with the colour chosen, or null when cancelled.</summary>
        public void Show(string title, Action<TileColour?> onPicked)
        {
            picked = onPicked;
            if (titleText != null) titleText.text = title;
            MenuPanel.SetShown(panel, true);
        }

        private void OnCancelClicked()
        {
            Close(null);
        }

        private void Close(TileColour? colour)
        {
            Action<TileColour?> callback = picked;
            picked = null;
            if (callback == null) return;
            MenuPanel.SetShown(panel, false, () => callback(colour));
        }
    }
}
