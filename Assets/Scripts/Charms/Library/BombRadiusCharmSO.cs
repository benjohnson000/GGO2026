using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// "Bombs explode X wider": bomb tiles (<see cref="ExplosionEffect"/>) explode with <see cref="ExtraRadius"/> more
    /// radius (3x3 becomes 5x5), through <see cref="CombatListener.ModifyExplosionRadius"/>, so bomb tooltips show the
    /// bigger area. Explosions a charm fires are unchanged. Copies add up.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Bomb Radius", fileName = "Bomb Radius")]
    public class BombRadiusCharmSO : CharmDataSO
    {
        [Min(1)]
        [Tooltip("Radius added to every bomb tile's explosion. 1 turns a 3x3 into a 5x5.")]
        [SerializeField] private int extraRadius = 1;

        public int ExtraRadius => extraRadius;

        public override Charm CreateCharm() => new BombRadiusCharm(this);

        public override void BuildCard(TooltipCard card)
        {
            base.BuildCard(card);
            if (string.IsNullOrEmpty(card.Body)) card.Body = $"Bomb explosions reach {extraRadius} {(extraRadius == 1 ? "tile" : "tiles")} further.";
        }
    }
}
