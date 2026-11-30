using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// The player's turn UI: how many swaps are left before the enemy acts, and an End Turn button that ends the turn
    /// early (<see cref="BoardView.EndTurn"/>). The count follows playback (<see cref="EncounterView.EventShown"/>), so it
    /// changes as the swap's events are shown, not ahead of them. The button is only clickable while the board would
    /// accept a swap. Every reference except the encounter is optional.
    /// </summary>
    public class TurnView : MonoBehaviour
    {
        [Tooltip("The scene's EncounterView, whose swap counter this shows.")]
        [SerializeField] private EncounterView encounter;

        [Tooltip("The scene's BoardView, which runs the enemy's turn when the button is pressed. Without it there is no button.")]
        [SerializeField] private BoardView board;

        [Header("Counter")]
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

        private Vector3 restScale = Vector3.one;
        private Coroutine punch;
        private int shownCount = -1;

        private Transform PunchTarget => punchTarget != null ? punchTarget : countText != null ? countText.transform : null;

        private void Awake()
        {
            if (encounter == null) Debug.LogError($"{name}: TurnView needs the scene's EncounterView assigned.", this);
            if (endTurnButton != null && board == null) Debug.LogError($"{name}: TurnView needs the BoardView assigned for its End Turn button to work.", this);
            if (PunchTarget != null) restScale = PunchTarget.localScale;
        }

        private void OnEnable()
        {
            if (encounter != null) encounter.EventShown += OnEventShown;
            if (endTurnButton != null) endTurnButton.onClick.AddListener(OnEndTurnClicked);
        }

        private void OnDisable()
        {
            if (encounter != null) encounter.EventShown -= OnEventShown;
            if (endTurnButton != null) endTurnButton.onClick.RemoveListener(OnEndTurnClicked);

            punch = null;
            if (PunchTarget != null) PunchTarget.localScale = restScale;
        }

        private void Start()
        {
            // The fight's opening events may already have been shown; otherwise they set it when they are.
            if (shownCount < 0 && encounter != null && encounter.Combat != null) SetCount(encounter.Combat.Enemy.IntentCountdown, false);
        }

        private void Update()
        {
            // BoardView raises no event when it goes idle or busy, so the button checks each frame. It is a cheap bool.
            if (endTurnButton != null) endTurnButton.interactable = board != null && board.CanEndTurn;
        }

        private void OnEndTurnClicked()
        {
            if (board != null) board.EndTurn();
        }

        private void OnEventShown(CombatEvent combatEvent)
        {
            if (!(combatEvent is CountdownChangedEvent countdown) || encounter.Combat == null || countdown.Target != encounter.Combat.Enemy) return;
            SetCount(countdown.NewCountdown, true);
        }

        private void SetCount(int count, bool animate)
        {
            if (count == shownCount) return;

            shownCount = count;
            if (countText != null) countText.text = string.Format(format.Replace("\\n", "\n"), count);
            if (animate) Punch();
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
