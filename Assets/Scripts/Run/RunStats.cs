using System;
using System.Collections.Generic;
using System.Globalization;

namespace ggo2026
{
    /// <summary>
    /// Counts what happened over one run (<see cref="RunStat"/>), with no presentation. Fed the board's events
    /// (<see cref="RecordBoard"/>), the fight's events as they are shown (<see cref="RecordCombat"/>) and the purse's changes
    /// (<see cref="RecordCoins"/>) by <see cref="PlayerRunStats"/>, which owns it. Times are passed in, so it never reads the clock.
    /// </summary>
    public class RunStats
    {
        private static readonly int StatCount = Enum.GetValues(typeof(RunStat)).Length;

        private readonly int[] counts = new int[StatCount];

        // Per RecordBoard call: the index of each tile's latest TileDestroyedEvent, and the destroys whose tile has already
        // been counted as triggered. A tile with several effects fires several TileEffectActivatedEvents for one destroy,
        // and a destroyed tile can be redrawn and destroyed again in the same resolve.
        private readonly Dictionary<Tile, int> lastDestroyedAt = new Dictionary<Tile, int>();
        private readonly HashSet<int> triggeredDestroys = new HashSet<int>();
        private readonly HashSet<Tile> triggeredWithoutDestroy = new HashSet<Tile>();

        private float? startTime;
        private float? endTime;

        /// <summary>True once the clock has started (the first fight began).</summary>
        public bool HasStarted => startTime.HasValue;

        /// <summary>True once <see cref="Finish"/> has been called.</summary>
        public bool IsFinished => endTime.HasValue;

        /// <summary>Whether the run was won. Only meaningful once <see cref="IsFinished"/>.</summary>
        public bool PlayerWon { get; private set; }

        /// <summary>Starts the run clock at <paramref name="now"/>. Does nothing if it has already started.</summary>
        public void StartClock(float now)
        {
            if (!startTime.HasValue) startTime = now;
        }

        /// <summary>
        /// Ends the run: stops the clock and records what is only known at the end. Later calls change nothing, so the
        /// first result stands.
        /// </summary>
        public void Finish(bool playerWon, float now, int deckSize, int charmCount)
        {
            if (IsFinished) return;

            StartClock(now);
            endTime = now;
            PlayerWon = playerWon;
            counts[(int)RunStat.FinalDeckSize] = deckSize;
            counts[(int)RunStat.CharmsCollected] = charmCount;
        }

        /// <summary>
        /// Undoes <see cref="Finish"/> so the run carries on (New Game+): counting starts again, and the clock picks up where
        /// it stopped, so the time between the finish and <paramref name="now"/> isn't counted. Does nothing unless finished.
        /// </summary>
        public void Resume(float now)
        {
            if (!IsFinished) return;

            if (startTime.HasValue) startTime += Math.Max(0f, now - endTime.Value);
            endTime = null;
        }

        /// <summary>Seconds the run has lasted: up to <paramref name="now"/>, or to its end once finished. 0 before it starts.</summary>
        public float GetDuration(float now)
        {
            if (!startTime.HasValue) return 0f;
            float end = endTime ?? now;
            return Math.Max(0f, end - startTime.Value);
        }

        /// <summary>A counted stat. <see cref="RunStat.RunDuration"/> is whole seconds; use <see cref="GetDuration"/> for more.</summary>
        public int Get(RunStat stat, float now)
        {
            if (stat == RunStat.RunDuration) return (int)GetDuration(now);
            int index = (int)stat;
            return index >= 0 && index < counts.Length ? counts[index] : 0;
        }

        /// <summary>The stat as shown on the end screen: durations as m:ss (h:mm:ss past an hour), counts with thousands separators.</summary>
        public string Format(RunStat stat, float now)
        {
            if (stat == RunStat.RunDuration)
            {
                TimeSpan time = TimeSpan.FromSeconds(Math.Floor(GetDuration(now)));
                return time.TotalHours >= 1
                    ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", (int)time.TotalHours, time.Minutes, time.Seconds)
                    : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", time.Minutes, time.Seconds);
            }
            return Get(stat, now).ToString("N0", CultureInfo.InvariantCulture);
        }

        /// <summary>The label used for a stat when its end screen line doesn't set one.</summary>
        public static string DefaultLabel(RunStat stat)
        {
            switch (stat)
            {
                case RunStat.SwapsCompleted: return "Swaps Completed";
                case RunStat.TilesMatched: return "Tiles Matched";
                case RunStat.TilesTriggered: return "Tiles Triggered";
                case RunStat.DamageDealt: return "Damage Dealt";
                case RunStat.DamageTaken: return "Damage Taken";
                case RunStat.CharmTriggers: return "Charm Triggers";
                case RunStat.RunDuration: return "Run Time";
                case RunStat.TilesDestroyed: return "Tiles Destroyed";
                case RunStat.MatchesMade: return "Matches Made";
                case RunStat.BiggestMatch: return "Biggest Match";
                case RunStat.LongestCascade: return "Longest Cascade";
                case RunStat.CombosCreated: return "Combos Created";
                case RunStat.HighestHit: return "Highest Hit";
                case RunStat.DamageBlocked: return "Damage Blocked";
                case RunStat.HealthHealed: return "Health Healed";
                case RunStat.BlockGained: return "Block Gained";
                case RunStat.StatusesApplied: return "Statuses Applied";
                case RunStat.TurnsTaken: return "Turns Taken";
                case RunStat.EnemiesDefeated: return "Enemies Defeated";
                case RunStat.CoinsEarned: return "Coins Earned";
                case RunStat.CoinsSpent: return "Coins Spent";
                case RunStat.FinalDeckSize: return "Deck Size";
                case RunStat.CharmsCollected: return "Charms Collected";
                default: return stat.ToString();
            }
        }

        /// <summary>
        /// Counts one board operation's events (a swap with its cascades, a fill, the victory finale). Call once per
        /// list the <see cref="Board"/> returns, as it is returned.
        /// </summary>
        public void RecordBoard(IReadOnlyList<BoardEvent> events)
        {
            if (events == null || IsFinished) return;

            lastDestroyedAt.Clear();
            triggeredDestroys.Clear();
            triggeredWithoutDestroy.Clear();
            int deepestCascade = 0;

            for (int i = 0; i < events.Count; i++)
            {
                switch (events[i])
                {
                    case SwapEvent swap:
                        if (swap.Accepted) Add(RunStat.SwapsCompleted, 1);
                        break;

                    case MatchEvent match:
                        int size = match.Group != null ? match.Group.Tiles.Count : 0;
                        Add(RunStat.MatchesMade, 1);
                        Add(RunStat.TilesMatched, size);
                        Max(RunStat.BiggestMatch, size);
                        deepestCascade = Math.Max(deepestCascade, match.Cascade);
                        break;

                    case ComboCreatedEvent _:
                        Add(RunStat.CombosCreated, 1);
                        break;

                    case TileDestroyedEvent destroyed:
                        Add(RunStat.TilesDestroyed, 1);
                        if (destroyed.Tile != null) lastDestroyedAt[destroyed.Tile] = i;
                        break;

                    case TileEffectActivatedEvent activated:
                        // Charm-fired effects have no tile.
                        if (activated.Tile == null) break;
                        bool firstForTile = lastDestroyedAt.TryGetValue(activated.Tile, out int destroyIndex)
                            ? triggeredDestroys.Add(destroyIndex)
                            : triggeredWithoutDestroy.Add(activated.Tile);
                        if (firstForTile) Add(RunStat.TilesTriggered, 1);
                        break;
                }
            }

            Max(RunStat.LongestCascade, deepestCascade);
        }

        /// <summary>Counts one fight event. Call once per event, e.g. as the fight's view shows it.</summary>
        public void RecordCombat(CombatEvent combatEvent, Combatant player, Combatant enemy)
        {
            if (combatEvent == null || IsFinished) return;

            Combatant target = combatEvent.Target;
            switch (combatEvent)
            {
                case DamageEvent damage:
                    if (target == enemy)
                    {
                        int hit = damage.Blocked + damage.HealthLost;
                        Add(RunStat.DamageDealt, hit);
                        Max(RunStat.HighestHit, hit);
                    }
                    else if (target == player)
                    {
                        Add(RunStat.DamageTaken, damage.HealthLost);
                        Add(RunStat.DamageBlocked, damage.Blocked);
                    }
                    break;

                case HealedEvent healed:
                    if (target == player) Add(RunStat.HealthHealed, healed.Amount);
                    break;

                case BlockChangedEvent block:
                    if (target == player && block.NewBlock > block.OldBlock) Add(RunStat.BlockGained, block.NewBlock - block.OldBlock);
                    break;

                case StatusChangedEvent status:
                    if (target == enemy && status.WasApplied && !status.IsReaction && status.NewStacks > 0) Add(RunStat.StatusesApplied, 1);
                    break;

                case TurnStartedEvent _:
                    if (target == player) Add(RunStat.TurnsTaken, 1);
                    break;

                case CharmTriggeredEvent _:
                    Add(RunStat.CharmTriggers, 1);
                    break;

                case CombatantDiedEvent _:
                    if (target == enemy) Add(RunStat.EnemiesDefeated, 1);
                    break;
            }
        }

        /// <summary>Counts a change to the run's coins, e.g. from <see cref="CoinPurse.Changed"/>.</summary>
        public void RecordCoins(int oldAmount, int newAmount)
        {
            if (IsFinished) return;

            if (newAmount > oldAmount) Add(RunStat.CoinsEarned, newAmount - oldAmount);
            else if (newAmount < oldAmount) Add(RunStat.CoinsSpent, oldAmount - newAmount);
        }

        private void Add(RunStat stat, int amount)
        {
            if (amount > 0) counts[(int)stat] += amount;
        }

        private void Max(RunStat stat, int value)
        {
            int index = (int)stat;
            if (value > counts[index]) counts[index] = value;
        }
    }
}
