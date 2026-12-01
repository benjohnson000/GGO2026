using TMPro;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Shows <see cref="PlayerHealth"/> as "current/max" text, e.g. in the UI scene's top bar, so health can be seen
    /// between fights. Follows <see cref="PlayerHealth.Changed"/>, so during a fight it shows the health the fight
    /// started at until the fight records its result.
    /// </summary>
    public class PlayerHealthView : MonoBehaviour
    {
        [Tooltip("Shows the player's health.")]
        [SerializeField] private TMP_Text healthText;

        [Tooltip("Format for the text: {0} is current health, {1} is max health.")]
        [SerializeField] private string format = "{0}/{1}";

        private PlayerHealth health;

        private void OnEnable()
        {
            TrySubscribe();
        }

        // PlayerHealth is in this scene but may wake after this object.
        private void Start()
        {
            TrySubscribe();
            if (health == null) Debug.LogError($"{name}: no PlayerHealth found, so health is not shown.", this);
            if (healthText == null) Debug.LogError($"{name}: PlayerHealthView has no Health Text assigned.", this);
        }

        private void OnDisable()
        {
            if (health != null) health.Changed -= OnChanged;
            health = null;
        }

        private void TrySubscribe()
        {
            if (health != null) return;

            health = PlayerHealth.instance;
            if (health == null) return;

            health.Changed += OnChanged;
            OnChanged(health.Current, health.Max);
        }

        private void OnChanged(int current, int max)
        {
            if (healthText != null) healthText.text = string.Format(format, current, max);
        }
    }
}
