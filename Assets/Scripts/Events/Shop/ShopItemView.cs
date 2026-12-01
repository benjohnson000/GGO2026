using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// One item in the <see cref="ShopScreen"/>: a tile view (the tile and how many copies) or a charm view, and the
    /// price on a button. Only the one matching the item is shown. Clicking it buys the item. Hovering the tile or charm
    /// shows its tooltip (handled by those views). Goes on the root of the ShopItem prefab.
    /// </summary>
    public class ShopItemView : MonoBehaviour
    {
        [SerializeField] private Button button;

        [Tooltip("Shows a tile item and its copies, e.g. a TileView prefab instance. Hidden for charms.")]
        [SerializeField] private TileCountView tileView;

        [Tooltip("Shows a charm item, e.g. a charm icon prefab instance. Hidden for tiles.")]
        [SerializeField] private CharmIconView charmView;

        [SerializeField] private TMP_Text priceText;

        [Tooltip("Price format; {0} is the price.")]
        [SerializeField] private string priceFormat = "{0}";

        [Tooltip("Optional. Shown once the item is bought.")]
        [SerializeField] private GameObject soldRoot;

        [Tooltip("Price colour while the player can't afford it.")]
        [SerializeField] private Color unaffordableColour = new Color(0.85f, 0.3f, 0.3f);

        private Action<ShopItemView> clicked;
        private Color affordableColour = Color.white;

        public ShopItemSO Item { get; private set; }
        public bool IsSold { get; private set; }

        /// <summary>What the item costs here: its <see cref="ShopItemSO.Price"/> after charm discounts, as set by the shop.</summary>
        public int Price { get; private set; }

        /// <summary>World position things fly from when bought.</summary>
        public Vector3 Origin => tileView != null && tileView.gameObject.activeSelf ? tileView.transform.position : transform.position;

        /// <summary>
        /// Shows <paramref name="item"/> at <paramref name="price"/> (its price after charm discounts) and calls
        /// <paramref name="onClicked"/> with this view when it is clicked.
        /// </summary>
        public void Bind(ShopItemSO item, int price, Action<ShopItemView> onClicked)
        {
            Item = item;
            clicked = onClicked;
            IsSold = false;
            if (priceText != null) affordableColour = priceText.color;

            bool isCharm = item.Charm != null;
            if (tileView != null)
            {
                tileView.gameObject.SetActive(!isCharm);
                if (!isCharm) tileView.Show(item.Tile, item.TileCount);
            }
            if (charmView != null)
            {
                charmView.gameObject.SetActive(isCharm);
                if (isCharm) charmView.Show(item.Charm);
            }
            if (isCharm ? charmView == null : tileView == null)
            {
                Debug.LogError($"{name}: ShopItemView has no {(isCharm ? "Charm View" : "Tile View")} assigned, so {item.DisplayName} isn't shown.", this);
            }

            SetPrice(price);
            if (soldRoot != null) soldRoot.SetActive(false);
        }

        /// <summary>Changes the price shown and charged, e.g. after a discount charm is bought.</summary>
        public void SetPrice(int price)
        {
            Price = Mathf.Max(0, price);
            if (priceText != null) priceText.text = string.Format(priceFormat, Price);
        }

        /// <summary>Greys the button out and tints the price when the player can't afford it.</summary>
        public void SetAffordable(bool affordable)
        {
            if (IsSold) return;
            if (button != null) button.interactable = affordable;
            if (priceText != null) priceText.color = affordable ? affordableColour : unaffordableColour;
        }

        /// <summary>
        /// Stops and clears the item's particle systems. Call it when the item slides out: the slide's fade (a
        /// CanvasGroup) doesn't reach particles, so they would stay on screen.
        /// </summary>
        public void ClearParticles()
        {
            foreach (ParticleSystem particles in GetComponentsInChildren<ParticleSystem>())
            {
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        /// <summary>Starts the item's particle systems, e.g. once it has slid into place.</summary>
        public void PlayParticles()
        {
            foreach (ParticleSystem particles in GetComponentsInChildren<ParticleSystem>())
            {
                particles.Play(true);
            }
        }

        /// <summary>Marks the item bought and clears its particles, ready to slide away.</summary>
        public void MarkSold()
        {
            IsSold = true;
            ClearParticles();
            if (button != null) button.interactable = false;
            if (soldRoot != null) soldRoot.SetActive(true);
            if (priceText != null) priceText.gameObject.SetActive(false);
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
