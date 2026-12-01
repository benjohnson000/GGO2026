using System;
using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Rules of one fight between the player and an enemy, with no presentation. Like <see cref="Board"/>,
    /// every operation resolves instantly and returns the <see cref="CombatEvent"/>s it produced, in order.
    /// <para>
    /// All changes are <see cref="CombatAction"/>s run through a queue. Listeners (statuses, charms) never change
    /// state directly: they call <see cref="Enqueue"/>, and the queue runs until it is empty. This keeps chains
    /// of triggers in a predictable order and stops two triggers from calling each other forever.
    /// </para>
    /// </summary>
    public class Combat
    {
        // Safety limit so a loop of triggers can never hang the game.
        private const int MaxActionsPerResolve = 1000;

        private readonly Queue<CombatAction> queue = new Queue<CombatAction>();
        private readonly List<CombatListener> listeners = new List<CombatListener>();
        private readonly Queue<CharmBoardEffect> boardEffects = new Queue<CharmBoardEffect>();
        private readonly List<CombatListener> buffer = new List<CombatListener>();
        // Separate, because previews are taken in the middle of resolving.
        private readonly List<CombatListener> previewBuffer = new List<CombatListener>();
        private List<CombatEvent> events;

        public Combatant Player { get; }
        public Combatant Enemy { get; }

        /// <summary>True once either side has died.</summary>
        public bool IsOver => Player.IsDead || Enemy.IsDead;

        /// <summary>True while the queue is running. Actions enqueued now run in the same resolve.</summary>
        public bool IsResolving => events != null;

        /// <summary>Listeners not tied to a status, such as charms and enemy affixes, in the order they were added.</summary>
        public IReadOnlyList<CombatListener> Listeners => listeners;

        public Combat(Combatant player, Combatant enemy)
        {
            Player = player ?? throw new ArgumentNullException(nameof(player));
            Enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            if (player == enemy) throw new ArgumentException("Player and enemy must be different combatants.", nameof(enemy));
        }

        /// <summary>The other side of the fight.</summary>
        public Combatant GetOpponent(Combatant combatant)
        {
            return combatant == Player ? Enemy : Player;
        }

        /// <summary>Adds a listener that is not a status (a charm or an affix), owned by <paramref name="owner"/>.</summary>
        public void AddListener(CombatListener listener, Combatant owner)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));
            if (owner != Player && owner != Enemy) throw new ArgumentException("The owner must be in this fight.", nameof(owner));

            listener.Owner = owner;
            listeners.Add(listener);
        }

        public void RemoveListener(CombatListener listener)
        {
            listeners.Remove(listener);
        }

        /// <summary>
        /// Holds a tile effect a charm wants fired on the board (<see cref="Charm.FireBoardEffect"/>) until the
        /// <see cref="Board"/> takes it with <see cref="TryTakeBoardEffect"/>.
        /// </summary>
        public void RequestBoardEffect(CharmBoardEffect request)
        {
            if (request.Charm == null || request.Effect == null) throw new ArgumentNullException(nameof(request));
            boardEffects.Enqueue(request);
        }

        /// <summary>Takes the oldest board effect a charm asked for. Called by the <see cref="Board"/>.</summary>
        public bool TryTakeBoardEffect(out CharmBoardEffect request)
        {
            if (boardEffects.Count == 0)
            {
                request = default;
                return false;
            }
            request = boardEffects.Dequeue();
            return true;
        }

        /// <summary>
        /// Queues an action. Outside a resolve, it waits for the next <see cref="Resolve"/> or <see cref="Execute"/>;
        /// during one (from a listener), it runs after the actions already queued.
        /// </summary>
        public void Enqueue(CombatAction action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            queue.Enqueue(action);
        }

        /// <summary>Queues an action and resolves the queue.</summary>
        public List<CombatEvent> Execute(CombatAction action)
        {
            Enqueue(action);
            return Resolve();
        }

        /// <summary>Starts a combatant's turn: logs the turn, removes their block, then fires turn-start triggers.</summary>
        public List<CombatEvent> StartTurn(Combatant combatant)
        {
            return Execute(new StartTurnAction(combatant));
        }

        /// <summary>Ends a combatant's turn: logs it, then fires turn-end triggers.</summary>
        public List<CombatEvent> EndTurn(Combatant combatant)
        {
            return Execute(new EndTurnAction(combatant));
        }

        /// <summary>
        /// Called by the <see cref="Board"/> as it logs a match: fires <see cref="CombatListener.OnMatch"/> and resolves
        /// what the listeners queue. Returns no events once the fight is over.
        /// </summary>
        public List<CombatEvent> NotifyMatch(MatchEvent matchEvent)
        {
            return Execute(new NotifyMatchAction(matchEvent));
        }

        /// <summary>
        /// Called by the <see cref="Board"/> as it destroys a tile: fires <see cref="CombatListener.OnTileDestroyed"/> and
        /// resolves what the listeners queue. Returns no events once the fight is over.
        /// </summary>
        public List<CombatEvent> NotifyTileDestroyed(TileDestroyedEvent destroyedEvent)
        {
            return Execute(new NotifyTileDestroyedAction(destroyedEvent));
        }

        /// <summary>
        /// Runs queued actions until none are left, including any that listeners queue along the way.
        /// Called during a resolve (by a listener), it returns an empty list and the outer resolve carries on.
        /// </summary>
        public List<CombatEvent> Resolve()
        {
            if (IsResolving) return new List<CombatEvent>();

            List<CombatEvent> resolved = new List<CombatEvent>();
            events = resolved;
            try
            {
                int count = 0;
                while (queue.Count > 0)
                {
                    if (count++ >= MaxActionsPerResolve)
                    {
                        Debug.LogWarning($"Combat: stopped after {MaxActionsPerResolve} actions in one resolve. Two triggers may be feeding each other.");
                        queue.Clear();
                        break;
                    }
                    queue.Dequeue().Execute(this);
                }
            }
            finally
            {
                events = null;
            }
            return resolved;
        }

        /// <summary>
        /// The health <paramref name="combatant"/> would lose to its statuses if its turn started now: they hit in
        /// trigger order, through the same modifiers, into whatever block it would keep. Changes nothing.
        /// It can't foresee what triggers would do in response to those hits or to the turn starting.
        /// </summary>
        public DamagePreview PreviewDamage(Combatant combatant)
        {
            if (!IsInFight(combatant) || combatant.IsDead) return DamagePreview.None;

            List<PreviewedDamage> hits = null;
            int health = combatant.Health;
            int block = -1; // Worked out only if something is going to hit.
            int killThreshold = 0;
            StatusDataSO killStatus = null;

            foreach (StatusEffect status in combatant.Statuses)
            {
                int threshold = status.KillThreshold;
                if (threshold > killThreshold)
                {
                    killThreshold = threshold;
                    killStatus = status.Data;
                }
            }

            foreach (StatusEffect status in combatant.Statuses)
            {
                if (health <= 0) break;

                DamageInfo damage = status.CreateTurnStartDamage();
                if (damage == null) continue;

                if (block < 0) block = combatant.Block - GetBlockLost(combatant, previewBuffer);
                ModifyDamage(damage, previewBuffer);
                SplitDamage(damage, block, health, out int blocked, out int healthLost);
                healthLost = ModifyHealthLost(damage, healthLost, previewBuffer);
                block -= blocked;
                health -= healthLost;
                if (healthLost <= 0) continue;

                if (hits == null) hits = new List<PreviewedDamage>();
                hits.Add(new PreviewedDamage(status.Data, healthLost));
            }
            if (hits == null && killThreshold <= 0) return DamagePreview.None;
            return new DamagePreview((IReadOnlyList<PreviewedDamage>)hits ?? Array.Empty<PreviewedDamage>(), killThreshold, killStatus);
        }

        /// <summary>
        /// The damage a hit of <paramref name="amount"/> would deal before block, after every modifier on both sides
        /// (Strength, Weak, Vulnerable, charms). Changes nothing. For tooltips that show live numbers.
        /// </summary>
        public int PreviewDamageDealt(Combatant source, Combatant target, int amount, DamageKind kind = DamageKind.Attack, TileColour colour = TileColour.None)
        {
            if (!IsInFight(target)) return amount;

            DamageInfo damage = new DamageInfo(source, target, amount, kind, colour);
            ModifyDamage(damage, previewBuffer);
            return damage.Amount;
        }

        /// <summary>
        /// The block <paramref name="target"/> would gain from <paramref name="amount"/>, after its modifiers
        /// (Dexterity, Frail). Changes nothing. For tooltips that show live numbers.
        /// </summary>
        public int PreviewBlockGained(Combatant target, int amount)
        {
            if (!IsInFight(target)) return amount;
            return Mathf.Max(0, ModifyBlockGained(target, amount, previewBuffer));
        }

        /// <summary>
        /// Swaps in each of <paramref name="combatant"/>'s turns (the player's): its <see cref="Combatant.SwapsPerTurn"/>
        /// after its listeners' <see cref="CombatListener.ModifySwapsPerTurn"/> (charms), at least 1. Changes nothing.
        /// </summary>
        public int GetSwapsPerTurn(Combatant combatant)
        {
            if (!IsInFight(combatant)) return Mathf.Max(1, combatant.SwapsPerTurn);

            int swaps = combatant.SwapsPerTurn;
            foreach (CombatListener listener in GetListenersOwnedBy(combatant, previewBuffer)) swaps = listener.ModifySwapsPerTurn(this, swaps);
            return Mathf.Max(1, swaps);
        }

        /// <summary>
        /// Lasers a laser tile of <paramref name="combatant"/>'s (the player's) fires: <paramref name="count"/> after its
        /// listeners' <see cref="CombatListener.ModifyLaserCount"/> (charms), at least 1. Changes nothing.
        /// </summary>
        public int GetLaserCount(Combatant combatant, int count)
        {
            if (!IsInFight(combatant)) return Mathf.Max(1, count);

            foreach (CombatListener listener in GetListenersOwnedBy(combatant, previewBuffer)) count = listener.ModifyLaserCount(this, count);
            return Mathf.Max(1, count);
        }

        /// <summary>
        /// Radius a bomb tile of <paramref name="combatant"/>'s (the player's) explodes with: <paramref name="radius"/>
        /// after its listeners' <see cref="CombatListener.ModifyExplosionRadius"/> (charms), at least 1. Changes nothing.
        /// </summary>
        public int GetExplosionRadius(Combatant combatant, int radius)
        {
            if (!IsInFight(combatant)) return Mathf.Max(1, radius);

            foreach (CombatListener listener in GetListenersOwnedBy(combatant, previewBuffer)) radius = listener.ModifyExplosionRadius(this, radius);
            return Mathf.Max(1, radius);
        }

        internal void ResolveDamage(DamageInfo damage)
        {
            Combatant target = damage.Target;
            if (!IsInFight(target)) return;

            // Overkill: the enemy's health can go below 0, and hits on a dead enemy keep landing (e.g. during the
            // victory finale). The player's health stops at 0, and a dead player takes no more hits.
            bool overkill = target == Enemy;
            if (target.IsDead && !overkill) return;

            ModifyDamage(damage, buffer);
            SplitDamage(damage, target.Block, overkill ? int.MaxValue : target.Health, out int blocked, out int healthLost);
            healthLost = ModifyHealthLost(damage, healthLost, buffer);
            target.Block -= blocked;
            target.Health -= healthLost;

            DamageEvent damageEvent = new DamageEvent(damage, blocked, healthLost);
            Log(damageEvent);

            // A dead enemy's hits are for show: no triggers, so statuses and charms can't keep acting after the fight.
            if (target.IsDead) return;
            foreach (CombatListener listener in GetListeners(target)) listener.OnDamageDealt(this, damageEvent);

            if (target.Health <= 0) Kill(target);
        }

        internal void ResolveGainBlock(Combatant target, int amount, bool ignoresModifiers = false)
        {
            if (!IsInFight(target) || target.IsDead) return;

            if (!ignoresModifiers) amount = ModifyBlockGained(target, amount, buffer);
            if (amount <= 0) return;

            ChangeBlock(target, target.Block + amount);
        }

        /// <summary>Additive block modifiers (Dexterity), then multipliers (Frail), rounded down once.</summary>
        private int ModifyBlockGained(Combatant target, int amount, List<CombatListener> into)
        {
            List<CombatListener> owned = GetListenersOwnedBy(target, into);
            foreach (CombatListener listener in owned) amount = listener.ModifyBlockGained(this, amount);

            float multiplier = 1f;
            foreach (CombatListener listener in owned) multiplier *= listener.GetBlockGainedMultiplier(this, amount);
            return ApplyMultiplier(amount, multiplier);
        }

        /// <summary>Removes <paramref name="amount"/> block from <paramref name="target"/> (all of it when 0 or less), ignoring modifiers.</summary>
        internal void ResolveRemoveBlock(Combatant target, int amount)
        {
            if (!IsInFight(target) || target.IsDead || target.Block <= 0) return;

            int removed = amount <= 0 ? target.Block : Mathf.Min(amount, target.Block);
            ChangeBlock(target, target.Block - removed);
        }

        internal void ResolveHeal(Combatant target, int amount)
        {
            if (!IsInFight(target) || target.IsDead) return;

            int healed = Mathf.Clamp(amount, 0, target.MaxHealth - target.Health);
            if (healed == 0) return;

            target.Health += healed;
            HealedEvent healedEvent = new HealedEvent(target, healed, target.Health);
            Log(healedEvent);
            foreach (CombatListener listener in GetListeners(target)) listener.OnHealed(this, healedEvent);
        }

        /// <summary>
        /// Raises <paramref name="target"/>'s max health by <paramref name="amount"/> (more than 0) and heals the same
        /// amount. Logs a <see cref="MaxHealthChangedEvent"/>. No triggers: nothing reacts to it yet.
        /// </summary>
        internal void ResolveGainMaxHealth(Combatant target, int amount)
        {
            if (!IsInFight(target) || target.IsDead || amount <= 0) return;

            int oldMax = target.MaxHealth;
            target.MaxHealth += amount;
            target.Health = Mathf.Min(target.Health + amount, target.MaxHealth);
            Log(new MaxHealthChangedEvent(target, oldMax, target.MaxHealth, target.Health));
        }

        /// <param name="reaction">Marks the event as a reaction (<see cref="StatusChangedEvent.IsReaction"/>), shown without a projectile of its own.</param>
        internal void ResolveStatus(Combatant target, StatusDataSO data, int stacks, bool reaction = false)
        {
            if (!IsInFight(target) || data == null || stacks == 0) return;
            // Like overkill hits, statuses still land on a dead enemy for show (e.g. during the victory finale).
            if (target.IsDead && target != Enemy) return;
            if (stacks > 0 && !target.IsDead && TryNegateStatus(target, data, stacks)) return;

            StatusEffect status = target.GetStatus(data);
            int oldStacks = status != null ? status.Stacks : 0;
            int newStacks = Mathf.Max(0, oldStacks + stacks);
            if (newStacks == oldStacks) return;

            bool applied = status == null;
            if (applied)
            {
                status = data.CreateEffect();
                if (status == null)
                {
                    Debug.LogError($"Combat: {data.name} created no status effect.", data);
                    return;
                }
                status.Data = data;
                status.Owner = target;
                target.AddStatus(status);
            }

            status.Stacks = newStacks;
            bool removed = newStacks == 0 && !status.StaysAtZeroStacks;
            if (removed) target.RemoveStatus(status);

            StatusChangedEvent statusEvent = new StatusChangedEvent(target, data, oldStacks, newStacks, reaction, applied, removed);
            Log(statusEvent);

            // No triggers on a dead enemy, as with its hits.
            if (target.IsDead) return;
            foreach (CombatListener listener in GetListeners(target)) listener.OnStatusChanged(this, statusEvent);
        }

        internal void ResolveStartTurn(Combatant combatant)
        {
            if (!IsInFight(combatant) || combatant.IsDead) return;

            Log(new TurnStartedEvent(combatant));

            int lost = GetBlockLost(combatant, buffer);
            if (lost > 0) ChangeBlock(combatant, combatant.Block - lost);

            foreach (CombatListener listener in GetListeners(combatant)) listener.OnTurnStarted(this, combatant);
        }

        internal void ResolveEndTurn(Combatant combatant)
        {
            if (!IsInFight(combatant) || combatant.IsDead) return;

            Log(new TurnEndedEvent(combatant));
            foreach (CombatListener listener in GetListeners(combatant)) listener.OnTurnEnded(this, combatant);
        }

        internal void ResolveEndSwap()
        {
            if (IsOver) return;

            // The player made the swap, so their listeners go first.
            foreach (CombatListener listener in GetListeners(Player)) listener.OnSwapEnded(this);
        }

        internal void ResolveStartFight()
        {
            if (IsOver) return;

            foreach (CombatListener listener in GetListeners(Player)) listener.OnFightStarted(this);
        }

        // Board triggers stop with the fight, so nothing reacts to the victory finale clearing the board.
        internal void ResolveMatch(MatchEvent matchEvent)
        {
            if (IsOver || matchEvent == null) return;

            // The player made the match, so their listeners go first.
            foreach (CombatListener listener in GetListeners(Player)) listener.OnMatch(this, matchEvent);
        }

        internal void ResolveTileDestroyed(TileDestroyedEvent destroyedEvent)
        {
            if (IsOver || destroyedEvent == null) return;

            foreach (CombatListener listener in GetListeners(Player)) listener.OnTileDestroyed(this, destroyedEvent);
        }

        /// <summary>Logs that a charm did something, so its icon flashes as the event is shown.</summary>
        internal void ResolveCharmTriggered(Charm charm)
        {
            if (charm == null || !IsInFight(charm.Owner)) return;

            Log(new CharmTriggeredEvent(charm));
        }

        /// <summary>Logs a charm's new counter, so its icon updates as the event is shown.</summary>
        internal void ResolveCharmCounter(Charm charm, int? value)
        {
            if (charm == null || !IsInFight(charm.Owner)) return;

            Log(new CharmCounterChangedEvent(charm, value));
        }

        /// <summary>Adds a charm's coins to the run's purse and logs them, so the counter shows them as the event is shown.</summary>
        internal void ResolveCharmCoins(CharmCoinsAction action)
        {
            Charm charm = action.Charm;
            if (charm == null || action.Amount <= 0 || !IsInFight(charm.Owner)) return;

            CoinPurse purse = charm.Context?.Coins;
            if (purse == null) return;

            purse.Gain(action.Amount);
            Log(new CharmCoinsGainedEvent(charm, action.Amount, action.Style));
        }

        internal void ResolveCountdown(Combatant target, int newCountdown)
        {
            if (!IsInFight(target) || target.IsDead) return;

            newCountdown = Mathf.Max(0, newCountdown);
            int oldCountdown = target.IntentCountdown;
            if (newCountdown == oldCountdown) return;

            target.IntentCountdown = newCountdown;
            CountdownChangedEvent countdownEvent = new CountdownChangedEvent(target, oldCountdown, newCountdown);
            Log(countdownEvent);
            foreach (CombatListener listener in GetListeners(target)) listener.OnCountdownChanged(this, countdownEvent);
        }

        /// <summary>Sets an enemy's intent and logs it, even when it is the same intent again.</summary>
        internal void ResolveIntent(Combatant target, EnemyIntent intent, bool interrupted)
        {
            if (!IsInFight(target) || target.IsDead) return;

            EnemyIntent oldIntent = target.Intent;
            target.Intent = intent;
            IntentChangedEvent intentEvent = new IntentChangedEvent(target, oldIntent, intent, interrupted);
            Log(intentEvent);
            foreach (CombatListener listener in GetListeners(target)) listener.OnIntentChanged(this, intentEvent);
        }

        /// <summary>
        /// Starts <paramref name="target"/>'s interrupt sequence (<see cref="IntentSchedule.Interrupt"/>) and switches to
        /// its first intent, if it still shows <paramref name="interruptedIntent"/> (so two interrupts queued together act
        /// once) and has interrupt intents.
        /// </summary>
        internal void ResolveInterrupt(Combatant target, EnemyIntent interruptedIntent)
        {
            if (!IsInFight(target) || target.IsDead || target.Intent != interruptedIntent || target.IntentSchedule == null) return;

            EnemyIntent next = target.IntentSchedule.Interrupt();
            if (next != null) ResolveIntent(target, next, true);
        }

        /// <summary>
        /// Additive modifiers first (Strength, charms), then multipliers (Weak, Vulnerable), rounded down once at the
        /// end, as in Slay the Spire.
        /// </summary>
        private void ModifyDamage(DamageInfo damage, List<CombatListener> into)
        {
            if (damage.Source != null)
            {
                foreach (CombatListener listener in GetListenersOwnedBy(damage.Source, into)) listener.ModifyOutgoingDamage(this, damage);
            }
            foreach (CombatListener listener in GetListenersOwnedBy(damage.Target, into)) listener.ModifyIncomingDamage(this, damage);

            float multiplier = 1f;
            if (damage.Source != null)
            {
                foreach (CombatListener listener in GetListenersOwnedBy(damage.Source, into)) multiplier *= listener.GetOutgoingDamageMultiplier(this, damage);
            }
            foreach (CombatListener listener in GetListenersOwnedBy(damage.Target, into)) multiplier *= listener.GetIncomingDamageMultiplier(this, damage);

            damage.Amount = Mathf.Max(0, ApplyMultiplier(damage.Amount, multiplier));
        }

        private static int ApplyMultiplier(int amount, float multiplier)
        {
            if (amount <= 0 || Mathf.Approximately(multiplier, 1f)) return amount;
            // The small margin stops float error rounding an exact result down (e.g. 4 x 0.75 coming out as 2.9999).
            return Mathf.Max(0, Mathf.FloorToInt(amount * multiplier + 0.0001f));
        }

        /// <summary>
        /// Asks the target's listeners whether to cancel a status application. A status that negates it loses a stack
        /// at once rather than through the queue, so a second debuff in the same resolve already sees it gone.
        /// </summary>
        private bool TryNegateStatus(Combatant target, StatusDataSO data, int stacks)
        {
            CombatListener negator = null;
            foreach (CombatListener listener in GetListenersOwnedBy(target))
            {
                if (!listener.NegatesStatus(this, data, stacks)) continue;
                negator = listener;
                break;
            }
            if (negator == null) return false;

            if (negator is StatusEffect negatingStatus) ResolveStatus(target, negatingStatus.Data, -1);
            return true;
        }

        /// <summary>
        /// The target's <see cref="CombatListener.ModifyHealthLost"/> caps, in trigger order. Kept between 0 and the
        /// health the hit would have cost, so a listener can only lower it.
        /// </summary>
        private int ModifyHealthLost(DamageInfo damage, int healthLost, List<CombatListener> into)
        {
            // Hits on a dead enemy are for show (overkill, the victory finale), so nothing caps them.
            if (healthLost <= 0 || damage.Target.IsDead) return healthLost;

            int result = healthLost;
            foreach (CombatListener listener in GetListenersOwnedBy(damage.Target, into)) result = listener.ModifyHealthLost(this, damage, result);
            return Mathf.Clamp(result, 0, healthLost);
        }

        private static void SplitDamage(DamageInfo damage, int block, int health, out int blocked, out int healthLost)
        {
            blocked = damage.IgnoresBlock ? 0 : Mathf.Min(block, damage.Amount);
            healthLost = Mathf.Min(health, damage.Amount - blocked);
        }

        private int GetBlockLost(Combatant combatant, List<CombatListener> into)
        {
            int lost = combatant.Block;
            foreach (CombatListener listener in GetListenersOwnedBy(combatant, into)) lost = listener.ModifyBlockLost(this, lost);
            return Mathf.Clamp(lost, 0, combatant.Block);
        }

        private void ChangeBlock(Combatant target, int newBlock)
        {
            int oldBlock = target.Block;
            target.Block = newBlock;

            BlockChangedEvent blockEvent = new BlockChangedEvent(target, oldBlock, newBlock);
            Log(blockEvent);
            foreach (CombatListener listener in GetListeners(target)) listener.OnBlockChanged(this, blockEvent);
        }

        private void Kill(Combatant target)
        {
            target.IsDead = true;

            CombatantDiedEvent diedEvent = new CombatantDiedEvent(target);
            Log(diedEvent);
            foreach (CombatListener listener in GetListeners(target)) listener.OnCombatantDied(this, diedEvent);
        }

        private bool IsInFight(Combatant combatant)
        {
            return combatant == Player || combatant == Enemy;
        }

        private void Log(CombatEvent combatEvent)
        {
            if (events == null) return;

            // Taken now: the rules finish long before the views get to show this event.
            combatEvent.SetPreviews(PreviewDamage(combatEvent.Target), PreviewDamage(GetOpponent(combatEvent.Target)));
            events.Add(combatEvent);
        }

        /// <summary>
        /// Every listener, in trigger order: those owned by <paramref name="first"/> (statuses, then other listeners),
        /// then those owned by the opponent. Snapshot into a reused buffer, so listeners may queue actions freely.
        /// </summary>
        private List<CombatListener> GetListeners(Combatant first)
        {
            buffer.Clear();
            AddOwnedBy(first, buffer);
            AddOwnedBy(GetOpponent(first), buffer);
            return buffer;
        }

        /// <summary>Only the listeners owned by <paramref name="owner"/>, for modifiers that act on their own side.</summary>
        private List<CombatListener> GetListenersOwnedBy(Combatant owner)
        {
            return GetListenersOwnedBy(owner, buffer);
        }

        private List<CombatListener> GetListenersOwnedBy(Combatant owner, List<CombatListener> into)
        {
            into.Clear();
            AddOwnedBy(owner, into);
            return into;
        }

        private void AddOwnedBy(Combatant owner, List<CombatListener> into)
        {
            foreach (StatusEffect status in owner.Statuses) into.Add(status);
            foreach (CombatListener listener in listeners)
            {
                if (listener.Owner == owner) into.Add(listener);
            }
        }
    }
}
