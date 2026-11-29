using System.Collections;
using System.Collections.Generic;
using benjohnson;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ggo2026
{
    /// <summary>
    /// Builds an <see cref="Encounter"/> (and its <see cref="Combat"/>) from combatant data and shows it on two
    /// <see cref="CombatantView"/>s, the player on the left of the board and the enemy on the right. A
    /// <see cref="BoardView"/> that references this component applies tile effects to the fight and calls
    /// <see cref="AdvanceSwap"/> after each accepted swap, which runs the enemy's intents.
    /// </summary>
    public class EncounterView : MonoBehaviour
    {
        [SerializeField] private CombatantDataSO playerData;

        [Tooltip("Use an Enemy asset (Create › GGO2026 › Enemy) so the enemy has intents.")]
        [SerializeField] private CombatantDataSO enemyData;

        [SerializeField] private CombatantView playerView;
        [SerializeField] private CombatantView enemyView;

        [Tooltip("Optional. Shown when the enemy dies. Not needed when the UI scene's RewardScreen is used.")]
        [SerializeField] private GameObject victoryRoot;

        [Tooltip("Seconds the reward screen waits once the winning swap has finished playing (every cascade and hit).")]
        [Min(0f)]
        [SerializeField] private float rewardDelay = 0.75f;

        [Tooltip("Optional. Rewards every win gives, e.g. the tile choice, listed after the enemy's own rewards.")]
        [SerializeField] private RewardListSO globalRewards;

        [Tooltip("Optional. Shown when the player dies.")]
        [SerializeField] private GameObject defeatRoot;

        [Tooltip("Optional. Projectile flown from a tile to whoever it affects (damage, block, heal, status, countdown) when the " +
                 "effect has no Projectile of its own; the change shows when it lands. Without either, changes show instantly.")]
        [SerializeField] private ProjectileStyleSO defaultProjectile;

        [Header("Debug")]
        [Min(1)]
        [Tooltip("Amount used by the Debug context menu actions.")]
        [SerializeField] private int debugAmount = 5;

        [Tooltip("Status applied by the Debug: Apply Status actions.")]
        [SerializeField] private StatusDataSO debugStatus;

        /// <summary>The fight rules, or null before Awake (or if the data is missing).</summary>
        public Combat Combat => Encounter?.Combat;

        /// <summary>The turn flow, or null before Awake (or if the data is missing).</summary>
        public Encounter Encounter { get; private set; }

        public bool IsOver => Encounter != null && Encounter.IsOver;

        /// <summary>True while events are waiting to be shown, e.g. behind a projectile still in flight.</summary>
        public bool IsPlaying => queue.Count > 0 || detached.Count > 0;

        // Events waiting to be shown, in order. An event is shown only once it and everything before it is ready,
        // so a projectile still in flight holds back later events and the views never show them out of order.
        private readonly Queue<QueuedEvent> queue = new Queue<QueuedEvent>();

        // Thorns hits in flight, in order. They left the queue when they launched so they don't hold up the hits
        // behind them; only later events about the same combatant wait for them (see CanShow).
        private readonly List<QueuedEvent> detached = new List<QueuedEvent>();
        private bool settlePending;

        // Set when the enemy's death is shown; the rewards open at the next Settle, once the board has finished too.
        private bool rewardsPending;

        private EnemyDataSO enemy;
        private readonly System.Random rng = new System.Random();

        private class QueuedEvent
        {
            public CombatEvent Event;
            public bool Ready;

            // True once the hit's source has shown its attack pose, so it isn't shown again when the hit lands.
            public bool AttackShown;

            // Set for hits that fly from their source as soon as everything before them has been shown (Thorns).
            public ProjectileStyleSO LaunchFromSource;
            public Color LaunchColour;
        }

        // Built in Awake, from this component's own data only, so other objects can read it in their Start.
        private void Awake()
        {
            if (playerData == null || enemyData == null)
            {
                Debug.LogError($"{name}: EncounterView needs player and enemy CombatantDataSOs assigned.", this);
                enabled = false;
                return;
            }

            enemy = enemyData as EnemyDataSO;
            if (enemy == null) Debug.LogWarning($"{name}: {enemyData.name} is not an Enemy asset, so the enemy has no intents or rewards.", enemyData);

            // Health carry-over between fights needs run state, which does not exist yet; both start at full health.
            Combat combat = new Combat(playerData.CreateCombatant(), enemyData.CreateCombatant());
            Encounter = new Encounter(combat, enemy != null ? enemy.Intents : null, rng);
        }

        private void Start()
        {
            if (Encounter == null) return;

            if (victoryRoot != null) victoryRoot.SetActive(false);
            if (defeatRoot != null) defeatRoot.SetActive(false);
            if (playerView != null) playerView.Bind(Combat.Player, Combat.PreviewDamage(Combat.Player), playerData.Poses);
            if (enemyView != null) enemyView.Bind(Combat.Enemy, Combat.PreviewDamage(Combat.Enemy), enemyData.Poses);
            Play(Encounter.Begin());
        }

        /// <summary>
        /// Ticks the enemy's countdown after an accepted swap and runs its turn if the intent fires.
        /// Returns the events for the caller to <see cref="Play"/> once the board has finished animating.
        /// </summary>
        public List<CombatEvent> AdvanceSwap()
        {
            return Encounter != null ? Encounter.AdvanceSwap() : new List<CombatEvent>();
        }

        /// <summary>Shows events from the fight, in order. Instant unless queued behind a projectile still in flight.</summary>
        public void Play(IReadOnlyList<CombatEvent> events)
        {
            Enqueue(events, null, Color.white, null);
        }

        /// <summary>
        /// Shows events caused by a tile at world position <paramref name="origin"/>. Each change to a combatant (see
        /// <see cref="FliesToTarget"/>) launches a projectile from there to that combatant and shows once it lands;
        /// events after it wait for it. Projectiles use <paramref name="style"/> (the firing effect's
        /// <see cref="TileEffect.Projectile"/>), or <see cref="defaultProjectile"/> when null, and take <paramref name="tileColour"/>.
        /// </summary>
        public void Play(IReadOnlyList<CombatEvent> events, Vector3 origin, Color tileColour, ProjectileStyleSO style = null)
        {
            Enqueue(events, origin, tileColour, style != null ? style : defaultProjectile);
        }

        /// <summary>
        /// Call when a whole chain of effects has been played. Once the last of it is shown, the health bars' underfills
        /// catch up and, if the enemy died in it, the reward screen opens. An empty queue can't be used for this, as it
        /// also empties between cascades.
        /// </summary>
        public void Settle()
        {
            settlePending = true;
            Flush();
        }

        private void Enqueue(IReadOnlyList<CombatEvent> events, Vector3? origin, Color tileColour, ProjectileStyleSO style)
        {
            foreach (CombatEvent combatEvent in events)
            {
                QueuedEvent queued = new QueuedEvent { Event = combatEvent, Ready = true };
                if (TryDeferThorns(combatEvent, queued))
                {
                    // Launched from Flush once the hit that set it off has landed, with or without a tile.
                    queued.Ready = false;
                }
                else if (origin.HasValue && FliesToTarget(combatEvent) && TryLaunch(combatEvent, origin.Value, tileColour, style, queued))
                {
                    queued.Ready = false;
                    // The attacker poses as the projectile leaves, not when it lands.
                    queued.AttackShown = ShowAttack(combatEvent);
                }
                queue.Enqueue(queued);
            }
            Flush();
        }

        /// <summary>True for changes done to a combatant. Deaths, turn starts and new intents only follow from those.</summary>
        private static bool FliesToTarget(CombatEvent combatEvent)
        {
            return combatEvent is DamageEvent || combatEvent is BlockChangedEvent || combatEvent is HealedEvent
                || combatEvent is StatusChangedEvent || combatEvent is CountdownChangedEvent;
        }

        /// <summary>
        /// Thorns damage flies from the Thorns owner to the attacker, in the Thorns status's projectile (or the default)
        /// and its bar colour, instead of from the tile. Returns false when it can't fly, so it shows instantly.
        /// </summary>
        private bool TryDeferThorns(CombatEvent combatEvent, QueuedEvent queued)
        {
            if (!(combatEvent is DamageEvent damage) || damage.Damage.Kind != DamageKind.Thorns) return false;

            StatusDataSO status = damage.Damage.SourceStatus;
            ProjectileStyleSO style = status is ThornsStatusSO thorns && thorns.Projectile != null ? thorns.Projectile : defaultProjectile;
            if (style == null || style.Prefab == null || damage.Source == null || ViewFor(damage.Source) == null) return false;

            queued.LaunchFromSource = style;
            queued.LaunchColour = status != null ? status.BarColour : Color.white;
            return true;
        }

        /// <summary>Launches a projectile at the event's target that marks <paramref name="queued"/> ready when it lands.</summary>
        private bool TryLaunch(CombatEvent combatEvent, Vector3 origin, Color tileColour, ProjectileStyleSO style, QueuedEvent queued)
        {
            if (style == null || style.Prefab == null) return false;
            CombatantView targetView = ViewFor(combatEvent.Target);
            if (targetView == null) return false;

            DamageProjectile projectile = style.Spawn(origin);
            // Keep it in this fight's scene rather than whichever scene is active, so it unloads with the fight.
            SceneManager.MoveGameObjectToScene(projectile.gameObject, gameObject.scene);
            projectile.Launch(style, origin, targetView.HitPoint, tileColour, () =>
            {
                // A projectile cut short by the scene unloading must not update UI that is being destroyed.
                if (this == null || !gameObject.scene.isLoaded) return;

                queued.Ready = true;
                Flush();
            });
            return true;
        }

        /// <summary>
        /// Shows the attack pose on the view of whoever dealt <paramref name="combatEvent"/>, if it is a hit with a source
        /// (so not poison). Returns true if it was one.
        /// </summary>
        private bool ShowAttack(CombatEvent combatEvent)
        {
            if (!(combatEvent is DamageEvent damage) || damage.Source == null) return false;

            CombatantView sourceView = ViewFor(damage.Source);
            if (sourceView != null) sourceView.ShowAttack();
            return true;
        }

        private CombatantView ViewFor(Combatant combatant)
        {
            if (playerView != null && playerView.Combatant == combatant) return playerView;
            if (enemyView != null && enemyView.Combatant == combatant) return enemyView;
            return null;
        }

        /// <summary>
        /// Shows queued events from the front until one is still waiting. A Thorns hit at the front launches straight
        /// away and leaves the queue, so the hits behind it keep landing while it flies.
        /// </summary>
        private void Flush()
        {
            while (true)
            {
                ShowLandedThorns();
                if (queue.Count == 0) break;

                QueuedEvent front = queue.Peek();
                if (front.LaunchFromSource != null)
                {
                    queue.Dequeue();
                    LaunchThorns(front);
                    // Look again: a projectile that lands at once has already been shown by a nested Flush.
                    continue;
                }
                if (!front.Ready || IsWaitingForThorns(front.Event)) break;

                queue.Dequeue();
                if (!front.AttackShown) ShowAttack(front.Event);
                Show(front.Event);
            }

            if (!settlePending || queue.Count > 0 || detached.Count > 0) return;

            settlePending = false;
            if (playerView != null) playerView.Settle();
            if (enemyView != null) enemyView.Settle();

            if (rewardsPending)
            {
                rewardsPending = false;
                StartCoroutine(ShowRewardsAfterDelay());
            }
        }

        /// <summary>Flies a Thorns hit from its owner to the attacker, outside the queue. It shows when it lands.</summary>
        private void LaunchThorns(QueuedEvent queued)
        {
            ProjectileStyleSO style = queued.LaunchFromSource;
            queued.LaunchFromSource = null;
            queued.Ready = false;
            detached.Add(queued);

            // The Thorns owner lashes out as its projectile leaves.
            queued.AttackShown = ShowAttack(queued.Event);
            CombatantView sourceView = ViewFor(((DamageEvent)queued.Event).Source);
            // TryLaunch's callback marks it ready and flushes, which shows it.
            if (sourceView == null || !TryLaunch(queued.Event, sourceView.HitPoint.position, queued.LaunchColour, style, queued))
            {
                queued.Ready = true;
            }
        }

        /// <summary>Shows Thorns hits that have landed, in launch order.</summary>
        private void ShowLandedThorns()
        {
            while (detached.Count > 0 && detached[0].Ready)
            {
                CombatEvent landed = detached[0].Event;
                detached.RemoveAt(0);

                // Only on the combatant it hit. The other view has already shown later events, and this event's
                // older preview of that side would step its health bar back.
                CombatantView view = ViewFor(landed.Target);
                if (view != null) view.Apply(landed);
            }
        }

        /// <summary>
        /// Events about a combatant wait for Thorns hits still flying at it, so its health and block never step back
        /// to older values. Events about the other side go ahead.
        /// </summary>
        private bool IsWaitingForThorns(CombatEvent combatEvent)
        {
            foreach (QueuedEvent flying in detached)
            {
                if (flying.Event.Target == combatEvent.Target) return true;
            }
            return false;
        }

        private void Show(CombatEvent combatEvent)
        {
            if (playerView != null) playerView.Apply(combatEvent);
            if (enemyView != null) enemyView.Apply(combatEvent);

            if (combatEvent is CombatantDiedEvent died)
            {
                bool playerWon = died.Target == Combat.Enemy;
                ShowResult(playerWon);
                // The death can land mid-cascade; the board calls Settle once its whole playback is over.
                if (playerWon) rewardsPending = true;
            }
        }

        /// <summary>
        /// Opens the UI scene's <see cref="RewardScreen"/> with this enemy's rewards, then the global ones. Continuing from it starts the next
        /// fight, which for now means reloading this one (there is no map or run state yet).
        /// </summary>
        private IEnumerator ShowRewardsAfterDelay()
        {
            if (rewardDelay > 0f) yield return new WaitForSeconds(rewardDelay);

            RewardScreen screen = RewardScreen.instance;
            if (screen == null)
            {
                Debug.LogWarning($"{name}: no RewardScreen found (is the UI scene loaded?), so no rewards are offered.", this);
                yield break;
            }

            List<Reward> rewards = enemy != null ? enemy.CreateRewards(rng) : new List<Reward>();
            if (globalRewards != null) globalRewards.CreateRewards(rng, rewards);
            screen.Show(rewards, () =>
            {
                // The fight's scene may already be unloading.
                if (this != null) Restart();
            });
        }

        /// <summary>Reloads this scene to start the fight again. Hook a restart button's OnClick to this.</summary>
        public void Restart()
        {
            SceneController scenes = SceneController.instance;
            if (scenes == null)
            {
                Debug.LogError($"{name}: no SceneController found, so the fight can't restart. Press Play from PersistentScene.", this);
                return;
            }
            scenes.LoadEnvironment(gameObject.scene.name);
        }

        private void ShowResult(bool playerWon)
        {
            if (playerWon && victoryRoot != null) victoryRoot.SetActive(true);
            if (!playerWon && defeatRoot != null) defeatRoot.SetActive(true);
        }

        [ContextMenu("Debug: Damage Enemy")]
        private void DebugDamageEnemy() => DebugRun(() => new DealDamageAction(Combat.Player, Combat.Enemy, debugAmount));

        [ContextMenu("Debug: Damage Player")]
        private void DebugDamagePlayer() => DebugRun(() => new DealDamageAction(Combat.Enemy, Combat.Player, debugAmount));

        [ContextMenu("Debug: Player Gains Block")]
        private void DebugPlayerBlock() => DebugRun(() => new GainBlockAction(Combat.Player, debugAmount));

        [ContextMenu("Debug: Heal Player")]
        private void DebugHealPlayer() => DebugRun(() => new HealAction(Combat.Player, debugAmount));

        [ContextMenu("Debug: Apply Status To Enemy")]
        private void DebugStatusEnemy() => DebugRun(() => new ApplyStatusAction(Combat.Enemy, debugStatus, debugAmount));

        [ContextMenu("Debug: Apply Status To Player")]
        private void DebugStatusPlayer() => DebugRun(() => new ApplyStatusAction(Combat.Player, debugStatus, debugAmount));

        [ContextMenu("Debug: Delay Enemy Intent")]
        private void DebugDelayIntent() => DebugRun(() => new ChangeCountdownAction(Combat.Enemy, debugAmount));

        [ContextMenu("Debug: Advance Swap")]
        private void DebugAdvanceSwap()
        {
            if (Encounter == null)
            {
                Debug.LogWarning($"{name}: enter Play mode before using the debug actions.", this);
                return;
            }
            Play(Encounter.AdvanceSwap());
            Settle();
        }

        private void DebugRun(System.Func<CombatAction> createAction)
        {
            if (Combat == null)
            {
                Debug.LogWarning($"{name}: enter Play mode before using the debug actions.", this);
                return;
            }

            CombatAction action = createAction();
            if (action is ApplyStatusAction && debugStatus == null)
            {
                Debug.LogWarning($"{name}: assign a Debug Status first.", this);
                return;
            }
            Play(Combat.Execute(action));
            Settle();
        }
    }
}
