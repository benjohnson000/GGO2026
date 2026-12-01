using UnityEngine;

namespace ggo2026
{
    /// <summary>Something the shop can sell: copies of a tile, or a charm, for a price. Set either the tile or the charm.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Events/Shop Item", fileName = "new Shop Item")]
    public class ShopItemSO : ScriptableObject
    {
        [Tooltip("Tile sold. Leave empty when selling a charm.")]
        [SerializeField] private TileDataSO tile;

        [Tooltip("Copies of the tile added to the deck.")]
        [Min(1)]
        [SerializeField] private int tileCount = 1;

        [Tooltip("Charm sold. Leave empty when selling a tile. Not offered while the player has it.")]
        [SerializeField] private CharmDataSO charm;

        [Min(0)]
        [SerializeField] private int price = 50;

        public TileDataSO Tile => tile;
        public int TileCount => Mathf.Max(1, tileCount);
        public CharmDataSO Charm => charm;
        public int Price => Mathf.Max(0, price);

        /// <summary>True when it sells exactly one thing (a tile or a charm).</summary>
        public bool IsValid => (tile != null) != (charm != null);

        public string DisplayName => charm != null ? charm.DisplayName : tile != null ? tile.DisplayName : name;

        private void OnValidate()
        {
            if (tile != null && charm != null)
            {
                Debug.LogWarning($"{name}: a shop item sells a tile or a charm, not both, so it is never offered.", this);
            }
        }
    }
}
