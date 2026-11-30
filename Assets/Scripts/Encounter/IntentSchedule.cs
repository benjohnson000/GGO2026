using System;
using System.Collections.Generic;

namespace ggo2026
{
    /// <summary>
    /// Decides which intent an enemy shows next, for one fight. Plain C#, made by <see cref="EnemyDataSO.CreateIntentSchedule"/>.
    /// <list type="number">
    /// <item>While an interrupt sequence is running, its intents in order.</item>
    /// <item>Otherwise the startup intents in order, each once.</item>
    /// <item>Then a weighted random pick from the random pool, every turn.</item>
    /// </list>
    /// An interrupt (<see cref="Interrupt"/>) starts the interrupt sequence from its first intent, even if one was
    /// already running. A startup intent that was interrupted counts as played, so after the sequence the startup
    /// intents carry on from the one after it.
    /// </summary>
    public class IntentSchedule
    {
        private readonly IReadOnlyList<EnemyIntent> startup;
        private readonly IReadOnlyList<EnemyIntent> interrupt;
        private readonly IReadOnlyList<EnemyIntent> randomPool;
        private readonly IReadOnlyList<int> randomWeights;
        private readonly Random rng;

        private int startupIndex;

        // Index of the next interrupt intent, or -1 while no interrupt sequence is running.
        private int interruptIndex = -1;

        /// <param name="randomPool">The random pool's intents, matched by index with <paramref name="randomWeights"/>.</param>
        public IntentSchedule(IReadOnlyList<EnemyIntent> startup, IReadOnlyList<EnemyIntent> interrupt,
                              IReadOnlyList<EnemyIntent> randomPool, IReadOnlyList<int> randomWeights, Random rng)
        {
            this.startup = startup ?? Array.Empty<EnemyIntent>();
            this.interrupt = interrupt ?? Array.Empty<EnemyIntent>();
            this.randomPool = randomPool ?? Array.Empty<EnemyIntent>();
            this.randomWeights = randomWeights ?? Array.Empty<int>();
            this.rng = rng ?? new Random();
            if (this.randomWeights.Count != this.randomPool.Count) throw new ArgumentException("Each random intent needs a weight.", nameof(randomWeights));
        }

        /// <summary>A schedule with no intents: the enemy never acts.</summary>
        public static IntentSchedule Empty => new IntentSchedule(null, null, null, null, null);

        /// <summary>True if the random pool has intents, so the enemy keeps acting once its startup intents are done.</summary>
        public bool HasRandomIntents => randomPool.Count > 0;

        /// <summary>True if there is nothing to show at all.</summary>
        public bool IsEmpty => startup.Count == 0 && interrupt.Count == 0 && randomPool.Count == 0;

        /// <summary>True while the interrupt sequence is running.</summary>
        public bool IsInterrupted => interruptIndex >= 0;

        /// <summary>How many interrupts have switched the intent so far, so a caller can tell if one happened in between.</summary>
        public int InterruptCount { get; private set; }

        /// <summary>The intent to show for the coming turn, moving the schedule on. Null when there is none.</summary>
        public EnemyIntent Next()
        {
            if (interruptIndex >= 0)
            {
                if (interruptIndex < interrupt.Count) return interrupt[interruptIndex++];
                interruptIndex = -1;
            }

            if (startupIndex < startup.Count) return startup[startupIndex++];
            return PickRandom();
        }

        /// <summary>
        /// Starts the interrupt sequence from the top and returns its first intent, to show at once. Null (and nothing
        /// changes) when there are no interrupt intents.
        /// </summary>
        public EnemyIntent Interrupt()
        {
            if (interrupt.Count == 0) return null;

            interruptIndex = 1;
            InterruptCount++;
            return interrupt[0];
        }

        private EnemyIntent PickRandom()
        {
            int total = 0;
            for (int i = 0; i < randomPool.Count; i++) total += randomWeights[i];
            if (total <= 0) return null;

            int roll = rng.Next(total);
            for (int i = 0; i < randomPool.Count; i++)
            {
                roll -= randomWeights[i];
                if (roll < 0) return randomPool[i];
            }
            return null;
        }
    }
}
