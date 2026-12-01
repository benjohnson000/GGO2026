using System;
using System.Collections.Generic;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The turn flow of one fight, with no presentation. The player's turn is a fixed number of swaps
    /// (<see cref="Combat.GetSwapsPerTurn"/>), counted down on the enemy's <see cref="Combatant.IntentCountdown"/>.
    /// While it lasts the enemy telegraphs an intent, which an Interrupt status can break off (<see cref="InterruptStatusSO"/>).
    /// After the last swap the enemy takes its turn:
    /// <code>
    /// EndTurn(player) → StartTurn(enemy) → intent actions → EndTurn(enemy) → StartTurn(player) → next intent → reset swaps
    /// </code>
    /// The enemy's <see cref="IntentSchedule"/> picks each next intent (startup, interrupt, then random). Like
    /// <see cref="Combat"/>, every call resolves instantly and returns the events it produced, in order
    /// (<see cref="AdvanceSwap"/> splits them into <see cref="EncounterStep"/>s).
    /// </summary>
    public class Encounter
    {
        private readonly IntentSchedule schedule;

        public Combat Combat { get; }
        public Combatant Player => Combat.Player;
        public Combatant Enemy => Combat.Enemy;

        /// <summary>The intent the enemy is telegraphing, or null before <see cref="Begin"/> or with no intents.</summary>
        public EnemyIntent CurrentIntent => Enemy.Intent;

        public bool IsOver => Combat.IsOver;
        public bool PlayerWon => Enemy.IsDead && !Player.IsDead;

        /// <param name="schedule">The enemy's intents and their order for this fight (<see cref="EnemyDataSO.CreateIntentSchedule"/>). Null: it never acts.</param>
        public Encounter(Combat combat, IntentSchedule schedule)
        {
            Combat = combat ?? throw new ArgumentNullException(nameof(combat));
            this.schedule = schedule ?? IntentSchedule.Empty;
            Enemy.IntentSchedule = this.schedule;
        }

        /// <summary>
        /// Applies both sides' starting statuses (player first), fires fight-start triggers
        /// (<see cref="CombatListener.OnFightStarted"/>), picks the enemy's first intent and starts counting the
        /// player's first turn. Call once, before the first swap.
        /// </summary>
        public List<CombatEvent> Begin()
        {
            List<CombatEvent> events = new List<CombatEvent>();
            ApplyStartingStatuses(Player, events);
            ApplyStartingStatuses(Enemy, events);
            if (IsOver) return events;

            // Charms' fight-start triggers, once both sides are set up.
            events.AddRange(Combat.Execute(new StartFightAction()));
            if (IsOver) return events;

            if (schedule.IsEmpty) Debug.LogWarning($"Encounter: {Enemy.DisplayName} has no intents, so it never acts.");
            else if (!schedule.HasRandomIntents) Debug.LogWarning($"Encounter: {Enemy.DisplayName} has no random intents, so it stops acting once its startup intents are done.");
            events.AddRange(Combat.Execute(new SetIntentAction(Enemy, schedule.Next())));
            if (!IsOver) events.AddRange(ResetSwaps());
            return events;
        }

        /// <summary>
        /// Call after an accepted swap has fully resolved (matches, cascades and, later, passives).
        /// Fires per-swap triggers (<see cref="EndSwapAction"/>), then ticks the swaps left in the player's turn and, at
        /// 0, runs the enemy's turn and the start of the player's next one. The events come in order, split into
        /// steps: one per hit of each intent action that ran (with every reaction to it) and one for each run of events
        /// between them.
        /// </summary>
        public List<EncounterStep> AdvanceSwap()
        {
            List<EncounterStep> steps = new List<EncounterStep>();
            if (IsOver) return steps;

            // Per-swap triggers (e.g. per-swap poison) resolve first, so they can end the fight before the enemy acts.
            AddEvents(steps, Combat.Execute(new EndSwapAction()));
            if (IsOver) return steps;

            AddEvents(steps, Combat.Execute(new ChangeCountdownAction(Enemy, -1)));
            // Checked after resolving, since a listener may have added or removed swaps.
            if (!IsOver && Enemy.IntentCountdown <= 0) RunEnemyTurn(steps);
            return steps;
        }

        /// <summary>
        /// Ends the player's turn now, with swaps still left (the End Turn button): the enemy takes its turn, as after
        /// the last swap. The player's turn-end triggers still see the swaps left (charms such as Lazy Shift read them),
        /// then the swaps left go to 0. No per-swap triggers fire, since no swap was made.
        /// Returns the steps, as <see cref="AdvanceSwap"/> does; empty if the fight is over.
        /// </summary>
        public List<EncounterStep> EndTurn()
        {
            List<EncounterStep> steps = new List<EncounterStep>();
            if (IsOver) return steps;

            RunEnemyTurn(steps);
            return steps;
        }

        private void RunEnemyTurn(List<EncounterStep> steps)
        {
            // Read now: an interrupt during the player's turn has already swapped it (e.g. to Snooze), and that is what fires.
            EnemyIntent intent = CurrentIntent;
            int interruptsBefore = schedule.InterruptCount;

            // While this runs, the countdown still holds the swaps the player left unused (0 after their last swap).
            AddEvents(steps, Combat.EndTurn(Player));
            if (IsOver) return;

            // Ended early: the unused swaps are gone. Ends the turn even if a listener added swaps back.
            if (Enemy.IntentCountdown > 0)
            {
                AddEvents(steps, Combat.Execute(new SetCountdownAction(Enemy, 0)));
                if (IsOver) return;
            }

            AddEvents(steps, Combat.StartTurn(Enemy));
            if (IsOver) return;

            // Each hit of each action resolves on its own, reactions included (e.g. Thorns), so the view can show them
            // one at a time.
            IReadOnlyList<IntentActionEntry> entries = intent != null ? intent.Actions : Array.Empty<IntentActionEntry>();
            for (int i = 0; i < entries.Count; i++)
            {
                IntentActionEntry entry = entries[i];
                if (entry == null || entry.Action == null) continue;

                int hits = entry.Hits;
                for (int hit = 0; hit < hits; hit++)
                {
                    CombatAction action = entry.Action.CreateAction(Combat, Enemy, entry);
                    if (action == null) break;

                    steps.Add(new EncounterStep(entry, i, hit, hits, Combat.Execute(action)));
                    if (IsOver) return;
                }
            }

            AddEvents(steps, Combat.EndTurn(Enemy));
            if (IsOver) return;

            AddEvents(steps, Combat.StartTurn(Player));
            if (IsOver) return;

            // An interrupt during this turn (e.g. from Thorns) has already shown the next turn's intent.
            if (schedule.InterruptCount == interruptsBefore)
            {
                AddEvents(steps, Combat.Execute(new SetIntentAction(Enemy, schedule.Next())));
                if (IsOver) return;
            }
            AddEvents(steps, ResetSwaps());
        }

        private void ApplyStartingStatuses(Combatant combatant, List<CombatEvent> events)
        {
            foreach (StatusStacks starting in combatant.StartingStatuses)
            {
                if (starting == null || starting.Status == null || starting.Stacks == 0) continue;
                events.AddRange(Combat.Execute(new ApplyStatusAction(combatant, starting.Status, starting.Stacks)));
            }
        }

        /// <summary>Starts counting a new player turn: the swaps left go back to <see cref="Combat.GetSwapsPerTurn"/>.</summary>
        private List<CombatEvent> ResetSwaps()
        {
            return Combat.Execute(new SetCountdownAction(Enemy, Combat.GetSwapsPerTurn(Player)));
        }

        /// <summary>Adds events not caused by an intent action, joining them onto the last step if it is one of those too.</summary>
        private static void AddEvents(List<EncounterStep> steps, List<CombatEvent> events)
        {
            if (events.Count == 0) return;

            EncounterStep last = steps.Count > 0 ? steps[steps.Count - 1] : null;
            if (last != null && last.Entry == null) last.Events.AddRange(events);
            else steps.Add(new EncounterStep(events));
        }

    }
}
