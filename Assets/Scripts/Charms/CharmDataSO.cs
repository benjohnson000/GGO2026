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

        [Tooltip("Tints the icon (leave white for full-colour art). Without an icon, colours a placeholder square.")]
        [SerializeField] private Color colour = Color.white;

        [Tooltip("Shown in the charm's tooltip. TextMesh Pro rich text is allowed.")]
        [TextArea]
        [SerializeField] private string description;

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public Sprite Icon => icon;
        public Color Colour => colour;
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

        /// <summary>The charm's tooltip card: name, "Charm", icon and description.</summary>
        public virtual void BuildCard(TooltipCard card)
        {
            card.Title = DisplayName;
            card.Subtitle = "Charm";
            card.Body = description;
            card.Icon = icon;
            card.IconColour = colour;
        }
    }
}
