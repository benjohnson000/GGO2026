using System.Collections;
using System.Collections.Generic;
using benjohnson;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// The player's turn UI: how many swaps are left before the enemy acts, and an End Turn button that ends the turn
    /// early (<see cref="BoardView.EndTurn"/>). The count ticks down the moment a swap is made
    /// (<see cref="BoardView.EncounterAdvanced"/>); other changes, like the reset at the start of a turn, follow
    /// playback (<see cref="EncounterView.EventShown"/>). The button is only clickable while the board would
    /// accept a swap. Every reference except the encounter is optional.
    /// <para>The counter panel slides in when the fight starts and out once a combatant dies. The End Turn panel slides
    /// in shortly after each player turn starts, once the board is ready, and out when the count reaches 0 or the
    /// turn ends. Both use
    /// <see cref="MenuPanel.SetShown"/>, so they slide if they have a MenuPanel (with Is Menu off) and otherwise just
    /// appear. Neither panel may be this object, since hiding it would switch this script off.</para>
    /// </summary>
    public class TurnView : MonoBehaviour
    {
        [Tooltip("The scene's EncounterView, whose swap counter this shows.")]
        [SerializeField] private EncounterView encounter;

        [Tooltip("The scene's BoardView, which runs the enemy's turn when the button is pressed. Without it there is no button.")]
        [SerializeField] private BoardView board;

        [Header("Counter")]
        [Tooltip("Optional. The counter's panel, shown from the start of the fight until a combatant dies. A child of this object, not this object.")]
        [SerializeField] private GameObject counterPanel;

        [Tooltip("Shows the swaps left this turn.")]
        [SerializeField] private TMP_Text countText;

        [Tooltip("Text for the count; {0} is the number, e.g. \"{0}\" or \"Swaps left: {0}\". \\n makes a new line.")]
        [SerializeField] private string format = "{0}";

        [Tooltip("How far past full size the counter swells each time it changes. 0 = no punch.")]
        [Min(0f)]
        [SerializeField] private float punchBump = 0.25f;

        [Min(0f)]
        [SerializeField] private float punchDuration = 0.2f;

        [Tooltip("Optional. What punches when the count changes. Defaults to the count text.")]
        [SerializeField] private Transform punchTarget;

        [Header("End Turn")]
        [Tooltip("Optional. Ends the turn when clicked; wired up in code, so leave its OnClick list empty.")]
        [SerializeField] private Button endTurnButton;

        [Tooltip("Optional. The End Turn button's panel, shown during the player's turn. A child of this object, not this object.")]
        [SerializeField] private GameObject endTurnPanel;

        [Tooltip("Seconds after the player's turn starts and the board is ready before the End Turn panel shows.")]
        [Min(0f)]
        [SerializeField] private float endTurnShowDelay = 0.25f;

        private Vector3 restScale = Vector3.one;
        private Coroutine punch;
        private int shownCount = -1;
        private Coroutine showEndTurn;
        private bool fightOver;

        private Transform PunchTarget => punchTarget != null ? punchTarget : countText != null ? countText.transform : null;

        private void Awake()
        {
            if (encounter == null) Debug.LogError($"{name}: TurnView needs the scene's EncounterView assigned.", this);
            if (endTurnButton != null && board == null) Debug.LogError($"{name}: TurnView needs the BoardView assigned for its End Turn button to work.", this);
            if (PunchTarget != null) restScale = PunchTarget.localScale;
            if (counterPanel == gameObject || endTurnPanel == gameObject) Debug.LogError($"{name}: TurnView's panels must be children, not its own object, or hiding them switches it off.", this);
        }

        private void OnEnable()
        {
            if (encounter != null) encounter.EventShown += OnEventShown;
            if (board != null) board.EncounterAdvanced += OnEncounterAdvanced;
            if (endTurnButton != null) endTurnButton.onClick.AddListener(OnEndTurnClicked);
        }

        private void OnDisable()
        {
            if (encounter != null) encounter.EventShown -= OnEventShown;
            if (board != null) board.EncounterAdvanced -= OnEncounterAdvanced;
            if (endTurnButton != null) endTurnButton.onClick.RemoveListener(OnEndTurnClicked);

            punch = null;
            showEndTurn = null;
            if (PunchTarget != null) PunchTarget.localScale = restScale;
        }

        private void Start()
        {
            // The fight's opening events may already have been shown; otherwise they set it when they are.
            if (shownCount < 0 && encounter != null && encounter.Combat != null) SetCount(encounter.Combat.Enemy.IntentCountdown, false);

            // Both start out of frame; the counter slides in now and the button once the first turn is ready.
            if (counterPanel != null) counterPanel.SetActive(false);
            if (endTurnPanel != null) endTurnPanel.SetActive(false);
            if (encounter != null && encounter.Combat != null && encounter.Combat.IsOver)
            {
                fightOver = true;
                return;
            }
            MenuPanel.SetShown(counterPanel, true);
            StartPlayerTurn();
        }

        private void Update()
        {
            // BoardView raises no event when it goes idle or busy, so the button checks each frame. It is a cheap bool.
            if (endTurnButton != null) endTurnButton.interactable = board != null && board.CanEndTurn;
        }

        private void OnEndTurnClicked()
        {
            if (board == null || !board.CanEndTurn) return;
            HideEndTurn();
            board.EndTurn();
        }

        private void OnEventShown(CombatEvent combatEvent)
        {
            Combat combat = encounter.Combat;
            if (combat == null) return;

            switch (combatEvent)
            {
                case CountdownChangedEvent countdown when countdown.Target == combat.Enemy:
                    SetCount(countdown.NewCountdown, true);
                    break;
                case TurnStartedEvent started when started.Target == combat.Player:
                    StartPlayerTurn();
                    break;
                case TurnEndedEvent ended when ended.Target == combat.Player:
                    HideEndTurn();
                    break;
                case CombatantDiedEvent _:
                    fightOver = true;
                    HideEndTurn();
                    MenuPanel.SetShown(counterPanel, false);
                    break;
            }
        }

        /// <summary>Shows the swap's countdown tick straight away; its event is skipped when it plays, as the count already matches.</summary>
        private void OnEncounterAdvanced(IReadOnlyList<EncounterStep> steps)
        {
            Combat combat = encounter != null ? encounter.Combat : null;
            if (combat == null) return;

            foreach (EncounterStep step in steps)
            {
                foreach (CombatEvent combatEvent in step.Events)
                {
                    if (!(combatEvent is CountdownChangedEvent countdown) || countdown.Target != combat.Enemy) continue;
                    SetCount(countdown.NewCountdown, true);
                    return;
                }
            }
        }

        private void StartPlayerTurn()
        {
            if (endTurnPanel == null || fightOver || !isActiveAndEnabled) return;
            if (showEndTurn != null) StopCoroutine(showEndTurn);
            showEndTurn = StartCoroutine(ShowEndTurnRoutine());
        }

        private IEnumerator ShowEndTurnRoutine()
        {
            // Waits for the turn's opening events to finish playing, so the button arrives when it can be pressed.
            // Also waits out a count of 0, e.g. the first turn before the fight's opening events set it.
            while ((board != null && !board.CanEndTurn) || shownCount <= 0) yield return null;
            if (endTurnShowDelay > 0f) yield return new WaitForSeconds(endTurnShowDelay);
            showEndTurn = null;
            if (!fightOver) MenuPanel.SetShown(endTurnPanel, true);
        }

        private void HideEndTurn()
        {
            if (showEndTurn != null) StopCoroutine(showEndTurn);
            showEndTurn = null;
            if (endTurnPanel != null && MenuPanel.GetShown(endTurnPanel)) MenuPanel.SetShown(endTurnPanel, false);
        }

        private void SetCount(int count, bool animate)
        {
            if (count == shownCount) return;

            shownCount = count;
            if (countText != null) countText.text = string.Format(format.Replace("\\n", "\n"), count);
            if (animate) Punch();
            if (count <= 0) HideEndTurn();
        }

        private void Punch()
        {
            Transform target = PunchTarget;
            if (target == null || punchBump <= 0f || punchDuration <= 0f || !isActiveAndEnabled) return;

            if (punch != null) StopCoroutine(punch);
            punch = StartCoroutine(PunchRoutine(target));
        }

        private IEnumerator PunchRoutine(Transform target)
        {
            for (float elapsed = 0f; elapsed < punchDuration; elapsed += Time.deltaTime)
            {
                target.localScale = restScale * (1f + Mathf.Sin(elapsed / punchDuration * Mathf.PI) * punchBump);
                yield return null;
            }
            target.localScale = restScale;
            punch = null;
        }
    }
}
