namespace ggo2026
{
    /// <summary>
    /// One hit on its way through the damage pipeline. Listeners may change <see cref="Amount"/> while it is
    /// being modified; once the <see cref="DamageEvent"/> is logged it holds the final amount.
    /// </summary>
    public class DamageInfo
    {
        /// <summary>Who dealt the damage, or null when nobody did (poison, the environment).</summary>
        public Combatant Source { get; }
        public Combatant Target { get; }
        public DamageKind Kind { get; }

        /// <summary>Colour of the tile that caused the damage, or <see cref="TileColour.None"/>. For weaknesses, resistances and charms.</summary>
        public TileColour Colour { get; }

        /// <summary>Damage before block. Modifiers change this; it is clamped to 0 or more before block applies.</summary>
        public int Amount { get; set; }

        /// <summary>True if block does not absorb this hit.</summary>
        public bool IgnoresBlock { get; set; }

        /// <summary>The status that dealt this hit (poison, Thorns, Dread), or null. Lets views show where it came from.</summary>
        public StatusDataSO SourceStatus { get; set; }

        /// <summary>
        /// The tile whose effect dealt this hit directly (<see cref="DealDamageEffect"/>), or null for anything else:
        /// statuses, enemies, charms, and effects a charm fired. For "whenever a tile deals damage" triggers.
        /// </summary>
        public Tile SourceTile { get; set; }

        /// <summary>
        /// The charm that dealt this hit itself, or null. The fight's view flies it from the charm's icon in the charm's
        /// <see cref="CharmDataSO.HitProjectile"/>, once everything before it has been shown.
        /// </summary>
        public CharmDataSO SourceCharm { get; set; }

        public DamageInfo(Combatant source, Combatant target, int amount, DamageKind kind = DamageKind.Attack, TileColour colour = TileColour.None)
        {
            Source = source;
            Target = target;
            Amount = amount;
            Kind = kind;
            Colour = colour;
        }
    }
}
