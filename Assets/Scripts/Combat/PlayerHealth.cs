using System;
using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The player's health between fights. Lives in the UI scene, which stays loaded, so health carries over: each
    /// fight starts the player at <see cref="Current"/> and records what is left when it is won. Events (Rest) heal it
    /// outside fights. Stands in for run state until that exists.
    /// </summary>
    public class PlayerHealth : Singleton<PlayerHealth>
    {
        [Tooltip("The player's data; the run starts at its max health. Use the same asset as the Game scene's EncounterView.")]
        [SerializeField] private CombatantDataSO playerData;

        [Tooltip("Off: every fight starts at full health, as before health carried over.")]
        [SerializeField] private bool carryOver = true;

        /// <summary>Raised after every change, with the new health and max health.</summary>
        public event Action<int, int> Changed;

        public int Current { get; private set; }
        public int Max { get; private set; }

        /// <summary>Health the next fight starts the player at, or -1 for full health.</summary>
        public int StartingHealth => carryOver ? Current : -1;

        protected override void Awake()
        {
            base.Awake();
            if (instance != this) return;

            if (playerData == null)
            {
                Debug.LogError($"{name}: PlayerHealth needs Player Data assigned, so it knows the player's max health.", this);
                Max = 1;
            }
            else
            {
                Max = playerData.MaxHealth;
            }
            Current = Max;
        }

        /// <summary>Heals up to <paramref name="amount"/>, never past <see cref="Max"/>. Returns how much was healed.</summary>
        public int Heal(int amount)
        {
            int healed = Mathf.Clamp(amount, 0, Max - Current);
            if (healed > 0) Set(Current + healed, Max);
            return healed;
        }

        /// <summary>
        /// Raises max health by <paramref name="amount"/> and heals the same amount (lowers it for a negative amount,
        /// keeping health at or below the new max). Max stays at least 1. Used by charms such as Max Health outside fights;
        /// the next fight starts with the new max.
        /// </summary>
        public void ChangeMax(int amount)
        {
            if (amount == 0) return;

            int max = Mathf.Max(1, Max + amount);
            int health = amount > 0 ? Current + amount : Current;
            Set(Mathf.Clamp(health, 0, max), max);
        }

        /// <summary>Stores what a fight left the player with, e.g. once it is won.</summary>
        public void Record(int health, int maxHealth)
        {
            int max = Mathf.Max(1, maxHealth);
            Set(Mathf.Clamp(health, 0, max), max);
        }

        /// <summary>Back to full health, e.g. when a lost fight is restarted (there is no run reset yet).</summary>
        public void ResetToFull()
        {
            Set(Max, Max);
        }

        private void Set(int health, int max)
        {
            Current = health;
            Max = max;
            Changed?.Invoke(Current, Max);
        }
    }
}
