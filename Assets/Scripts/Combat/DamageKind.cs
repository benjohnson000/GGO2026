namespace ggo2026
{
    /// <summary>Where damage came from, so modifiers can tell attacks from status ticks.</summary>
    public enum DamageKind
    {
        /// <summary>Tile effects and enemy attacks.</summary>
        Attack,

        /// <summary>Status effects such as poison.</summary>
        Status,

        /// <summary>Damage dealt back by Thorns. Not an attack, so Strength, Weak, Vulnerable and Thorns ignore it.</summary>
        Thorns,

        /// <summary>The killing hit from Dread: all remaining health, ignoring block.</summary>
        Dread,
    }
}
