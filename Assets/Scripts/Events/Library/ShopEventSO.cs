using System;
using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// A shop with a few random items (tiles and charms) for coins. The player buys as much as they can afford and
    /// leaves; leaving uses the pick even if nothing was bought.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Events/Shop", fileName = "Shop")]
    public class ShopEventSO : EventDataSO
    {
        [Tooltip("Items the shop can stock, tiles and charms mixed. Tile and charm items are drawn separately, by the counts below.")]
        [SerializeField] private List<ShopItemSO> items = new List<ShopItemSO>();

        [Tooltip("Tile items on sale per visit (fewer if the list runs out). Shown first.")]
        [Min(0)]
        [SerializeField] private int tileCount = 4;

        [Tooltip("Charm items on sale per visit (fewer if the list runs out of charms the player doesn't have). Shown after the tiles.")]
        [Min(0)]
        [SerializeField] private int charmCount = 2;

        public override bool CanOffer(EventContext context)
        {
            return context.Shop != null && Roll(context).Count > 0;
        }

        public override void Run(EventContext context, Action<bool> onFinished)
        {
            if (context.Shop == null)
            {
                Debug.LogWarning($"{name}: no Shop Screen on the EventPicker.", this);
                onFinished(false);
                return;
            }
            context.Shop.Show(Roll(context), context, () => onFinished(true));
        }

        /// <summary>
        /// Up to <see cref="tileCount"/> different tile items, then up to <see cref="charmCount"/> different charm items,
        /// each group in random order.
        /// </summary>
        public List<ShopItemSO> Roll(EventContext context)
        {
            List<ShopItemSO> tiles = new List<ShopItemSO>();
            List<ShopItemSO> charms = new List<ShopItemSO>();
            foreach (ShopItemSO item in Stockable(context))
            {
                if (item.Charm != null) charms.Add(item);
                else tiles.Add(item);
            }

            List<ShopItemSO> stock = new List<ShopItemSO>();
            PickInto(tiles, tileCount, context.Rng, stock);
            PickInto(charms, charmCount, context.Rng, stock);
            return stock;
        }

        /// <summary>Adds up to <paramref name="count"/> of <paramref name="candidates"/>, picked at random, to <paramref name="into"/>.</summary>
        private static void PickInto(List<ShopItemSO> candidates, int count, System.Random rng, List<ShopItemSO> into)
        {
            // Partial Fisher-Yates, as TileRewardPoolSO.Roll.
            int picks = Mathf.Min(count, candidates.Count);
            for (int i = 0; i < picks; i++)
            {
                int j = rng.Next(i, candidates.Count);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
                into.Add(candidates[i]);
            }
        }

        /// <summary>
        /// Valid items, each once, leaving out charms the player has (and all charms without <see cref="PlayerCharms"/>).
        /// Only the first item selling a given charm counts, so one shop never sells a charm twice.
        /// </summary>
        private List<ShopItemSO> Stockable(EventContext context)
        {
            List<ShopItemSO> candidates = new List<ShopItemSO>();
            List<CharmDataSO> charms = new List<CharmDataSO>();
            foreach (ShopItemSO item in items)
            {
                if (item == null || !item.IsValid || candidates.Contains(item)) continue;
                if (item.Charm != null)
                {
                    if (context.Charms == null || context.HasCharm(item.Charm) || charms.Contains(item.Charm)) continue;
                    charms.Add(item.Charm);
                }
                candidates.Add(item);
            }
            return candidates;
        }
    }
}
