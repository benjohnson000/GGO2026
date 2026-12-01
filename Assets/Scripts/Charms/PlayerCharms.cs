using System;
using System.Collections.Generic;
using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Owns the run's charms. Lives in the UI scene, which stays loaded, so charms carry over between fights. Each fight
    /// gets fresh <see cref="Charm"/>s from <see cref="CreateCharms"/>. Stands in for run state until that exists.
    /// </summary>
    public class PlayerCharms : Singleton<PlayerCharms>
    {
        [Tooltip("Charms the run starts with. Also the way to try a charm out until charm rewards exist.")]
        [SerializeField] private List<CharmDataSO> startingCharms = new List<CharmDataSO>();

        private readonly List<CharmDataSO> charms = new List<CharmDataSO>();
        private readonly Dictionary<CharmDataSO, int> shownCounters = new Dictionary<CharmDataSO, int>();
        // Uses left for charms with limited uses across the run (see GetUsesLeft).
        private readonly Dictionary<CharmDataSO, int> usesLeft = new Dictionary<CharmDataSO, int>();
        private bool startingCharmsAdded;

        /// <summary>Raised after a charm is added or removed.</summary>
        public event Action Changed;

        /// <summary>Raised when a fight shows a charm triggering (<see cref="CharmTriggeredEvent"/>), so its icon can flash.</summary>
        public event Action<CharmDataSO> TriggerShown;

        /// <summary>Raised when a charm's counter is shown (<see cref="CharmCounterChangedEvent"/>), or null when it is hidden.</summary>
        public event Action<CharmDataSO, int?> CounterShown;

        /// <summary>The run's charms, in the order they were gained.</summary>
        public IReadOnlyList<CharmDataSO> Charms
        {
            get
            {
                AddStartingCharms();
                return charms;
            }
        }

        // Start, not Awake: OnGained may read the deck and coins, whose owners in this scene may wake after this one.
        private void Start()
        {
            if (instance == this) AddStartingCharms();
        }

        /// <summary>Gives the player <paramref name="data"/>. Returns false for null.</summary>
        public bool Add(CharmDataSO data)
        {
            if (data == null) return false;

            AddStartingCharms();
            charms.Add(data);
            data.OnGained(CreateContext());
            Changed?.Invoke();
            return true;
        }

        /// <summary>Takes one copy of <paramref name="data"/> away. Returns false if the player doesn't have it.</summary>
        public bool Remove(CharmDataSO data)
        {
            AddStartingCharms();
            if (data == null || !charms.Remove(data)) return false;

            data.OnLost(CreateContext());
            Changed?.Invoke();
            return true;
        }

        /// <summary>A fresh <see cref="Charm"/> for each charm held, for one fight. Add each to the fight's <see cref="Combat"/> for the player.</summary>
        public List<Charm> CreateCharms()
        {
            // Counters belong to the last fight's charms; the new ones show theirs as the fight sets them.
            ClearCounters();

            CharmContext context = CreateContext();
            List<Charm> created = new List<Charm>();
            foreach (CharmDataSO data in Charms)
            {
                Charm charm = data.CreateCharm();
                if (charm == null)
                {
                    Debug.LogError($"PlayerCharms: {data.name} created no charm.", data);
                    continue;
                }
                charm.Data = data;
                charm.Context = context;
                created.Add(charm);
            }
            return created;
        }

        /// <summary>What a shop item priced <paramref name="basePrice"/> costs, after every held charm's <see cref="CharmDataSO.ModifyShopPrice"/>. At least 0.</summary>
        public int GetShopPrice(int basePrice)
        {
            int price = basePrice;
            foreach (CharmDataSO data in Charms) price = data.ModifyShopPrice(price);
            return Mathf.Max(0, price);
        }

        /// <summary>What a rest healing <paramref name="baseHeal"/> heals, after every held charm's <see cref="CharmDataSO.ModifyRestHeal"/>. At least 0.</summary>
        public int GetRestHeal(int baseHeal, int maxHealth)
        {
            int heal = baseHeal;
            foreach (CharmDataSO data in Charms) heal = data.ModifyRestHeal(heal, maxHealth);
            return Mathf.Max(0, heal);
        }

        /// <summary>
        /// Uses <paramref name="data"/> has left this run, for charms that run out ("Y uses"). Starts at
        /// <paramref name="startingUses"/> the first time it is asked. Kept across fights (the UI scene stays loaded) and
        /// shared by copies of the same charm. A new run reloads the UI scene, which resets it.
        /// </summary>
        public int GetUsesLeft(CharmDataSO data, int startingUses)
        {
            if (data == null) return 0;
            if (!usesLeft.TryGetValue(data, out int left))
            {
                left = Mathf.Max(0, startingUses);
                usesLeft[data] = left;
            }
            return left;
        }

        /// <summary>Spends one of <paramref name="data"/>'s run uses. Returns false (spending nothing) if none are left.</summary>
        public bool SpendUse(CharmDataSO data, int startingUses)
        {
            int left = GetUsesLeft(data, startingUses);
            if (left <= 0) return false;

            usesLeft[data] = left - 1;
            return true;
        }

        /// <summary>
        /// The size (width, height) to build a fight's board at, from <paramref name="baseSize"/> (the board config's)
        /// after every held charm's <see cref="CharmDataSO.ModifyBoardSize"/>. Each side is at least 1.
        /// </summary>
        public Vector2Int GetBoardSize(Vector2Int baseSize)
        {
            Vector2Int size = baseSize;
            foreach (CharmDataSO data in Charms) size = data.ModifyBoardSize(size);
            return new Vector2Int(Mathf.Max(1, size.x), Mathf.Max(1, size.y));
        }

        /// <summary>Called by the fight's view as it shows a <see cref="CharmTriggeredEvent"/>.</summary>
        public void ShowTriggered(CharmDataSO data)
        {
            if (data != null) TriggerShown?.Invoke(data);
        }

        /// <summary>Called by the fight's view as it shows a <see cref="CharmCounterChangedEvent"/>. Null hides the counter.</summary>
        public void ShowCounter(CharmDataSO data, int? value)
        {
            if (data == null) return;

            if (value.HasValue) shownCounters[data] = value.Value;
            else shownCounters.Remove(data);
            CounterShown?.Invoke(data, value);
        }

        /// <summary>The counter last shown for <paramref name="data"/>, or null. For icons made after it was shown.</summary>
        public int? GetShownCounter(CharmDataSO data)
        {
            return data != null && shownCounters.TryGetValue(data, out int value) ? value : (int?)null;
        }

        private void ClearCounters()
        {
            if (shownCounters.Count == 0) return;

            List<CharmDataSO> shown = new List<CharmDataSO>(shownCounters.Keys);
            shownCounters.Clear();
            foreach (CharmDataSO data in shown) CounterShown?.Invoke(data, null);
        }

        /// <summary>The run's deck, coins and health, read from their owners in the UI scene.</summary>
        public CharmContext CreateContext()
        {
            PlayerDeck deck = PlayerDeck.instance;
            CoinsView coins = CoinsView.instance;
            return new CharmContext(deck != null ? deck.Deck : null, coins != null ? coins.Purse : null, PlayerHealth.instance, this);
        }

        private void AddStartingCharms()
        {
            if (startingCharmsAdded || instance != this) return;
            startingCharmsAdded = true;

            CharmContext context = CreateContext();
            foreach (CharmDataSO data in startingCharms)
            {
                if (data == null) continue;
                charms.Add(data);
                data.OnGained(context);
            }
            if (charms.Count > 0) Changed?.Invoke();
        }
    }
}
