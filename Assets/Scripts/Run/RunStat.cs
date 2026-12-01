namespace ggo2026
{
    /// <summary>
    /// A number <see cref="RunStats"/> keeps about the run, for the <see cref="EndScreen"/>. Serialized in
    /// <see cref="EndScreenConfigSO"/>: only append new values, never reorder or remove.
    /// </summary>
    public enum RunStat
    {
        /// <summary>Accepted swaps (rejected swaps that bounce back don't count).</summary>
        SwapsCompleted,
        /// <summary>Tiles in every match group, cascades included.</summary>
        TilesMatched,
        /// <summary>Tiles whose effects fired (a tile with several effects counts once per time it fires).</summary>
        TilesTriggered,
        /// <summary>Damage the enemies took from every source, block included, overkill included.</summary>
        DamageDealt,
        /// <summary>Health the player lost (damage absorbed by block doesn't count).</summary>
        DamageTaken,
        /// <summary>Times any charm triggered.</summary>
        CharmTriggers,
        /// <summary>Seconds from the first fight's start to the end of the run.</summary>
        RunDuration,
        /// <summary>Tiles that left the board for any reason: matched, cleared by effects, the victory finale.</summary>
        TilesDestroyed,
        /// <summary>Match groups made, cascades included.</summary>
        MatchesMade,
        /// <summary>Most tiles in one match group.</summary>
        BiggestMatch,
        /// <summary>Most cascades after one swap (0 when no swap ever cascaded).</summary>
        LongestCascade,
        /// <summary>Combo tiles made (Striped, Colour Bomb, Bomb...).</summary>
        CombosCreated,
        /// <summary>The biggest single hit on an enemy.</summary>
        HighestHit,
        /// <summary>Damage the player's block absorbed.</summary>
        DamageBlocked,
        /// <summary>Health the player healed, in fights (Rest heals outside fights and isn't counted).</summary>
        HealthHealed,
        /// <summary>Block the player gained.</summary>
        BlockGained,
        /// <summary>Statuses newly applied to enemies.</summary>
        StatusesApplied,
        /// <summary>Player turns started.</summary>
        TurnsTaken,
        /// <summary>Enemies killed.</summary>
        EnemiesDefeated,
        /// <summary>Coins gained from every source.</summary>
        CoinsEarned,
        /// <summary>Coins spent (the shop).</summary>
        CoinsSpent,
        /// <summary>Tiles in the deck when the run ended.</summary>
        FinalDeckSize,
        /// <summary>Charms held when the run ended.</summary>
        CharmsCollected,
    }
}
