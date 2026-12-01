using System.Collections.Generic;
using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The run's encounters: one enemy per level of an <see cref="EncounterPoolSO"/>, picked at random when the run
    /// starts, and which one is next. Lives in the UI scene, which stays loaded, like <see cref="PlayerHealth"/>.
    /// <see cref="EncounterView"/> fights <see cref="CurrentEnemy"/> and calls <see cref="CompleteEncounter"/> after a win,
    /// so restarting a lost fight meets the same enemy.
    /// </summary>
    public class RunEncounters : Singleton<RunEncounters>
    {
        [Tooltip("The enemies each encounter can be (Create › GGO2026 › Encounter Pool).")]
        [SerializeField] private EncounterPoolSO pool;

        private readonly List<EnemyDataSO> enemies = new List<EnemyDataSO>();
        private readonly System.Random rng = new System.Random();

        /// <summary>The run's enemies in encounter order. An entry is null if its level had no enemies.</summary>
        public IReadOnlyList<EnemyDataSO> Enemies => enemies;

        /// <summary>The current encounter, 0-based: the number of fights won so far.</summary>
        public int Index { get; private set; }

        /// <summary>The number of encounters in the run.</summary>
        public int Count => enemies.Count;

        /// <summary>True once every encounter has been won.</summary>
        public bool IsComplete => Index >= enemies.Count;

        /// <summary>True during the run's last encounter: winning it wins the run.</summary>
        public bool IsFinalEncounter => enemies.Count > 0 && Index == enemies.Count - 1;

        /// <summary>The enemy of the current encounter, or null once the run is complete (or its level was empty).</summary>
        public EnemyDataSO CurrentEnemy => IsComplete ? null : enemies[Index];

        protected override void Awake()
        {
            base.Awake();
            if (instance != this) return;

            NewRun();
        }

        /// <summary>Picks a fresh enemy for every encounter and goes back to the first.</summary>
        public void NewRun()
        {
            enemies.Clear();
            Index = 0;

            if (pool == null)
            {
                Debug.LogError($"{name}: RunEncounters needs an Encounter Pool assigned.", this);
                return;
            }
            enemies.AddRange(pool.PickRun(rng));
        }

        /// <summary>Moves on to the next encounter. Call once the current one is won.</summary>
        public void CompleteEncounter()
        {
            if (!IsComplete) Index++;
        }
    }
}
