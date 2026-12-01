using System;
using System.Collections;
using System.Collections.Generic;
using benjohnson;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// The shop: one <see cref="ShopItemView"/> per item on sale. Clicking an item the player can afford spends the
    /// coins and adds the tiles to the deck (flying to the deck icon) or gives the charm, and the item slides away
    /// while the others stay in place. Leave closes the shop.
    /// <para>Opening, the panel slides in (with a <see cref="MenuPanel"/>), then the items slide in one after another,
    /// then the Leave button. Leaving plays it backwards: Leave, the items last to first, then the panel.</para>
    /// </summary>
    public class ShopScreen : MonoBehaviour
    {
        [Tooltip("The panel shown and hidden. Hidden on Awake. Must not be this object, which needs to stay active.")]
        [SerializeField] private GameObject panel;

        [Tooltip("Parent for the items (with a layout group). The group places the items when the shop opens and is then turned off, so it doesn't fight the slides.")]
        [SerializeField] private Transform layoutRoot;

        [SerializeField] private ShopItemView itemPrefab;

        [Tooltip("Give it a MenuPanel (Is Menu off) to slide it in after the items, after its Show Delay. Must not be under a layout group, or the layout may stop it sliding.")]
        [SerializeField] private Button leaveButton;

        [Header("Items Animation")]
        [Tooltip("Where each item slides in from and back out to, relative to its place, in the layout's units (e.g. 0, -2 is below).")]
        [SerializeField] private Vector2 itemOffset = new Vector2(0f, -2f);

        [Tooltip("Seconds each item takes to slide.")]
        [Min(0f)]
        [SerializeField] private float itemDuration = 0.25f;

        [Tooltip("Seconds between one item starting to slide and the next.")]
        [Min(0f)]
        [SerializeField] private float itemInterval = 0.06f;

        [Tooltip("Where a bought item slides away to, relative to its place. The other items stay where they are.")]
        [SerializeField] private Vector2 soldOffset = new Vector2(0f, -2f);

        [Header("Curves")]
        [Tooltip("Progress over time (0 to 1) when sliding in. The default eases out.")]
        [SerializeField] private AnimationCurve inCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 2f), new Keyframe(1f, 1f, 0f, 0f));

        [Tooltip("Progress over time (0 to 1) when sliding out. The default eases in.")]
        [SerializeField] private AnimationCurve outCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 0f));

        private readonly List<ShopItemView> items = new List<ShopItemView>();
        // Each item's place, as laid out when the shop opened; parallel to items.
        private readonly List<Vector2> itemRests = new List<Vector2>();
        private EventContext context;
        private CoinPurse subscribedPurse;
        private Action left;

        private MenuPanel leaveSlide;

        // The open or close sequence playing, and the slides it started; stopped when the other one begins.
        private Coroutine sequence;
        private readonly List<Coroutine> slides = new List<Coroutine>();

        private void Awake()
        {
            if (panel == null || layoutRoot == null || itemPrefab == null || leaveButton == null)
            {
                Debug.LogError($"{name}: ShopScreen needs Panel, Layout Root, Item Prefab and Leave Button assigned.", this);
            }
            if (panel == gameObject)
            {
                Debug.LogError($"{name}: Panel must be a child, not the ShopScreen object itself, or it can't reopen.", this);
            }
            if (leaveButton != null) leaveButton.TryGetComponent(out leaveSlide);
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (leaveButton != null) leaveButton.onClick.AddListener(OnLeaveClicked);
        }

        private void OnDisable()
        {
            if (leaveButton != null) leaveButton.onClick.RemoveListener(OnLeaveClicked);
            Unsubscribe();
        }

        private void OnDestroy()
        {
            ClearItems();
        }

        /// <summary>Opens the shop with <paramref name="stock"/>; calls <paramref name="onLeft"/> once Leave is pressed and the panel has hidden.</summary>
        public void Show(IReadOnlyList<ShopItemSO> stock, EventContext eventContext, Action onLeft)
        {
            ClearItems();
            context = eventContext;
            left = onLeft;

            if (stock != null && itemPrefab != null && layoutRoot != null)
            {
                foreach (ShopItemSO item in stock)
                {
                    if (item == null || !item.IsValid) continue;
                    ShopItemView view = Instantiate(itemPrefab, layoutRoot);
                    view.Bind(item, PriceOf(item), OnItemClicked);
                    items.Add(view);
                }
            }

            Unsubscribe();
            subscribedPurse = context.Coins != null ? context.Coins.Purse : null;
            if (subscribedPurse != null) subscribedPurse.Changed += OnPurseChanged;
            else Debug.LogWarning($"{name}: no CoinsView found (is the UI scene loaded?), so nothing can be bought.", this);

            RefreshAffordable();
            StopSequence();
            // Out of view until the open sequence shows it after the items.
            if (leaveSlide != null) leaveSlide.HideImmediate();
            // Shown first: the layout only places active items.
            MenuPanel.SetShown(panel, true);
            LayOutItems();

            foreach (ShopItemView view in items)
            {
                UISlide.SetHidden((RectTransform)view.transform, RestOf(view), itemOffset);
                // The hidden fade doesn't reach particles; they start once the item has slid in.
                view.ClearParticles();
            }
            sequence = StartCoroutine(OpenSequence());
        }

        /// <summary>Places the items with the layout group, remembers their places, then turns the group off.</summary>
        private void LayOutItems()
        {
            itemRests.Clear();
            if (layoutRoot != null && layoutRoot.TryGetComponent(out LayoutGroup layout))
            {
                layout.enabled = true;
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)layoutRoot);
                layout.enabled = false;
            }
            foreach (ShopItemView view in items) itemRests.Add(((RectTransform)view.transform).anchoredPosition);
        }

        private Vector2 RestOf(ShopItemView view)
        {
            int index = items.IndexOf(view);
            return index >= 0 && index < itemRests.Count ? itemRests[index] : ((RectTransform)view.transform).anchoredPosition;
        }

        private IEnumerator OpenSequence()
        {
            yield return WaitForPanel();

            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0 && itemInterval > 0f) yield return new WaitForSecondsRealtime(itemInterval);
                slides.Add(StartCoroutine(SlideItemIn(items[i], itemRests[i])));
            }

            // Waits its own Show Delay, then slides in.
            if (leaveSlide != null) leaveSlide.Show();
            sequence = null;
        }

        /// <summary>Slides one item into place, then starts its particles. Stopped by Leave, so they stay off then.</summary>
        private IEnumerator SlideItemIn(ShopItemView view, Vector2 rest)
        {
            yield return UISlide.In((RectTransform)view.transform, rest, itemDuration, inCurve);
            if (view != null && !view.IsSold) view.PlayParticles();
        }

        private IEnumerator CloseSequence(Action onClosed)
        {
            if (leaveSlide != null)
            {
                leaveSlide.Hide();
                while (leaveSlide.IsAnimating) yield return null;
            }

            // Bought items have already slid away (or are still going), so only the rest slide out.
            bool first = true;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (items[i].IsSold) continue;
                if (!first && itemInterval > 0f) yield return new WaitForSecondsRealtime(itemInterval);
                first = false;
                items[i].ClearParticles();
                slides.Add(StartCoroutine(UISlide.Out((RectTransform)items[i].transform, itemRests[i], itemOffset, itemDuration, outCurve)));
            }
            // Let the last item (including a bought one still sliding away) finish before the panel goes.
            if (items.Count > 0 && itemDuration > 0f) yield return new WaitForSecondsRealtime(itemDuration);

            sequence = null;
            MenuPanel.SetShown(panel, false, () =>
            {
                ClearItems();
                onClosed();
            });
        }

        /// <summary>Waits while the panel's MenuPanel (if any) is sliding.</summary>
        private IEnumerator WaitForPanel()
        {
            MenuPanel menu = panel.GetComponent<MenuPanel>();
            while (menu != null && menu.IsAnimating) yield return null;
        }

        /// <summary>Stops the sequence playing and its slides, leaving everything where it is.</summary>
        private void StopSequence()
        {
            if (sequence != null) StopCoroutine(sequence);
            sequence = null;
            foreach (Coroutine slide in slides)
            {
                if (slide != null) StopCoroutine(slide);
            }
            slides.Clear();
        }

        private void OnItemClicked(ShopItemView view)
        {
            if (view.IsSold || subscribedPurse == null) return;

            ShopItemSO item = view.Item;
            if (item.Charm != null && context.Charms == null)
            {
                Debug.LogWarning($"{name}: no PlayerCharms found, so {item.DisplayName} can't be bought.", this);
                return;
            }
            if (item.Tile != null && context.Deck == null)
            {
                Debug.LogWarning($"{name}: no PlayerDeck found, so {item.DisplayName} can't be bought.", this);
                return;
            }
            if (!subscribedPurse.TrySpend(view.Price)) return;

            if (item.Charm != null)
            {
                context.Charms.Add(item.Charm);
                // A discount charm bought here lowers the prices of what's left.
                RefreshPrices();
            }
            else if (context.Deck.Add(item.Tile, item.TileCount) && context.DeckView != null)
            {
                context.DeckView.ShowAdded(item.Tile, item.TileCount, view.Origin);
            }

            view.MarkSold();
            RefreshAffordable();
            // Not added to slides: leaving mustn't freeze it halfway. The layout is off, so the others stay put.
            StartCoroutine(UISlide.Out((RectTransform)view.transform, RestOf(view), soldOffset, itemDuration, outCurve));
        }

        private void OnPurseChanged(int oldAmount, int newAmount)
        {
            RefreshAffordable();
        }

        private void RefreshAffordable()
        {
            foreach (ShopItemView view in items)
            {
                view.SetAffordable(subscribedPurse != null && subscribedPurse.CanAfford(view.Price));
            }
        }

        /// <summary>What <paramref name="item"/> costs, after the held charms' discounts (<see cref="PlayerCharms.GetShopPrice"/>).</summary>
        private int PriceOf(ShopItemSO item)
        {
            return context != null && context.Charms != null ? context.Charms.GetShopPrice(item.Price) : item.Price;
        }

        /// <summary>Re-prices the unsold items, e.g. after a discount charm is bought.</summary>
        private void RefreshPrices()
        {
            foreach (ShopItemView view in items)
            {
                if (!view.IsSold) view.SetPrice(PriceOf(view.Item));
            }
        }

        private void OnLeaveClicked()
        {
            Action callback = left;
            left = null;
            if (callback == null) return;

            Unsubscribe();
            // Anything still sliding in turns round from where it is.
            StopSequence();
            sequence = StartCoroutine(CloseSequence(callback));
        }

        private void Unsubscribe()
        {
            if (subscribedPurse != null) subscribedPurse.Changed -= OnPurseChanged;
            subscribedPurse = null;
        }

        private void ClearItems()
        {
            foreach (ShopItemView view in items)
            {
                if (view == null) continue;
                view.gameObject.SetActive(false);
                Destroy(view.gameObject);
            }
            items.Clear();
            itemRests.Clear();
        }
    }
}
