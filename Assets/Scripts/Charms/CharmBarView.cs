using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Shows the run's charms (<see cref="PlayerCharms"/>) as a row of <see cref="CharmIconView"/>s, one per charm in
    /// the order gained, and pulses a charm's icon whenever a fight shows it triggering. Icons are made as children of
    /// this object, so lay them out with a layout group on it. Lives in the UI scene's top bar.
    /// </summary>
    public class CharmBarView : MonoBehaviour
    {
        [Tooltip("Copied for each charm. Needs a CharmIconView on its root.")]
        [SerializeField] private CharmIconView iconPrefab;

        private readonly List<CharmIconView> icons = new List<CharmIconView>();
        private PlayerCharms charms;

        /// <summary>The enabled charm bar, or null. Other scenes use it to find where a charm's icon is.</summary>
        public static CharmBarView Active { get; private set; }

        /// <summary>
        /// The world position of <paramref name="charm"/>'s first icon, e.g. for a laser fired from it. The UI canvas is
        /// world space, so this is in the same space as the board. False if no icon shows that charm.
        /// </summary>
        public static bool TryGetIconPosition(CharmDataSO charm, out Vector3 position)
        {
            if (Active != null && charm != null)
            {
                foreach (CharmIconView icon in Active.icons)
                {
                    if (icon == null || icon.Charm != charm) continue;
                    position = icon.transform.position;
                    return true;
                }
            }
            position = default;
            return false;
        }

        private void OnEnable()
        {
            Active = this;
            TrySubscribe();
        }

        // PlayerCharms is in this scene but may wake after this object.
        private void Start()
        {
            TrySubscribe();
            if (charms == null) Debug.LogError($"{name}: no PlayerCharms found, so the charm bar stays empty.", this);
            if (iconPrefab == null) Debug.LogError($"{name}: CharmBarView has no Icon Prefab assigned.", this);
            Rebuild();
        }

        private void OnDisable()
        {
            if (Active == this) Active = null;
            if (charms == null) return;

            charms.Changed -= Rebuild;
            charms.TriggerShown -= OnTriggerShown;
            charms.CounterShown -= OnCounterShown;
            charms = null;
        }

        private void TrySubscribe()
        {
            if (charms != null) return;

            charms = PlayerCharms.instance;
            if (charms == null) return;

            charms.Changed += Rebuild;
            charms.TriggerShown += OnTriggerShown;
            charms.CounterShown += OnCounterShown;
        }

        /// <summary>Remakes every icon. Charms change rarely, so there is no need to keep icons between changes.</summary>
        private void Rebuild()
        {
            // Read first: the first read adds the starting charms, which raises Changed and rebuilds from inside here.
            IReadOnlyList<CharmDataSO> held = charms != null ? charms.Charms : null;

            foreach (CharmIconView icon in icons)
            {
                if (icon != null) Destroy(icon.gameObject);
            }
            icons.Clear();
            if (held == null || iconPrefab == null) return;

            foreach (CharmDataSO charm in held)
            {
                if (charm == null) continue;

                CharmIconView icon = CharmIconView.Create(iconPrefab, transform, charm);
                // Keeps a counter shown before this rebuild (e.g. a charm gained mid-fight).
                icon.SetCount(charms.GetShownCounter(charm));
                icons.Add(icon);
            }
        }

        private void OnCounterShown(CharmDataSO charm, int? value)
        {
            // Copies of a charm held twice share the counter, since the event doesn't say which one set it.
            foreach (CharmIconView icon in icons)
            {
                if (icon != null && icon.Charm == charm) icon.SetCount(value);
            }
        }

        private void OnTriggerShown(CharmDataSO charm)
        {
            if (charm == null || !charm.PulseOnTrigger) return;

            // Every copy of a charm held twice pulses, since the event doesn't say which one fired.
            foreach (CharmIconView icon in icons)
            {
                if (icon != null && icon.Charm == charm) icon.PlayTrigger();
            }
        }
    }
}
