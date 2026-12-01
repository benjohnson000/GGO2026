using System;
using benjohnson;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// Placeholder UI for one <see cref="Combatant"/>: name, health bar with block, and a row of status icons.
    /// It shows the values from the events it is given, not the live combatant, so it stays in step with playback.
    /// Every reference is optional.
    /// </summary>
    public class CombatantView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;

        [Tooltip("The bar, health number and block. Its references and settings are assigned on the HealthBarView itself.")]
        [SerializeField] private HealthBarView healthBar;

        [Tooltip("Optional. Where status icons go. Without it, statuses aren't shown.")]
        [SerializeField] private StatusRowView statusRow;

        [Tooltip("Enemy only: the telegraphed intent, one icon and number per action. Empty while there is no intent. " +
                 "Hovering it shows the intent's tooltip, so leave Raycast Target on for its icons.")]
        [SerializeField] private IntentView intentView;

        [Tooltip("Optional. Where projectiles from tiles land, e.g. the portrait. Defaults to this object's pivot.")]
        [SerializeField] private Transform hitPoint;

        [Tooltip("Optional. Shows the combatant's poses (set on its CombatantDataSO). Defaults to an Image on the hit point, i.e. the portrait.")]
        [SerializeField] private Image portrait;

        [Header("Hit Sounds")]
        [Tooltip("Optional. Played when a hit costs this combatant health, as the hit is shown.")]
        [FormerlySerializedAs("damageSound")]
        [SerializeField] private SoundProfileSO damageUnblockedSound;

        [Tooltip("Optional. Played when block absorbs a hit and some block is left.")]
        [SerializeField] private SoundProfileSO damageBlockedSound;

        [Tooltip("Optional. Played when a hit takes block to 0. A hit that also gets through to health plays the unblocked sound too.")]
        [SerializeField] private SoundProfileSO shieldBrokenSound;

        [Tooltip("Optional. Flashed when this combatant loses health, as the hit is shown. Defaults to a GraphicFlash on the hit point, i.e. the portrait. Its colour and duration are set on the GraphicFlash.")]
        [SerializeField] private GraphicFlash portraitFlash;

        private int health;
        private int maxHealth;
        private int block;
        private bool dead;
        private EnemyIntent intentData;
        private int countdown;
        private Combat combat;
        private readonly IntentTooltipSource intentTooltip = new IntentTooltipSource();
        private TooltipTrigger intentTrigger;
        private DamagePreview preview;
        private CombatantPoses poses;
        private CombatantPose pose;
        private float poseTimeLeft;

        public Combatant Combatant { get; private set; }

        /// <summary>
        /// Raised with the shown health and max health when <see cref="Bind"/> is called and whenever a played event
        /// changes them, so other displays (e.g. the top bar) can stay in step with playback.
        /// </summary>
        public event Action<int, int> HealthShown;

        /// <summary>Where projectiles from tiles aimed at this combatant land.</summary>
        public Transform HitPoint => hitPoint != null ? hitPoint : transform;

        /// <summary>The intent display, or null (e.g. on the player).</summary>
        public IntentView IntentView => intentView;

        /// <summary>Shows <paramref name="combatant"/> as it is right now.</summary>
        /// <param name="damagePreview">Its current <see cref="Combat.PreviewDamage"/>, for the health bar.</param>
        /// <param name="combatantPoses">Its portrait sprites, from its <see cref="CombatantDataSO"/>. Null leaves the portrait as it is.</param>
        /// <param name="fight">The fight it is in, for live numbers in the intent's tooltip. Null shows base numbers.</param>
        public void Bind(Combatant combatant, DamagePreview damagePreview, CombatantPoses combatantPoses = null, Combat fight = null)
        {
            Combatant = combatant;
            combat = fight;
            intentData = null;
            if (intentView != null && intentTrigger == null)
            {
                // One already on the intent root is used as it is. Hovering any of its icons reaches it.
                if (!intentView.TryGetComponent(out intentTrigger)) intentTrigger = intentView.gameObject.AddComponent<TooltipTrigger>();
            }
            preview = damagePreview;
            poses = combatantPoses;
            if (portrait == null && hitPoint != null) portrait = hitPoint.GetComponent<Image>();
            health = combatant.Health;
            maxHealth = combatant.MaxHealth;
            block = combatant.Block;
            dead = combatant.IsDead;
            countdown = combatant.IntentCountdown;
            if (intentView != null) intentView.Clear();

            if (statusRow != null)
            {
                statusRow.ResetRow();
                // What is already active appears without animating.
                foreach (StatusEffect status in combatant.Statuses) statusRow.SetStatus(status.Data, status.Stacks, false, false);
            }

            if (healthBar != null) healthBar.ResetBar(health, maxHealth);

            SetPose(dead ? CombatantPose.Defeated : CombatantPose.Idle, 0f);
            Refresh();
            HealthShown?.Invoke(health, maxHealth);
        }

        /// <summary>
        /// Shows the attack pose for a hit this combatant deals. <see cref="EncounterView"/> calls it as a tile's
        /// projectile launches, or as the hit is shown when nothing flies.
        /// </summary>
        public void ShowAttack()
        {
            if (poses != null) SetPose(CombatantPose.Attack, poses.AttackDuration);
        }

        private void Update()
        {
            if (poseTimeLeft <= 0f) return;

            poseTimeLeft -= Time.deltaTime;
            if (poseTimeLeft <= 0f) SetPose(CombatantPose.Idle, 0f);
        }

        /// <summary>
        /// Puts <paramref name="newPose"/> on the portrait, held for <paramref name="duration"/> seconds before idle
        /// (0 = until changed). Defeated is final and nothing replaces it.
        /// </summary>
        private void SetPose(CombatantPose newPose, float duration)
        {
            if (dead && newPose != CombatantPose.Defeated) return;

            pose = newPose;
            poseTimeLeft = duration;

            if (poses == null || portrait == null) return;
            Sprite sprite = poses.Get(newPose);
            if (sprite != null) portrait.sprite = sprite;
        }

        /// <summary>Updates the display from one event. An event about the other combatant can only change this one's damage preview.</summary>
        public void Apply(CombatEvent combatEvent)
        {
            if (Combatant == null) return;

            DamagePreview newPreview = combatEvent.GetPreview(Combatant);
            if (newPreview != null) preview = newPreview;

            if (combatEvent.Target != Combatant)
            {
                RefreshHealthBar();
                return;
            }

            int healthBefore = health;
            int maxBefore = maxHealth;
            switch (combatEvent)
            {
                case MaxHealthChangedEvent maxChanged:
                    maxHealth = maxChanged.NewMaxHealth;
                    health = maxChanged.HealthAfter;
                    if (healthBar != null) healthBar.SetMaxHealth(maxHealth);
                    break;
                case DamageEvent damage:
                    health = damage.HealthAfter;
                    block = damage.BlockAfter;
                    PlayHitFeedback(damage);
                    break;
                case HealedEvent healed:
                    health = healed.HealthAfter;
                    break;
                case BlockChangedEvent blockChanged:
                    block = blockChanged.NewBlock;
                    // Block cleared, e.g. at turn start: the same break as a hit, but silent.
                    if (blockChanged.OldBlock > 0 && blockChanged.NewBlock == 0 && healthBar != null) healthBar.BreakBlock();
                    break;
                case StatusChangedEvent status:
                    if (statusRow != null) statusRow.SetStatus(status.Status, status.NewStacks, true, status.WasRemoved);
                    break;
                case CombatantDiedEvent _:
                    dead = true;
                    intentData = null;
                    if (intentView != null) intentView.Clear();
                    SetPose(CombatantPose.Defeated, 0f);
                    break;
                case IntentChangedEvent intentChanged:
                    intentData = intentChanged.Intent;
                    if (intentView != null) intentView.Show(intentData, true, intentChanged.Interrupted);
                    break;
                case CountdownChangedEvent countdownChanged:
                    countdown = countdownChanged.NewCountdown;
                    // Only ticks toward firing punch; a new intent's countdown being set doesn't.
                    if (intentView != null && intentData != null && countdownChanged.NewCountdown < countdownChanged.OldCountdown) intentView.PunchTick();
                    break;
                default:
                    RefreshHealthBar();
                    return;
            }

            Refresh();
            if (health != healthBefore || maxHealth != maxBefore) HealthShown?.Invoke(health, maxHealth);
        }

        /// <summary>Effects have resolved: lets the health bar's underfill catch up.</summary>
        public void Settle()
        {
            if (healthBar != null) healthBar.Settle();
        }

        /// <summary>
        /// Sounds, the block break and the portrait flash for one hit. Each sound stands for one thing that happened, so
        /// a hit that breaks the block and gets through to health plays both of those sounds.
        /// </summary>
        private void PlayHitFeedback(DamageEvent damage)
        {
            if (damage.Blocked > 0)
            {
                if (damage.BlockAfter == 0)
                {
                    // Only a hit plays the sound. Block cleared at turn start breaks silently (see Apply).
                    PlaySound(shieldBrokenSound);
                    if (healthBar != null) healthBar.BreakBlock();
                }
                else
                {
                    PlaySound(damageBlockedSound);
                }
            }

            if (damage.HealthLost > 0)
            {
                PlaySound(damageUnblockedSound);
                Flash();
                if (poses != null) SetPose(CombatantPose.Hurt, poses.HurtDuration);
            }
        }

        /// <summary>Flashes the portrait, if it has a <see cref="GraphicFlash"/>.</summary>
        private void Flash()
        {
            if (portraitFlash == null && hitPoint != null) portraitFlash = hitPoint.GetComponent<GraphicFlash>();
            if (portraitFlash != null) portraitFlash.Flash();
        }

        /// <summary>Plays an optional sound. Silent if it is unassigned, has no clips, or no SFXManager is loaded.</summary>
        private static void PlaySound(SoundProfileSO sound)
        {
            if (sound == null || !sound.HasClips) return;
            SFXManager sfx = SFXManager.instance;
            if (sfx != null) sfx.PlaySound(sound);
        }

        private void Refresh()
        {
            if (Combatant == null) return;

            if (nameText != null) nameText.text = dead ? $"{Combatant.DisplayName} (defeated)" : Combatant.DisplayName;
            RefreshHealthBar();
            RefreshIntentTooltip();
        }

        /// <summary>Keeps the intent's tooltip in step with what the intent shows; no intent, no tooltip.</summary>
        private void RefreshIntentTooltip()
        {
            if (intentTrigger == null) return;

            intentTooltip.Set(combat, Combatant, intentData, countdown);
            intentTrigger.SetSource(intentData != null ? intentTooltip : null);
        }

        private void RefreshHealthBar()
        {
            if (healthBar != null) healthBar.Show(health, block, preview);
        }
    }
}
