using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Owns the run's <see cref="Deck"/>, seeded from <see cref="startingDeck"/> on Awake. Lives in the UI scene, which
    /// stays loaded, so the deck carries over between fights: each fight builds its pool from it, and tile rewards add
    /// to it. Stands in for run state until that exists.
    /// </summary>
    public class PlayerDeck : Singleton<PlayerDeck>
    {
        [Tooltip("The tiles the run starts with.")]
        [SerializeField] private StartingDeckSO startingDeck;

        /// <summary>The run's deck. Null before Awake.</summary>
        public Deck Deck { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            if (instance != this) return;

            Deck = new Deck();
            if (startingDeck != null) startingDeck.AddTo(Deck);
            else Debug.LogWarning($"{name}: PlayerDeck has no Starting Deck, so the deck starts empty and every tile is a filler.", this);
        }
    }
}
