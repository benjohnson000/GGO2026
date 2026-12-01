using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Data for one charm: a passive item the player keeps for the run. A charm with behaviour subclasses this, keeps
    /// its tuning values as serialized fields and overrides <see cref="CreateCharm"/> to return its own
    /// <see cref="Charm"/> (see <see cref="FillerDamageCharmSO"/>). Like statuses, charms are compared by asset.
    /// Also a tooltip keyword, so anything that mentions a charm can add a card explaining it.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Charm/Plain Charm", fileName = "new Charm")]
    public class CharmDataSO : ScriptableObject, ITooltipKeyword
    {
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;

        [Tooltip("When the charm triggers, its icon in the charm bar pulses (and flashes, if the icon has a flash). " +
                 "Turn off for charms that trigger very often.")]
        [SerializeField] private bool pulseOnTrigger = true;

        [Tooltip("Shown in the charm's tooltip. TextMesh Pro rich text is allowed.")]
        [TextArea]
        [SerializeField] private string description;

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public Sprite Icon => icon;

        /// <summary>True if the charm bar pulses this charm's icon when it triggers (<see cref="Charm.Trigger"/>).</summary>
        public bool PulseOnTrigger => pulseOnTrigger;

        /// <summary>
        /// The projectile this charm's own hits (<see cref="DamageInfo.SourceCharm"/>) fly in from its icon, or null for
        /// the fight's default. Override to let the asset pick one (see <see cref="TileHitDamageCharmSO"/>).
        /// </summary>
        public virtual ProjectileStyleSO HitProjectile => null;

        /// <summary>Tints <see cref="HitProjectile"/>, if its style allows tinting.</summary>
        public virtual Color HitProjectileColour => Color.white;

        /// <summary>Minimum seconds between launches of this charm's hits, so a burst of them flies one after another.</summary>
        public virtual float HitInterval => 0f;
        public string Description => description;

        /// <summary>
        /// Creates the charm's behaviour for one fight. A fresh one is made for every fight, so per-fight state ("the
        /// first 5-match each fight") resets by itself. <see cref="PlayerCharms"/> sets its data and context afterwards.
        /// </summary>
        public virtual Charm CreateCharm() => new Charm();

        /// <summary>
        /// The player just got this charm. For changes outside a fight that last while it is held, e.g. a
        /// <see cref="BirdFlock"/> bonus. Undo them in <see cref="OnLost"/>. Fights use <see cref="CreateCharm"/> instead.
        /// </summary>
        public virtual void OnGained(CharmContext context) { }

        /// <summary>The player lost this charm. Undo whatever <see cref="OnGained"/> did.</summary>
        public virtual void OnLost(CharmContext context) { }

        /// <summary>
        /// A shop item costs <paramref name="price"/>. Returns what it should cost while this charm is held, e.g. less for
        /// a discount. Applied in charm order through <see cref="PlayerCharms.GetShopPrice"/>. No side effects.
        /// </summary>
        public virtual int ModifyShopPrice(int price) => price;

        /// <summary>
        /// Resting heals <paramref name="heal"/> at <paramref name="maxHealth"/>. Returns how much it should heal while
        /// this charm is held. Applied in charm order through <see cref="PlayerCharms.GetRestHeal"/>. No side effects.
        /// </summary>
        public virtual int ModifyRestHeal(int heal, int maxHealth) => heal;

        /// <summary>
        /// A fight's board is about to be built at <paramref name="size"/> (width, height). Returns the size to build it
        /// at while this charm is held. Applied in charm order through <see cref="PlayerCharms.GetBoardSize"/>. No side effects.
        /// </summary>
        public virtual Vector2Int ModifyBoardSize(Vector2Int size) => size;

        /// <summary>The charm's tooltip card: name, "Charm", icon and description.</summary>
        public virtual void BuildCard(TooltipCard card)
        {
            card.Title = DisplayName;
            card.Subtitle = "Charm";
            card.Body = description;
            card.Icon = icon;
        }
    }
}
