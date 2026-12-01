using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "After each fight, gain 1 coin per X coins you hold": once a won fight has fully played out
    /// (<see cref="Charm.OnVictory"/>), gains 1 coin for every <see cref="CoinsPerInterest"/> coins in the purse, rounded
    /// down. Nothing while in debt (<see cref="CoinPurse.InDebt"/>). The coins fly from the charm's icon.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Interest", fileName = "Interest")]
    public class InterestCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Coins held per coin of interest.")]
        [SerializeField] private int coinsPerInterest = 10;

        [Tooltip("Optional. How the coins fly from the charm's icon to the counter. Empty uses the counter's default.")]
        [SerializeField] private ProjectileStyleSO coinProjectile;

        public int CoinsPerInterest => coinsPerInterest;
        public ProjectileStyleSO CoinProjectile => coinProjectile;

        public override Charm CreateCharm() => new InterestCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"After winning a fight, gain 1 coin for every {coinsPerInterest} coins you have.";
        }
    }
}
