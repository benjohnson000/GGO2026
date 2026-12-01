using System;
using benjohnson;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// A panel with a title, an icon, some text and a Continue button, for events that just report what happened
    /// (Rest, Treasure).
    /// </summary>
    public class EventMessageScreen : MonoBehaviour
    {
        [Tooltip("The panel shown and hidden. Hidden on Awake. Must not be this object, which needs to stay active.")]
        [SerializeField] private GameObject panel;

        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;

        [Tooltip("Optional. Hidden when there is no icon.")]
        [SerializeField] private Image icon;

        [SerializeField] private Button continueButton;

        private Action closed;

        private void Awake()
        {
            if (panel == null || continueButton == null)
            {
                Debug.LogError($"{name}: EventMessageScreen needs Panel and Continue Button assigned.", this);
            }
            if (panel == gameObject)
            {
                Debug.LogError($"{name}: Panel must be a child, not the EventMessageScreen object itself, or it can't reopen.", this);
            }
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
        }

        private void OnDisable()
        {
            if (continueButton != null) continueButton.onClick.RemoveListener(OnContinueClicked);
        }

        /// <summary>Shows the message and calls <paramref name="onClosed"/> once Continue is pressed and the panel has hidden.</summary>
        public void Show(string title, string body, Sprite iconSprite, Action onClosed)
        {
            closed = onClosed;
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
            if (icon != null)
            {
                icon.sprite = iconSprite;
                icon.gameObject.SetActive(iconSprite != null);
            }
            MenuPanel.SetShown(panel, true);
        }

        /// <summary>Shows the message on <paramref name="screen"/>, or calls <paramref name="onClosed"/> straight away without one.</summary>
        public static void ShowOrSkip(EventMessageScreen screen, string title, string body, Sprite iconSprite, Action onClosed)
        {
            if (screen != null) screen.Show(title, body, iconSprite, onClosed);
            else onClosed?.Invoke();
        }

        private void OnContinueClicked()
        {
            Action callback = closed;
            closed = null;
            if (callback == null) return;
            MenuPanel.SetShown(panel, false, callback);
        }
    }
}
