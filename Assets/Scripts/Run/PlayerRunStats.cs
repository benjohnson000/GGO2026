using System.Collections.Generic;
using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Owns the run's <see cref="RunStats"/>. Lives in the UI scene, which stays loaded through the run, like
    /// <see cref="PlayerHealth"/>; a new run reloads that scene, so the stats start over with it. The fight's views feed it:
    /// <see cref="BoardView"/> each board operation's events, <see cref="EncounterView"/> each fight event as it is shown.
    /// Coins are counted from the run's <see cref="CoinPurse"/>. The <see cref="EndScreen"/> reads it.
    /// </summary>
    public class PlayerRunStats : Singleton<PlayerRunStats>
    {
        private CoinPurse purse;

        /// <summary>The run's stats. Null on a duplicate that is about to destroy itself.</summary>
        public RunStats Stats { get; private set; }

        /// <summary>The time the stats' clock runs on: real time, so pauses and slow motion don't change the run time.</summary>
        public static float Now => Time.unscaledTime;

        protected override void Awake()
        {
            base.Awake();
            if (instance != this) return;

            Stats = new RunStats();
        }

        // Start, not Awake: CoinsView, which owns the purse, may wake after this.
        private void Start()
        {
            if (instance != this) return;

            CoinsView coins = CoinsView.instance;
            purse = coins != null ? coins.Purse : null;
            if (purse != null) purse.Changed += OnCoinsChanged;
            else Debug.LogWarning($"{name}: no CoinsView found, so coins earned and spent aren't counted.", this);
        }

        protected override void OnDestroy()
        {
            if (purse != null) purse.Changed -= OnCoinsChanged;
            base.OnDestroy();
        }

        /// <summary>Called as a fight starts. The first one starts the run clock.</summary>
        public void StartClock()
        {
            Stats?.StartClock(Now);
        }

        /// <summary>Counts one board operation's events (see <see cref="RunStats.RecordBoard"/>).</summary>
        public void RecordBoard(IReadOnlyList<BoardEvent> events)
        {
            Stats?.RecordBoard(events);
        }

        /// <summary>Counts one fight event (see <see cref="RunStats.RecordCombat"/>).</summary>
        public void RecordCombat(CombatEvent combatEvent, Combat combat)
        {
            if (combat != null) Stats?.RecordCombat(combatEvent, combat.Player, combat.Enemy);
        }

        /// <summary>Ends the run: stops the clock and records the deck size and charm count. Only the first call counts.</summary>
        public void Finish(bool playerWon)
        {
            if (Stats == null) return;

            PlayerDeck deck = PlayerDeck.instance;
            PlayerCharms charms = PlayerCharms.instance;
            int deckSize = deck != null && deck.Deck != null ? deck.Deck.Count : 0;
            int charmCount = charms != null ? charms.Charms.Count : 0;
            Stats.Finish(playerWon, Now, deckSize, charmCount);
        }

        /// <summary>Carries the run on after <see cref="Finish"/> (New Game+); see <see cref="RunStats.Resume"/>.</summary>
        public void Resume()
        {
            Stats?.Resume(Now);
        }

        private void OnCoinsChanged(int oldAmount, int newAmount)
        {
            Stats.RecordCoins(oldAmount, newAmount);
        }
    }
}
