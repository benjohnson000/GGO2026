using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// A reusable kind of move an enemy intent can make, e.g. "Attack", "Heavy Attack" or "Apply Poison". It holds
    /// what every use shares (the rules, icon and projectile); each <see cref="IntentActionEntry"/> on an enemy's
    /// intent points at one and sets the amount (and hits, for attacks). Shared by every enemy and fight, so it must
    /// keep no per-fight state.
    /// </summary>
    public abstract class IntentActionSO : ScriptableObject
    {
        [Header("Presentation")]
        [Tooltip("Shown on the intent for each entry using this action.")]
        [SerializeField] private Sprite icon;

        [Tooltip("Optional. How this action flies from its intent icon to whoever it affects (the player, or the enemy itself). " +
                 "Empty uses EncounterView's default projectile.")]
        [SerializeField] private ProjectileStyleSO projectile;

        [Tooltip("Tints the projectile and its impact when the style has Tint With Tile Colour on. White keeps the art's own colours.")]
        [SerializeField] private Color projectileColour = Color.white;

        public Sprite Icon => icon;

        /// <summary>The projectile style, or null for the default. Presentation only.</summary>
        public ProjectileStyleSO Projectile => projectile;

        /// <summary>The colour <see cref="Projectile"/> is tinted with. Presentation only.</summary>
        public Color ProjectileColour => projectileColour;

        /// <summary>True if an entry's hit count means anything for this action, so the inspector shows it.</summary>
        public virtual bool UsesHits => false;

        /// <summary>True if an entry's status means anything for this action, so the inspector shows it.</summary>
        public virtual bool UsesStatus => false;

        /// <summary>
        /// One use of <paramref name="entry"/> (one hit, for attacks; <see cref="Encounter"/> calls this once per hit),
        /// or null for none.
        /// </summary>
        public abstract CombatAction CreateAction(Combat combat, Combatant enemy, IntentActionEntry entry);

        /// <summary>Short text, e.g. "Attack 6x3", used for the intent's name when it has no label.</summary>
        public abstract string Describe(IntentActionEntry entry);

        /// <summary>The number shown beside the icon, e.g. "6" or "6x3". Empty shows none.</summary>
        public virtual string DescribeAmount(IntentActionEntry entry)
        {
            return entry.Hits > 1 ? $"{entry.Amount}x{entry.Hits}" : entry.Amount.ToString();
        }

        /// <summary>
        /// Adds <paramref name="entry"/>'s line to the intent's tooltip, with live numbers when <see cref="EffectDescriber.Combat"/>
        /// is set (its <see cref="EffectDescriber.Owner"/> is the enemy), plus a keyword card for anything it mentions.
        /// Must change nothing. Defaults to <see cref="Describe"/>.
        /// </summary>
        public virtual void DescribeTooltip(EffectDescriber describer, IntentActionEntry entry)
        {
            describer.AddLine(Describe(entry) + ".");
        }
    }
}
