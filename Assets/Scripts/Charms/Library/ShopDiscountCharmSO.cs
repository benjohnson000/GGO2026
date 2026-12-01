using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Shop prices are X% lower": every shop item costs <see cref="Discount"/> less, rounded down in the player's favour
    /// (<see cref="CharmDataSO.ModifyShopPrice"/>). No fight behaviour.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Shop Discount", fileName = "Shop Discount")]
    public class ShopDiscountCharmSO : CharmDataSO
    {
        [Range(0f, 1f)]
        [Tooltip("Share taken off every shop price, e.g. 0.2 for 20% off.")]
        [SerializeField] private float discount = 0.2f;

        public float Discount => discount;

        public override int ModifyShopPrice(int price)
        {
            // The small margin stops float error rounding an exact result down (e.g. 50 x 0.8 coming out as 39.9999).
            return Mathf.FloorToInt(price * (1f - discount) + 0.0001f);
        }

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"Shop prices are {Mathf.RoundToInt(discount * 100f)}% lower.";
        }
    }
}
