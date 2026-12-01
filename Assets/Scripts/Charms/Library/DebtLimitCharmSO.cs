using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "You can go up to X coins into debt": while held, raises the run purse's <see cref="CoinPurse.DebtLimit"/> by
    /// <see cref="DebtLimit"/>, so the shop sells to the player until their coins reach minus the limit. Coins gained
    /// later pay the debt off. Copies add up. No fight behaviour.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Debt Limit", fileName = "Debt Limit")]
    public class DebtLimitCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("How many coins below 0 the player may spend down to.")]
        [SerializeField] private int debtLimit = 50;

        public int DebtLimit => debtLimit;

        public override void OnGained(CharmContext context)
        {
            if (context.Coins != null) context.Coins.DebtLimit += debtLimit;
            else Debug.LogWarning($"{name}: no coin purse found (is the UI scene loaded?), so the debt limit isn't raised.", this);
        }

        // Any debt already taken stays; only further spending stops.
        public override void OnLost(CharmContext context)
        {
            if (context.Coins != null) context.Coins.DebtLimit -= debtLimit;
        }

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"You can spend up to {debtLimit} coins more than you have.";
        }
    }
}
