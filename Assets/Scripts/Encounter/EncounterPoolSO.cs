using System;
using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The enemies a run can meet, one group per encounter (level). A run has one encounter per level, in order, and
    /// each is a random enemy from that level's group (see <see cref="RunEncounters"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Encounter Pool", fileName = "EncounterPool")]
    public class EncounterPoolSO : ScriptableObject
    {
        [Serializable]
        public class Level
        {
            [Tooltip("One of these is picked at random, each equally likely, when the run starts.")]
            public List<EnemyDataSO> enemies = new List<EnemyDataSO>();
        }

        [Tooltip("One entry per encounter, in order: Element 0 is the first fight. The run has as many encounters as entries.")]
        [SerializeField] private List<Level> levels = new List<Level> { new Level(), new Level(), new Level(), new Level(), new Level() };

        /// <summary>The number of encounters in a run.</summary>
        public int LevelCount => levels.Count;

        /// <summary>
        /// A random enemy from level <paramref name="level"/>'s group (0-based), or null (with a warning) if the level
        /// doesn't exist or its group has no enemies. Empty slots in the group are skipped.
        /// </summary>
        public EnemyDataSO Pick(int level, System.Random rng)
        {
            if (level < 0 || level >= levels.Count)
            {
                Debug.LogWarning($"{name}: there is no level {level + 1} (the pool has {levels.Count}).", this);
                return null;
            }

            List<EnemyDataSO> candidates = new List<EnemyDataSO>();
            foreach (EnemyDataSO enemy in levels[level].enemies)
            {
                if (enemy != null) candidates.Add(enemy);
            }

            if (candidates.Count == 0)
            {
                Debug.LogWarning($"{name}: level {level + 1} has no enemies.", this);
                return null;
            }
            return candidates[rng.Next(candidates.Count)];
        }

        /// <summary>One random enemy per level, in order: a whole run's encounters. Entries are null for empty levels.</summary>
        public List<EnemyDataSO> PickRun(System.Random rng)
        {
            List<EnemyDataSO> run = new List<EnemyDataSO>(levels.Count);
            for (int i = 0; i < levels.Count; i++) run.Add(Pick(i, rng));
            return run;
        }
    }
}
