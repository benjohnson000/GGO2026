using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Data for one status. Statuses are compared by asset, so each status needs exactly one asset.
    /// A status with behaviour subclasses this and overrides <see cref="CreateEffect"/> to return its
    /// own <see cref="StatusEffect"/>, with tuning values as serialized fields (see <see cref="PoisonStatusSO"/>).
    /// Also a tooltip keyword, so anything that mentions a status can add a card explaining it.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Plain Status", fileName = "new Status")]
    public class StatusDataSO : ScriptableObject, ITooltipKeyword
    {
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;

        [Tooltip("Tints the icon (leave white for full-colour art). Without an icon, colours a placeholder square.")]
        [SerializeField] private Color colour = Color.white;

        [Tooltip("Use Bar Colour on the health bar instead of Colour, e.g. when the icon is full-colour art and Colour is white.")]
        [SerializeField] private bool overrideBarColour;

        [ColorUsage(false)]
        [SerializeField] private Color barColour = Color.white;

        [Tooltip("Shown in the status's tooltip. TextMesh Pro rich text is allowed. Leave empty to use text written from " +
                 "the status's settings (right-click the asset's header › Fill Description From Settings to copy it here and edit it).")]
        [TextArea]
        [SerializeField] private string description;

        [Tooltip("Harmful to its owner (Vulnerable, Weak, Frail, Poison). Artifact negates debuffs.")]
        [SerializeField] private bool isDebuff;

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public bool IsDebuff => isDebuff;
        public Sprite Icon => icon;
        public Color Colour => colour;
        /// <summary>The asset's description, or <see cref="GenerateDescription"/> when it has none.</summary>
        public string Description => string.IsNullOrEmpty(description) ? GenerateDescription() : description;

        /// <summary>This status's band on the health bar. Always opaque, because the bar's layers overlap.</summary>
        public Color BarColour
        {
            get
            {
                Color band = overrideBarColour ? barColour : colour;
                band.a = 1f;
                return band;
            }
        }

        /// <summary>Creates the runtime effect. <see cref="Combat"/> sets its data, owner and stacks afterwards.</summary>
        public virtual StatusEffect CreateEffect() => new StatusEffect();

        /// <summary>The status's tooltip card: name, Buff or Debuff, icon and <see cref="Description"/>.</summary>
        public virtual void BuildCard(TooltipCard card)
        {
            card.Title = DisplayName;
            card.Subtitle = isDebuff ? "Debuff" : "Buff";
            card.Body = Description;
            card.Icon = icon;
            card.IconColour = colour;
        }

        /// <summary>
        /// Tooltip text written from this status's settings, used when the asset has no description. Subclasses describe
        /// their own behaviour and tuning values; a plain status has none, so it returns null.
        /// </summary>
        protected virtual string GenerateDescription() => null;

        /// <summary>"1 stack" or "N stacks".</summary>
        protected static string StacksText(int stacks) => stacks == 1 ? "1 stack" : $"{stacks} stacks";

        /// <summary>A multiplier as a change, e.g. 1.5 → "50% more", 0.75 → "25% less".</summary>
        protected static string PercentChangeText(float multiplier)
        {
            int percent = Mathf.RoundToInt(Mathf.Abs(multiplier - 1f) * 100f);
            return $"{percent}% {(multiplier >= 1f ? "more" : "less")}";
        }

        [ContextMenu("Fill Description From Settings")]
        private void FillDescriptionFromSettings()
        {
#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(this, "Fill Description From Settings");
            description = GenerateDescription();
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
