using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The enemy's telegraphed intent: one <see cref="IntentSlotView"/> (its action asset's icon and the entry's number) per action, on the intent
    /// root. <see cref="CombatantView"/> tells it what to show; <see cref="EncounterView"/> plays its wind-up and fires
    /// each action's projectile from that action's slot. Animation settings are in canvas-independent units (scale
    /// multipliers, degrees, seconds).
    /// </summary>
    public class IntentView : MonoBehaviour
    {
        [Tooltip("The icon and text for one action, copied once per action. If it is in the scene (e.g. a child of this " +
                 "root), it is hidden at start and only its copies show.")]
        [SerializeField] private IntentSlotView slotTemplate;

        [Tooltip("Optional. Where copies go, e.g. an object with a Horizontal Layout Group. Defaults to the template's parent, or this object.")]
        [SerializeField] private Transform slotParent;

        [Header("New Intent")]
        [Min(0f)]
        [SerializeField] private float popInDuration = 0.25f;

        [Tooltip("Seconds between each slot starting to pop in.")]
        [Min(0f)]
        [SerializeField] private float popInStagger = 0.06f;

        [Tooltip("How far past full size a slot swells as it pops in. 0.3 = 30% bigger at the peak.")]
        [Min(0f)]
        [SerializeField] private float popInBump = 0.3f;

        [Header("Countdown Tick")]
        [Tooltip("How far past full size the whole intent swells each time its countdown ticks down. 0 = no punch.")]
        [Min(0f)]
        [SerializeField] private float tickBump = 0.15f;

        [Min(0f)]
        [SerializeField] private float tickDuration = 0.2f;

        [Header("Interrupted")]
        [Tooltip("Seconds the intent jolts when it is interrupted, while the new one pops in. 0 = no jolt.")]
        [Min(0f)]
        [SerializeField] private float interruptDuration = 0.3f;

        [Min(0f)]
        [SerializeField] private float interruptBump = 0.25f;

        [Tooltip("Degrees.")]
        [Min(0f)]
        [SerializeField] private float interruptAngle = 18f;

        [Tooltip("Rocks per second.")]
        [Min(0f)]
        [SerializeField] private float interruptFrequency = 10f;

        [Header("Firing")]
        [Tooltip("Seconds the intent shakes before its first action fires.")]
        [Min(0f)]
        [SerializeField] private float windUpDuration = 0.35f;

        [Tooltip("How far the intent swells during the wind-up. 0.2 = 20% bigger at the peak.")]
        [Min(0f)]
        [SerializeField] private float windUpBump = 0.2f;

        [Tooltip("How far the intent rocks side to side during the wind-up, in degrees.")]
        [Min(0f)]
        [SerializeField] private float windUpAngle = 8f;

        [Tooltip("Rocks per second during the wind-up.")]
        [Min(0f)]
        [SerializeField] private float windUpFrequency = 14f;

        [Tooltip("Seconds between one action firing and the next, so an Attack then a Block read as two beats.")]
        [Min(0f)]
        [SerializeField] private float actionGap = 0.25f;

        [Tooltip("Seconds between one hit of a multi-hit attack and the next.")]
        [Min(0f)]
        [SerializeField] private float hitGap = 0.12f;

        [Tooltip("How far a slot swells as its action fires (each hit, for a multi-hit attack).")]
        [Min(0f)]
        [SerializeField] private float fireBump = 0.4f;

        [Min(0f)]
        [SerializeField] private float fireDuration = 0.2f;

        [Tooltip("A fired slot fades to this until the next intent appears. 1 = stays fully visible.")]
        [Range(0f, 1f)]
        [SerializeField] private float firedAlpha = 0.35f;

        // One per action index; null where an action is empty.
        private readonly List<IntentSlotView> slots = new List<IntentSlotView>();
        private Vector3 restScale = Vector3.one;
        private Quaternion restRotation = Quaternion.identity;
        private Coroutine routine;
        private bool initialised;

        /// <summary>Seconds between one action firing and the next.</summary>
        public float ActionGap => actionGap;

        /// <summary>Seconds between one hit of a multi-hit attack and the next.</summary>
        public float HitGap => hitGap;

        private void Awake()
        {
            Init();
        }

        private void OnDisable()
        {
            // Disabling stops coroutines, so put the root back at rest.
            routine = null;
            if (!initialised) return;
            transform.localScale = restScale;
            transform.localRotation = restRotation;
        }

        /// <summary>
        /// Shows one slot per action of <paramref name="intent"/>, popping them in when <paramref name="animate"/> is set.
        /// Null clears it. <paramref name="interrupted"/> jolts the whole intent first, as the old one breaks off.
        /// </summary>
        public void Show(EnemyIntent intent, bool animate, bool interrupted = false)
        {
            Clear();
            if (animate && interrupted && interruptDuration > 0f) StartRootAnimation(Shake(interruptDuration, interruptBump, interruptAngle, interruptFrequency));
            if (intent == null || slotTemplate == null) return;

            Transform parent = slotParent != null ? slotParent : slotTemplate.transform.parent != null ? slotTemplate.transform.parent : transform;

            IReadOnlyList<IntentActionEntry> entries = intent.Actions;
            int shown = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                IntentActionEntry entry = entries[i];
                if (entry == null || entry.Action == null)
                {
                    slots.Add(null);
                    continue;
                }

                IntentSlotView slot = Instantiate(slotTemplate, parent, false);
                slot.name = $"Intent Slot {i} ({entry.Action.name})";
                slot.gameObject.SetActive(true);
                slot.Set(entry.Action.Icon, entry.DescribeAmount());
                if (animate) slot.PopIn(shown * popInStagger, popInBump, popInDuration);
                slots.Add(slot);
                shown++;
            }
        }

        /// <summary>Removes every slot.</summary>
        public void Clear()
        {
            Init();
            foreach (IntentSlotView slot in slots)
            {
                if (slot == null) continue;
                // Hidden now, so a layout group doesn't make room for it until it is destroyed at the end of the frame.
                slot.gameObject.SetActive(false);
                Destroy(slot.gameObject);
            }
            slots.Clear();
        }

        /// <summary>Punches the whole intent, for its countdown ticking down.</summary>
        public void PunchTick()
        {
            if (tickBump <= 0f || tickDuration <= 0f) return;
            StartRootAnimation(Punch(tickBump, tickDuration));
        }

        /// <summary>Starts the shake before the intent's first action fires. Returns its length in seconds (0 if it can't play).</summary>
        public float PlayWindUp()
        {
            if (windUpDuration <= 0f || !isActiveAndEnabled) return 0f;
            StartRootAnimation(Shake(windUpDuration, windUpBump, windUpAngle, windUpFrequency));
            return windUpDuration;
        }

        /// <summary>
        /// Punches the slot of the action at <paramref name="actionIndex"/> as a projectile launches, and dims it on
        /// its <paramref name="lastHit"/>.
        /// </summary>
        public void Fire(int actionIndex, bool lastHit = true)
        {
            IntentSlotView slot = GetSlot(actionIndex);
            if (slot != null) slot.Fire(fireBump, fireDuration, lastHit ? firedAlpha : 1f);
        }

        /// <summary>Where the action at <paramref name="actionIndex"/> launches from: its slot, or this root if it has none.</summary>
        public Transform GetActionPoint(int actionIndex)
        {
            IntentSlotView slot = GetSlot(actionIndex);
            return slot != null ? slot.transform : transform;
        }

        private IntentSlotView GetSlot(int actionIndex)
        {
            return actionIndex >= 0 && actionIndex < slots.Count ? slots[actionIndex] : null;
        }

        private void Init()
        {
            if (initialised) return;

            initialised = true;
            restScale = transform.localScale;
            restRotation = transform.localRotation;
            // A template in the scene stays hidden; only its copies show. A prefab asset isn't in a scene and is left alone.
            if (slotTemplate != null && slotTemplate.gameObject.scene.IsValid()) slotTemplate.gameObject.SetActive(false);
        }

        private void StartRootAnimation(IEnumerator animation)
        {
            Init();
            if (routine != null) StopCoroutine(routine);
            routine = null;
            transform.localScale = restScale;
            transform.localRotation = restRotation;
            if (isActiveAndEnabled) routine = StartCoroutine(animation);
        }

        private IEnumerator Punch(float bump, float duration)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                transform.localScale = restScale * (1f + Mathf.Sin(elapsed / duration * Mathf.PI) * bump);
                yield return null;
            }
            transform.localScale = restScale;
            routine = null;
        }

        /// <summary>Swells and rocks side to side, both rising then easing back to rest by the end.</summary>
        private IEnumerator Shake(float duration, float bump, float maxAngle, float frequency)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float t = elapsed / duration;
                float envelope = Mathf.Sin(t * Mathf.PI);
                transform.localScale = restScale * (1f + envelope * bump);
                float angle = Mathf.Sin(elapsed * frequency * 2f * Mathf.PI) * maxAngle * envelope;
                transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
            transform.localScale = restScale;
            transform.localRotation = restRotation;
            routine = null;
        }
    }
}
