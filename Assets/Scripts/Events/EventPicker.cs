using System.Collections;
using System.Collections.Generic;
using benjohnson;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// Runs the Events scene: shows a card for every event in the <see cref="EventPoolSO"/> that can be offered. Each
    /// event can be done once; when it finishes the cards come back and its card slides away, the others staying in
    /// place. Once none are left, the fight's card appears; picking it leaves the scene. An event the player backs out
    /// of stays available. Resets each time the scene loads, i.e. after every fight.
    /// </summary>
    public class EventPicker : MonoBehaviour
    {
        [SerializeField] private EventPoolSO pool;

        [Tooltip("The panel holding the cards, e.g. Layout Root. Shown when the scene starts and kept up behind each event's screen. Must not be this object, which needs to stay active. Add a MenuPanel to it to slide it in and out.")]
        [SerializeField] private GameObject panel;

        [Tooltip("Parent for the cards (with a layout group), e.g. Layout Root.")]
        [SerializeField] private Transform layoutRoot;

        [SerializeField] private EventView itemPrefab;

        [Tooltip("Optional. A title above the cards.")]
        [SerializeField] private TMP_Text titleText;

        [SerializeField] private string title = "Choose an event";

        [Header("Finished Cards")]
        [Tooltip("How far a finished event's card slides as it fades out, in the layout's units (e.g. 0, -3 slides down).")]
        [SerializeField] private Vector2 slideAwayOffset = new Vector2(0f, -3f);

        [Tooltip("Seconds the card takes to slide away. 0 removes it at once.")]
        [Min(0f)]
        [SerializeField] private float slideAwayDuration = 0.4f;

        [Tooltip("Seconds to wait, once the cards are back, before the finished card slides away.")]
        [Min(0f)]
        [SerializeField] private float slideAwayDelay = 0.15f;

        [Tooltip("Progress over time (0 to 1) of the slide. The default eases in.")]
        [SerializeField] private AnimationCurve slideAwayCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 0f));

        [Header("New Cards")]
        [Tooltip("Where a card that appears later (the fight) slides in from, relative to its place, in the layout's units (e.g. 0, -3 rises from below).")]
        [SerializeField] private Vector2 slideInOffset = new Vector2(0f, -3f);

        [Tooltip("Seconds the card takes to slide in. 0 makes it appear at once.")]
        [Min(0f)]
        [SerializeField] private float slideInDuration = 0.4f;

        [Tooltip("Progress over time (0 to 1) of the slide. The default eases out.")]
        [SerializeField] private AnimationCurve slideInCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 2f), new Keyframe(1f, 1f, 0f, 0f));

        [Header("Screens")]
        [SerializeField] private DeckPickerScreen deckPicker;
        [SerializeField] private ColourPickerScreen colourPicker;
        [SerializeField] private ShopScreen shop;
        [SerializeField] private EventMessageScreen message;

        private readonly List<EventView> items = new List<EventView>();
        // Events done this visit; their cards aren't shown again.
        private readonly List<EventDataSO> done = new List<EventDataSO>();
        private readonly System.Random rng = new System.Random();
        private bool running;

        // Cards were added while the panel was hidden, so they still need laying out when it shows.
        private bool layoutPending;

        private void Awake()
        {
            if (pool == null || panel == null || layoutRoot == null || itemPrefab == null)
            {
                Debug.LogError($"{name}: EventPicker needs Pool, Panel, Layout Root and Item Prefab assigned.", this);
                enabled = false;
                return;
            }
            if (panel == gameObject)
            {
                Debug.LogError($"{name}: Panel must be a child, not the EventPicker object itself, or it can't reopen.", this);
            }
            // Cards are placeholders laid out in the editor; the picker makes its own.
            // Deactivated too: Destroy waits for the end of the frame, and the first layout (in Start) must skip them.
            for (int i = layoutRoot.childCount - 1; i >= 0; i--)
            {
                GameObject placeholder = layoutRoot.GetChild(i).gameObject;
                placeholder.SetActive(false);
                Destroy(placeholder);
            }
            panel.SetActive(false);
        }

        // Start: the UI scene's run state (deck, coins, charms, health) may wake after this scene.
        private void Start()
        {
            if (pool.FightEvent == null) Debug.LogError($"{name}: {pool.name} has no Fight Event, so there is no way to the next fight.", pool);
            ShowOffers();
        }

        private void OnDestroy()
        {
            ClearItems();
        }

        /// <summary>
        /// The pool's events not done yet that can be offered right now (e.g. Rest only when hurt), in pool order. Once
        /// there are none left, only the fight.
        /// </summary>
        private List<EventDataSO> CurrentOffers()
        {
            EventContext context = CreateContext(Vector3.zero);
            List<EventDataSO> offers = new List<EventDataSO>();
            foreach (EventDataSO eventData in pool.Events)
            {
                if (eventData == null || eventData == pool.FightEvent) continue;
                if (done.Contains(eventData) || offers.Contains(eventData) || !eventData.CanOffer(context)) continue;
                offers.Add(eventData);
            }
            if (offers.Count == 0 && pool.FightEvent != null) offers.Add(pool.FightEvent);
            return offers;
        }

        /// <summary>
        /// Brings the cards up to date and shows the panel. Cards stay between events, in place: cards whose event is
        /// done or can't be offered any more slide away once the panel has slid in, and new offers (the fight, once
        /// everything else is done) get their cards after that.
        /// </summary>
        private void ShowOffers()
        {
            List<EventDataSO> offers = CurrentOffers();

            List<EventView> leaving = new List<EventView>();
            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (items[i] != null && offers.Contains(items[i].Event)) continue;
                if (items[i] != null)
                {
                    // Unclickable now, not when it starts sliding: it waits for the panel and slideAwayDelay first.
                    items[i].StopClicks();
                    leaving.Add(items[i]);
                }
                items.RemoveAt(i);
            }

            List<EventDataSO> added = new List<EventDataSO>();
            foreach (EventDataSO offer in offers)
            {
                if (!items.Exists(view => view.Event == offer)) added.Add(offer);
            }

            if (titleText != null) titleText.text = title;
            running = false;
            // Shown first: the layout only places active cards.
            MenuPanel.SetShown(panel, true);
            if (layoutPending) LayOutCards();

            if (leaving.Count > 0) StartCoroutine(SlideAwayThenAdd(leaving, added, offers));
            else AddCards(added, offers);
        }

        private IEnumerator SlideAwayThenAdd(List<EventView> leaving, List<EventDataSO> added, List<EventDataSO> offers)
        {
            // Wait for the panel to finish sliding in, so the player sees the card go.
            MenuPanel menu = panel.GetComponent<MenuPanel>();
            while (menu != null && menu.IsAnimating) yield return null;
            if (slideAwayDelay > 0f) yield return new WaitForSecondsRealtime(slideAwayDelay);

            foreach (EventView view in leaving)
            {
                if (view != null) view.SlideAway(slideAwayOffset, slideAwayDuration, slideAwayCurve);
            }

            if (added.Count == 0) yield break;
            if (slideAwayDuration > 0f) yield return new WaitForSecondsRealtime(slideAwayDuration);
            // A frame for the slid cards' Destroy to happen, so they're gone before the new cards are laid out.
            yield return null;
            AddCards(added, offers, true);
        }

        /// <summary>
        /// Makes a card for each of <paramref name="added"/>, then lays all cards out in <paramref name="offers"/> order
        /// and freezes the layout. With <paramref name="slideIn"/>, the new cards then slide into place (only if the
        /// panel is showing). Does nothing when there is nothing to add, so existing cards never move.
        /// </summary>
        private void AddCards(List<EventDataSO> added, List<EventDataSO> offers, bool slideIn = false)
        {
            if (added.Count == 0) return;

            List<EventView> created = new List<EventView>(added.Count);
            foreach (EventDataSO offer in added)
            {
                EventView item = Instantiate(itemPrefab, layoutRoot);
                item.Bind(offer, OnItemClicked);
                items.Add(item);
                created.Add(item);
            }
            foreach (EventDataSO offer in offers)
            {
                EventView item = items.Find(view => view.Event == offer);
                if (item != null) item.transform.SetAsLastSibling();
            }

            if (!panel.activeInHierarchy)
            {
                layoutPending = true;
                return;
            }

            LayOutCards();
            if (!slideIn) return;
            // After the layout, so each card slides to the place it was just given.
            foreach (EventView item in created) item.SlideIn(slideInOffset, slideInDuration, slideInCurve);
        }

        /// <summary>
        /// Places the cards with <see cref="layoutRoot"/>'s layout group, then turns the group off so cards stay where
        /// they are when others slide away. Needs the panel active (the layout skips inactive cards).
        /// </summary>
        private void LayOutCards()
        {
            layoutPending = false;
            if (!layoutRoot.TryGetComponent(out LayoutGroup layout)) return;

            layout.enabled = true;
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)layoutRoot);
            layout.enabled = false;
        }

        private void OnItemClicked(EventView item)
        {
            // Ignore clicks while an event runs, and on cards that are on their way out.
            if (running || !items.Contains(item)) return;
            running = true;

            // The cards stay up behind the event's screen, so its panel slides over them rather than over an empty
            // scene. The event's screen is shown later, so it is the top MenuPanel and the only one taking clicks.
            EventDataSO picked = item.Event;
            EventContext context = CreateContext(item.transform.position);
            picked.Run(context, completed => OnEventFinished(picked, completed));
        }

        private void OnEventFinished(EventDataSO picked, bool completed)
        {
            if (this == null) return;

            if (completed) done.Add(picked);
            ShowOffers();
        }

        private EventContext CreateContext(Vector3 origin)
        {
            PlayerDeck deck = PlayerDeck.instance;
            return new EventContext
            {
                Deck = deck != null ? deck.Deck : null,
                DeckView = DeckScreen.instance,
                Coins = CoinsView.instance,
                Charms = PlayerCharms.instance,
                Health = PlayerHealth.instance,
                DeckPicker = deckPicker,
                ColourPicker = colourPicker,
                Shop = shop,
                Message = message,
                Rng = rng,
                Origin = origin,
            };
        }

        private void ClearItems()
        {
            foreach (EventView item in items)
            {
                if (item == null) continue;
                // Deactivated first so the layout ignores it this frame; Destroy happens at the end of it.
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
            items.Clear();
        }
    }
}
