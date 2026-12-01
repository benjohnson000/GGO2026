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
    /// <see cref="AdvanceSwap"/> after each accepted swap, which runs the enemy's intents, and plays the result with
    /// <see cref="Play(IReadOnlyList{EncounterStep})"/>.
    /// </summary>
    public class EncounterView : MonoBehaviour
    {
        [SerializeField] private CombatantDataSO playerData;

        [Tooltip("Fallback enemy, used when the UI scene's RunEncounters has no enemy for this fight (e.g. it isn't loaded). " +
                 "Use an Enemy asset (Create › GGO2026 › Enemy) so the enemy has intents.")]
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

        [Tooltip("Scene loaded when the reward screen closes (Skip or Continue). Must be in Build Settings. Empty reloads this fight.")]
        [SerializeField] private string afterRewardsScene = "Events";

        [Tooltip("Optional. Shown when the player dies. Not needed when the UI scene's EndScreen is used.")]
        [SerializeField] private GameObject defeatRoot;

        [Tooltip("Seconds the end screen waits once the run's last swap has finished playing: a loss, or the last encounter won.")]
        [Min(0f)]
        [SerializeField] private float endScreenDelay = 1f;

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

        /// <summary>True while events are waiting to be shown, e.g. behind a projectile still in flight or an intent winding up.</summary>
        public bool IsPlaying => queue.Count > 0 || detached.Count > 0 || playingSteps;

        // Events waiting to be shown, in order. An event is shown only once it and everything before it is ready,
        // so a projectile still in flight holds back later events and the views never show them out of order.
        private readonly Queue<QueuedEvent> queue = new Queue<QueuedEvent>();

        // Thorns hits in flight, in order. They left the queue when they launched so they don't hold up the hits
        // behind them; only later events about the same combatant wait for them (see CanShow).
        private readonly List<QueuedEvent> detached = new List<QueuedEvent>();

        // When each charm may next launch one of its hits (Time.time), for CharmDataSO.HitInterval.
        private readonly Dictionary<CharmDataSO, float> nextCharmShot = new Dictionary<CharmDataSO, float>();

        // Swap results from AdvanceSwap waiting to play, and the coroutine playing them (null when idle). Intent actions
        // launch from it, after the wind-up and with a gap between them, so they can't go straight into the queue.
        private readonly Queue<IReadOnlyList<EncounterStep>> pendingSteps = new Queue<IReadOnlyList<EncounterStep>>();
        // A flag, not the Coroutine: a run with nothing to wait for finishes inside StartCoroutine, before it returns.
        private bool playingSteps;
        private bool settlePending;

        // Set when a death is shown; the rewards or the end screen open at the next Settle, once the board has finished too.
        private bool resultPending;
        private bool fightWon;
        private bool runEnds;

        private EnemyDataSO enemy;
        // The enemy fought: the run's current encounter, else enemyData.
        private CombatantDataSO enemySource;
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

            // Set for a charm's own hit, which flies from LaunchFromCharm's icon in CharmStyle. It stays in the queue
            // and launches once every non-charm event before it is ready (see LaunchDueCharmShots).
            public CharmDataSO LaunchFromCharm;
            public ProjectileStyleSO CharmStyle;
            public bool CharmLaunched;
        }

        // Built in Awake, from this component's own data only, so other objects can read it in their Start.
        private void Awake()
        {
            RunEncounters run = RunEncounters.instance;
            EnemyDataSO runEnemy = run != null ? run.CurrentEnemy : null;
            if (run != null && runEnemy == null)
            {
                Debug.LogWarning($"{name}: RunEncounters has no enemy for encounter {run.Index + 1}, so the fallback Enemy Data is used.", this);
            }
            enemySource = runEnemy != null ? runEnemy : enemyData;

            if (playerData == null || enemySource == null)
            {
                Debug.LogError($"{name}: EncounterView needs player and enemy CombatantDataSOs assigned.", this);
                enabled = false;
                return;
            }

            enemy = enemySource as EnemyDataSO;
            if (enemy == null) Debug.LogWarning($"{name}: {enemySource.name} is not an Enemy asset, so the enemy has no intents or rewards.", enemySource);

            // Reading the charms adds the run's Starting Charms if they aren't yet, so their OnGained (e.g. Max Health)
            // has run before the player's health is read.
            PlayerCharms charms = PlayerCharms.instance;
            if (charms != null) _ = charms.Charms;

            // The player's health carries over through the UI scene's PlayerHealth; without it, full health.
            PlayerHealth health = PlayerHealth.instance;
            int startingHealth = health != null ? health.StartingHealth : -1;
            // PlayerHealth owns max health between fights, so charms that raise it (Max Health) carry into the fight.
            int maxHealth = health != null ? health.Max : -1;
            Combat combat = new Combat(playerData.CreateCombatant(startingHealth, maxHealth), enemySource.CreateCombatant());
            Encounter = new Encounter(combat, enemy != null ? enemy.CreateIntentSchedule(rng) : null);
        }

        private void Start()
        {
            if (Encounter == null) return;

            if (victoryRoot != null) victoryRoot.SetActive(false);
            if (defeatRoot != null) defeatRoot.SetActive(false);
            // Before Bind, so the run's health (shown in the top bar) follows the player's health bar from the start.
            if (playerView != null) playerView.HealthShown += OnPlayerHealthShown;
            if (playerView != null) playerView.Bind(Combat.Player, Combat.PreviewDamage(Combat.Player), playerData.Poses, Combat);
            if (enemyView != null) enemyView.Bind(Combat.Enemy, Combat.PreviewDamage(Combat.Enemy), enemySource.Poses, Combat);
            AddCharms();
            // The run's clock starts with its first fight.
            PlayerRunStats stats = PlayerRunStats.instance;
            if (stats != null) stats.StartClock();
            Play(Encounter.Begin());
        }

        private void OnDestroy()
        {
            if (playerView != null) playerView.HealthShown -= OnPlayerHealthShown;
        }

        /// <summary>
        /// Keeps <see cref="PlayerHealth"/> in step with the player's health as hits are shown, so the top bar matches
        /// the health bar during the fight. <see cref="LeaveAfterRewards"/> still records the final health.
        /// </summary>
        private void OnPlayerHealthShown(int health, int maxHealth)
        {
            PlayerHealth playerHealth = PlayerHealth.instance;
            if (playerHealth != null) playerHealth.Record(health, maxHealth);
        }

        /// <summary>Gives the player a fresh copy of each of the run's charms (<see cref="PlayerCharms"/>) for this fight.</summary>
        private void AddCharms()
        {
            PlayerCharms charms = PlayerCharms.instance;
            if (charms == null)
            {
                Debug.LogWarning($"{name}: no PlayerCharms found (is the UI scene loaded?), so this fight has no charms.", this);
                return;
            }
            foreach (Charm charm in charms.CreateCharms()) Combat.AddListener(charm, Combat.Player);
        }

        /// <summary>
        /// Ticks the enemy's countdown after an accepted swap and runs its turn if the intent fires.
        /// Returns the steps for the caller to <see cref="Play(IReadOnlyList{EncounterStep})"/> once the board has finished animating.
        /// </summary>
        public List<EncounterStep> AdvanceSwap()
        {
            return Encounter != null ? Encounter.AdvanceSwap() : new List<EncounterStep>();
        }

        /// <summary>
        /// Ends the player's turn early (<see cref="Encounter.EndTurn"/>). Returns the steps for the caller to
        /// <see cref="Play(IReadOnlyList{EncounterStep})"/>; use <see cref="BoardView.EndTurn"/> from UI, so input waits for them.
        /// </summary>
        public List<EncounterStep> EndTurn()
        {
            return Encounter != null ? Encounter.EndTurn() : new List<EncounterStep>();
        }

        /// <summary>Raised for each event as it is shown (in playback order, e.g. after its projectile lands), for UI such as <see cref="TurnView"/>.</summary>
        public event System.Action<CombatEvent> EventShown;

        /// <summary>
        /// Shows a swap's countdown tick and enemy turn. Before the first intent action the intent winds up; then each
        /// action flies from its icon to whoever it affects (the player, or the enemy itself), in that action's
        /// projectile and colour, with <see cref="IntentView.ActionGap"/> between actions and <see cref="IntentView.HitGap"/>
        /// between the hits of one attack. Everything else shows as
        /// <see cref="Play(IReadOnlyList{CombatEvent})"/> does. <see cref="IsPlaying"/> stays true until it has all been shown.
        /// </summary>
        public void Play(IReadOnlyList<EncounterStep> steps)
        {
            if (steps == null || steps.Count == 0) return;

            pendingSteps.Enqueue(steps);
            if (playingSteps) return;

            playingSteps = true;
            StartCoroutine(PlaySteps());
        }

        private IEnumerator PlaySteps()
        {
            while (pendingSteps.Count > 0)
            {
                IReadOnlyList<EncounterStep> steps = pendingSteps.Dequeue();
                bool firstAction = true;
                foreach (EncounterStep step in steps)
                {
                    IntentActionSO action = step.Action;
                    if (action == null)
                    {
                        Enqueue(step.Events, null, Color.white, null);
                        continue;
                    }

                    IntentView intentView = enemyView != null ? enemyView.IntentView : null;
                    if (firstAction)
                    {
                        // Let what came first (the countdown reaching 0, turn-start poison) show before the wind-up.
                        while (queue.Count > 0) yield return null;
                        float windUp = intentView != null ? intentView.PlayWindUp() : 0f;
                        if (windUp > 0f) yield return new WaitForSeconds(windUp);
                    }
                    else if (intentView != null)
                    {
                        // Hits of one attack follow each other quickly; separate actions get a longer beat.
                        float gap = step.Hit > 0 ? intentView.HitGap : intentView.ActionGap;
                        if (gap > 0f) yield return new WaitForSeconds(gap);
                    }
                    firstAction = false;

                    if (intentView != null) intentView.Fire(step.ActionIndex, step.IsLastHit);
                    ProjectileStyleSO style = action.Projectile != null ? action.Projectile : defaultProjectile;
                    Enqueue(step.Events, ActionOrigin(intentView, step.ActionIndex), action.ProjectileColour, style);
                }
            }

            playingSteps = false;
            // A Settle that came while this was running waited for it.
            Flush();
        }

        /// <summary>Where an intent action's projectiles launch: its icon, else the enemy, else nowhere (shown instantly).</summary>
        private Vector3? ActionOrigin(IntentView intentView, int actionIndex)
        {
            if (intentView != null) return intentView.GetActionPoint(actionIndex).position;
            if (enemyView != null) return enemyView.HitPoint.position;
            return null;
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
                if (TryDeferFromSource(combatEvent, queued))
                {
                    // Launched from Flush once the hit that set it off has landed, with or without a tile. Ready once it lands.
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

        /// <summary>
        /// True for changes done to a combatant. Deaths, turn starts, new intents and reactions (e.g. Interrupt counting
        /// down) only follow from those, so they show once what caused them has landed.
        /// </summary>
        private static bool FliesToTarget(CombatEvent combatEvent)
        {
            if (combatEvent is StatusChangedEvent status) return !status.IsReaction;
            return combatEvent is DamageEvent || combatEvent is BlockChangedEvent || combatEvent is HealedEvent
                || combatEvent is MaxHealthChangedEvent || combatEvent is CountdownChangedEvent;
        }

        /// <summary>
        /// Thorns damage flies from the Thorns owner to the attacker, in the Thorns status's projectile (or the default)
        /// and its bar colour, instead of from the tile, once everything before it has been shown. A charm's own hit
        /// (<see cref="DamageInfo.SourceCharm"/>) flies from the charm's icon in its <see cref="CharmDataSO.HitProjectile"/>
        /// (or the default) and colour, once the hits before it have landed (see <see cref="LaunchDueCharmShots"/>).
        /// Returns false when it can't fly, so it shows instantly.
        /// </summary>
        private bool TryDeferFromSource(CombatEvent combatEvent, QueuedEvent queued)
        {
            if (!(combatEvent is DamageEvent damage)) return false;

            CharmDataSO charm = damage.Damage.SourceCharm;
            if (charm != null)
            {
                ProjectileStyleSO charmStyle = charm.HitProjectile != null ? charm.HitProjectile : defaultProjectile;
                if (charmStyle == null || charmStyle.Prefab == null) return false;

                queued.CharmStyle = charmStyle;
                queued.LaunchColour = charm.HitProjectileColour;
                queued.LaunchFromCharm = charm;
                // Flies from the icon, so the player doesn't pose for it.
                queued.AttackShown = true;
                return true;
            }

            if (damage.Damage.Kind != DamageKind.Thorns) return false;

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
        /// away and leaves the queue, so the hits behind it keep landing while it flies. Charm shots whose turn has come
        /// launch from here too.
        /// </summary>
        private void Flush()
        {
            while (true)
            {
                ShowLandedThorns();
                if (queue.Count > 0)
                {
                    QueuedEvent front = queue.Peek();
                    if (front.LaunchFromSource != null)
                    {
                        queue.Dequeue();
                        LaunchDetached(front);
                        // Look again: a projectile that lands at once has already been shown by a nested Flush.
                        continue;
                    }
                    if (front.Ready && !IsWaitingForThorns(front.Event))
                    {
                        queue.Dequeue();
                        if (!front.AttackShown) ShowAttack(front.Event);
                        Show(front.Event);
                        continue;
                    }
                }

                // Nothing more to show. Launch charm shots that may go; one that can't fly is ready now, so look again.
                if (!LaunchDueCharmShots()) break;
            }

            if (!settlePending || queue.Count > 0 || detached.Count > 0 || playingSteps) return;

            settlePending = false;
            if (playerView != null) playerView.Settle();
            if (enemyView != null) enemyView.Settle();

            if (resultPending)
            {
                resultPending = false;
                if (fightWon) NotifyVictory();
                if (runEnds) StartCoroutine(ShowEndScreenAfterDelay(fightWon));
                else if (fightWon) StartCoroutine(ShowRewardsAfterDelay());
            }
        }

        /// <summary>
        /// Once a won fight has fully played out (finale included), lets each charm react (<see cref="Charm.OnVictory"/>),
        /// then resolves and shows what they queued, e.g. coins flying to the counter as the rewards open.
        /// </summary>
        private void NotifyVictory()
        {
            if (Combat == null) return;

            foreach (CombatListener listener in Combat.Listeners)
            {
                if (listener is Charm charm && charm.Owner == Combat.Player) charm.OnVictory(Combat);
            }
            Play(Combat.Resolve());
        }

        /// <summary>Flies a Thorns hit from its owner to the attacker, outside the queue. It shows when it lands.</summary>
        private void LaunchDetached(QueuedEvent queued)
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

        /// <summary>
        /// Launches every charm shot still in the queue whose non-charm events before it are all ready, i.e. the hits
        /// that set it off have landed. Earlier charm shots don't hold it back, so a burst flies together, spaced only by
        /// the charm's <see cref="CharmDataSO.HitInterval"/>. Each still shows in queue order, when it lands. Returns
        /// true if one couldn't fly and is ready to show now.
        /// </summary>
        private bool LaunchDueCharmShots()
        {
            List<QueuedEvent> due = null;
            foreach (QueuedEvent queued in queue)
            {
                if (queued.CharmStyle != null)
                {
                    if (!queued.CharmLaunched) (due ??= new List<QueuedEvent>()).Add(queued);
                    continue;
                }
                if (!queued.Ready) break;
            }
            if (due == null) return false;

            // Launched after the scan: a projectile that lands at once flushes, which changes the queue. All are marked
            // first so that nested flush doesn't launch the rest a second time.
            foreach (QueuedEvent shot in due) shot.CharmLaunched = true;

            bool showable = false;
            foreach (QueuedEvent shot in due)
            {
                float delay = ReserveCharmShot(shot.LaunchFromCharm);
                if (delay > 0f) StartCoroutine(LaunchCharmShotAfter(delay, shot));
                else if (!LaunchCharmShot(shot)) showable = true;
            }
            return showable;
        }

        /// <summary>Flies a charm shot from the charm's icon. Returns false (and marks it ready) if it can't fly.</summary>
        private bool LaunchCharmShot(QueuedEvent shot)
        {
            // TryLaunch's callback marks it ready and flushes, which shows it once it reaches the front.
            Vector3? origin = GetCharmOrigin(shot.LaunchFromCharm, shot.Event.Target);
            if (origin.HasValue && TryLaunch(shot.Event, origin.Value, shot.LaunchColour, shot.CharmStyle, shot)) return true;

            shot.Ready = true;
            return false;
        }

        private IEnumerator LaunchCharmShotAfter(float delay, QueuedEvent shot)
        {
            yield return new WaitForSeconds(delay);
            if (!LaunchCharmShot(shot)) Flush();
        }

        /// <summary>
        /// Books the next launch slot for <paramref name="charm"/>'s hits, at least <see cref="CharmDataSO.HitInterval"/>
        /// after its last one. Returns the seconds to wait for it (0 to launch now).
        /// </summary>
        private float ReserveCharmShot(CharmDataSO charm)
        {
            float now = Time.time;
            float launchAt = nextCharmShot.TryGetValue(charm, out float next) ? Mathf.Max(now, next) : now;
            nextCharmShot[charm] = launchAt + charm.HitInterval;
            return launchAt - now;
        }

        /// <summary>
        /// Where a charm's hit launches: its icon in the charm bar (the UI canvas is world space), on the plane of the
        /// combatant it hits. Without a charm bar, the player.
        /// </summary>
        private Vector3? GetCharmOrigin(CharmDataSO charm, Combatant target)
        {
            CombatantView targetView = ViewFor(target);
            if (CharmBarView.TryGetIconPosition(charm, out Vector3 icon))
            {
                return targetView != null ? new Vector3(icon.x, icon.y, targetView.HitPoint.position.z) : icon;
            }
            return playerView != null ? playerView.HitPoint.position : (Vector3?)null;
        }

        /// <summary>
        /// Flies a charm's coins (already in the purse) to the coin counter from the charm's icon, or from the player
        /// without a charm bar. With neither, the count goes up at once.
        /// </summary>
        private void ShowCharmCoins(CharmCoinsGainedEvent coins)
        {
            CoinsView view = CoinsView.instance;
            if (view == null) return;

            if (CharmBarView.TryGetIconPosition(coins.Data, out Vector3 icon)) view.ShowGain(coins.Amount, icon, Color.white, coins.Style);
            else if (playerView != null) view.ShowGain(coins.Amount, playerView.HitPoint.position, Color.white, coins.Style);
            else view.ShowGain(coins.Amount);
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
            EventShown?.Invoke(combatEvent);

            // Counted as shown, so each event counts exactly once, wherever it came from (tiles, charms, intents).
            PlayerRunStats stats = PlayerRunStats.instance;
            if (stats != null) stats.RecordCombat(combatEvent, Combat);

            if (combatEvent is CharmTriggeredEvent triggered)
            {
                PlayerCharms charms = PlayerCharms.instance;
                if (charms != null) charms.ShowTriggered(triggered.Data);
            }

            if (combatEvent is CharmCounterChangedEvent counter)
            {
                PlayerCharms charms = PlayerCharms.instance;
                if (charms != null) charms.ShowCounter(counter.Data, counter.Value);
            }

            if (combatEvent is CharmCoinsGainedEvent coins) ShowCharmCoins(coins);

            if (combatEvent is CombatantDiedEvent died && !resultPending)
            {
                fightWon = died.Target == Combat.Enemy;
                runEnds = EndsRun(fightWon);
                // With the end screen coming, it shows the result instead of the fight's own roots.
                if (!runEnds) ShowResult(fightWon);
                // The death can land mid-cascade; the board calls Settle once its whole playback is over.
                resultPending = true;
            }
        }

        /// <summary>
        /// True when this result ends the run with the UI scene's <see cref="EndScreen"/>: a loss, or a win in the run's last
        /// encounter. Without an end screen (or a <see cref="RunEncounters"/> for wins) the fight's own result is shown instead.
        /// </summary>
        private static bool EndsRun(bool playerWon)
        {
            if (EndScreen.instance == null) return false;
            if (!playerWon) return true;

            RunEncounters run = RunEncounters.instance;
            return run != null && run.IsFinalEncounter;
        }

        /// <summary>Records the final health and progress, then opens the <see cref="EndScreen"/> after <see cref="endScreenDelay"/>.</summary>
        private IEnumerator ShowEndScreenAfterDelay(bool playerWon)
        {
            PlayerHealth health = PlayerHealth.instance;
            if (health != null) health.Record(Combat.Player.Health, Combat.Player.MaxHealth);
            if (playerWon)
            {
                RunEncounters run = RunEncounters.instance;
                if (run != null) run.CompleteEncounter();
            }

            if (endScreenDelay > 0f) yield return new WaitForSeconds(endScreenDelay);

            EndScreen screen = EndScreen.instance;
            if (screen != null) screen.Show(playerWon);
        }

        /// <summary>
        /// Opens the UI scene's <see cref="RewardScreen"/> with this enemy's rewards, then the global ones. Continuing from it loads
        /// <see cref="afterRewardsScene"/> (the Events scene), or reloads this fight when that is empty.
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

            // Recorded once the whole fight has played out (so heals queued after the death, e.g. a victory charm, count),
            // and before the rewards, so a charm gained there (e.g. Max Health) isn't overwritten by the fight's numbers.
            PlayerHealth health = PlayerHealth.instance;
            if (health != null) health.Record(Combat.Player.Health, Combat.Player.MaxHealth);

            List<Reward> rewards = enemy != null ? enemy.CreateRewards(rng) : new List<Reward>();
            if (globalRewards != null) globalRewards.CreateRewards(rng, rewards);
            screen.Show(rewards, () =>
            {
                // The fight's scene may already be unloading.
                if (this != null) LeaveAfterRewards();
            });
        }

        /// <summary>Loads <see cref="afterRewardsScene"/> once the rewards are closed, or reloads this fight if none is set.</summary>
        private void LeaveAfterRewards()
        {
            // Health was recorded as the rewards opened (ShowRewardsAfterDelay).
            // The next fight meets the next level's enemy.
            RunEncounters run = RunEncounters.instance;
            if (run != null) run.CompleteEncounter();

            if (string.IsNullOrEmpty(afterRewardsScene))
            {
                Restart();
                return;
            }

            SceneController scenes = SceneController.instance;
            if (scenes == null)
            {
                Debug.LogError($"{name}: no SceneController found, so '{afterRewardsScene}' can't load. Press Play from PersistentScene.", this);
                return;
            }
            scenes.LoadEnvironment(afterRewardsScene);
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
            // Slides in if the panel has a MenuPanel, otherwise just appears.
            if (playerWon)
            {
                MenuPanel.SetShown(victoryRoot, true);
                return;
            }

            MenuPanel.SetShown(defeatRoot, true);
            // There is no run reset yet: restarting after a loss must not start the player at 0 health.
            PlayerHealth health = PlayerHealth.instance;
            if (health != null) health.ResetToFull();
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

        [ContextMenu("Debug: Add Swaps To Player Turn")]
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
