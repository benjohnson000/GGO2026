using System.Collections;
using System.Collections.Generic;
using benjohnson;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ggo2026
{
    /// <summary>
    /// The screen that closes out a run. <see cref="EncounterView"/> calls <see cref="Show"/> once the player dies or the last
    /// encounter is won: the victory or defeat card slides in, then the stats panel (rows from <see cref="EndScreenConfigSO"/>
    /// filled from <see cref="PlayerRunStats"/>, revealed one by one) and the buttons. Main Menu and New Run reload this
    /// object's scene (the UI scene, where the run's state lives) under the transition, so the next run starts fresh.
    /// <para>Put it on an object that stays active (e.g. the UI <c>Canvas</c>), with the cards and panels as children it
    /// shows; give them <see cref="MenuPanel"/>s to slide. Slide direction, speed and delay are set on each MenuPanel.</para>
    /// </summary>
    public class EndScreen : Singleton<EndScreen>
    {
        [SerializeField] private EndScreenConfigSO config;

        [Header("Panels")]
        [Tooltip("Shown after a won run. Give it a MenuPanel with Slide From Top and Is Menu off.")]
        [SerializeField] private GameObject victoryCard;

        [Tooltip("Shown after a lost run. Give it a MenuPanel with Slide From Top and Is Menu off.")]
        [SerializeField] private GameObject defeatCard;

        [Tooltip("The stats panel. Give it a MenuPanel with Is Menu on (it blocks the board) and no Close Button; its Show Delay holds it back until the card is in.")]
        [SerializeField] private GameObject statsPanel;

        [Tooltip("Optional. The buttons, if they slide in on their own (MenuPanel with Is Menu off and a longer Show Delay). Leave empty if they sit inside the stats panel.")]
        [SerializeField] private GameObject buttonsPanel;

        [Header("Stats")]
        [Tooltip("A row in the stats panel, copied once per stat. Hidden at start.")]
        [SerializeField] private EndScreenStatRow rowTemplate;

        [Tooltip("Where rows are made, e.g. an object with a Vertical Layout Group. Defaults to the template's parent.")]
        [SerializeField] private Transform rowParent;

        [Header("Buttons")]
        [Tooltip("Wired in code; leave its OnClick empty. Give it a MenuPanel (Slide From Bottom, Is Menu off) to slide up on its own.")]
        [SerializeField] private Button mainMenuButton;

        [Tooltip("Wired in code; leave its OnClick empty. Give it a MenuPanel (Slide From Bottom, Is Menu off) to slide up on its own.")]
        [SerializeField] private Button newRunButton;

        [Tooltip("Scene the Main Menu button loads. Must be in Build Settings.")]
        [SerializeField] private string mainMenuScene = "MainMenu";

        [Tooltip("Scene the New Run button loads. Must be in Build Settings.")]
        [SerializeField] private string newRunScene = "Game";

        [Tooltip("Optional. Transition for both buttons. Empty uses the SceneController's default.")]
        [SerializeField] private TransitionInfoSO transition;

        [Header("New Game+")]
        [Tooltip("After the first win the New Run button reads this and carries the run on into New Game+ (loading the New Run Scene without resetting the run).")]
        [SerializeField] private string newGamePlusLabel = "New Game+";

        [Tooltip("Optional. The New Run button's label. Defaults to the first TMP text under the button.")]
        [SerializeField] private TMP_Text newRunLabel;

        [Header("Top Bar")]
        [Tooltip("Optional. Slid out as the end screen comes in.")]
        [SerializeField] private TopBar topBar;

        private readonly List<EndScreenStatRow> rows = new List<EndScreenStatRow>();
        private Coroutine reveal;
        private bool leaving;
        private bool offersNewGamePlus;
        private string newRunText;

        /// <summary>True from <see cref="Show"/> until the screen is left.</summary>
        public bool IsShown { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            if (instance != this) return;

            if (config == null) Debug.LogError($"{name}: EndScreen needs an End Screen Config assigned.", this);
            if (statsPanel == null) Debug.LogError($"{name}: EndScreen needs its Stats Panel assigned.", this);
            if (rowTemplate == null) Debug.LogError($"{name}: EndScreen needs a Row Template assigned.", this);
            if (rowTemplate != null && rowTemplate.gameObject == gameObject) Debug.LogError($"{name}: the Row Template must be its own object.", this);
            if (rowTemplate != null && rowTemplate.gameObject.scene.IsValid()) rowTemplate.gameObject.SetActive(false);

            if (newRunLabel == null && newRunButton != null) newRunLabel = newRunButton.GetComponentInChildren<TMP_Text>(true);
            if (newRunLabel != null) newRunText = newRunLabel.text;

            // Hidden at once: the panels are laid out where they rest, and MenuPanel slides them in from there.
            HideImmediate(victoryCard);
            HideImmediate(defeatCard);
            HideImmediate(statsPanel);
            HideImmediate(buttonsPanel);
            HideButton(mainMenuButton);
            HideButton(newRunButton);
        }

        private void OnEnable()
        {
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            if (newRunButton != null) newRunButton.onClick.AddListener(OnNewRunClicked);
        }

        private void OnDisable()
        {
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
            if (newRunButton != null) newRunButton.onClick.RemoveListener(OnNewRunClicked);
            reveal = null;
        }

        /// <summary>
        /// Ends the run (<see cref="PlayerRunStats.Finish"/>) and shows the screen for a won (<paramref name="playerWon"/>) or
        /// lost run. Does nothing if it is already shown.
        /// </summary>
        public void Show(bool playerWon)
        {
            if (IsShown) return;
            IsShown = true;
            leaving = false;

            PlayerRunStats stats = PlayerRunStats.instance;
            if (stats != null) stats.Finish(playerWon);
            else Debug.LogWarning($"{name}: no PlayerRunStats found, so the end screen has no stats.", this);

            if (topBar != null) topBar.HideForRunEnd();

            // The first win offers New Game+ in place of New Run; the second (or any loss) ends the run for good.
            RunEncounters run = RunEncounters.instance;
            offersNewGamePlus = playerWon && run != null && run.CanStartNewGamePlus;
            if (newRunLabel != null) newRunLabel.text = offersNewGamePlus ? newGamePlusLabel : newRunText;

            MenuPanel.SetShown(playerWon ? defeatCard : victoryCard, false);
            MenuPanel.SetShown(playerWon ? victoryCard : defeatCard, true);

            BuildRows(stats != null ? stats.Stats : null, playerWon);
            SetButtonsInteractable(true);
            MenuPanel.SetShown(statsPanel, true);
            MenuPanel.SetShown(buttonsPanel, true);
            ShowButton(mainMenuButton);
            ShowButton(newRunButton);

            if (reveal != null) StopCoroutine(reveal);
            reveal = StartCoroutine(RevealRows());
        }

        private void BuildRows(RunStats stats, bool playerWon)
        {
            foreach (EndScreenStatRow row in rows)
            {
                if (row != null) Destroy(row.gameObject);
            }
            rows.Clear();
            if (config == null || rowTemplate == null) return;

            Transform parent = rowParent != null ? rowParent : rowTemplate.transform.parent;
            float now = PlayerRunStats.Now;
            foreach (EndScreenStatLine line in config.Lines)
            {
                if (line == null || !line.ShowsFor(playerWon)) continue;

                int value = stats != null ? stats.Get(line.Stat, now) : 0;
                if (config.HideZeroValues && value == 0) continue;

                EndScreenStatRow row = Instantiate(rowTemplate, parent);
                row.Set(line.Label, stats != null ? stats.Format(line.Stat, now) : "0");
                row.gameObject.SetActive(true);
                // Hidden until the reveal reaches it; still laid out, so the panel is its full size as it slides.
                row.Group.alpha = 0f;
                rows.Add(row);
            }
        }

        /// <summary>Once the stats panel has slid in, pops each row in turn.</summary>
        private IEnumerator RevealRows()
        {
            // MenuPanel.IsAnimating also covers its Show Delay, so this waits for the panel to arrive.
            MenuPanel panel = statsPanel != null ? statsPanel.GetComponent<MenuPanel>() : null;
            yield return null;
            while (panel != null && panel.IsAnimating) yield return null;

            if (config != null && config.FirstRowDelay > 0f) yield return new WaitForSecondsRealtime(config.FirstRowDelay);

            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] != null) StartCoroutine(PopRow(rows[i]));
                if (config != null && config.RowInterval > 0f && i < rows.Count - 1) yield return new WaitForSecondsRealtime(config.RowInterval);
            }
            reveal = null;
        }

        private IEnumerator PopRow(EndScreenStatRow row)
        {
            PlayRowSound();

            float duration = config != null ? config.RowPopDuration : 0f;
            float startScale = config != null ? config.RowPopScale : 1f;
            Transform rowTransform = row.transform;
            Vector3 restScale = rowTransform.localScale;

            float elapsed = 0f;
            while (elapsed < duration && row != null)
            {
                float t = elapsed / duration;
                float eased = t * (2f - t);
                row.Group.alpha = eased;
                rowTransform.localScale = restScale * Mathf.Lerp(startScale, 1f, eased);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }

            if (row == null) yield break;
            row.Group.alpha = 1f;
            rowTransform.localScale = restScale;
        }

        private void PlayRowSound()
        {
            SoundProfileSO sound = config != null ? config.RowSound : null;
            if (sound == null || !sound.HasClips) return;

            SFXManager sfx = SFXManager.instance;
            if (sfx != null) sfx.PlaySound(sound);
        }

        private void OnMainMenuClicked() => Leave(mainMenuScene);

        private void OnNewRunClicked()
        {
            if (offersNewGamePlus) ContinueIntoNewGamePlus();
            else Leave(newRunScene);
        }

        /// <summary>
        /// Carries the run on into New Game+: picks the second set of enemies, restarts the stats, hides this screen and
        /// loads <see cref="newRunScene"/> without reloading the UI scene, so deck, charms, health and coins are kept.
        /// </summary>
        private void ContinueIntoNewGamePlus()
        {
            if (leaving) return;

            SceneController scenes = SceneController.instance;
            if (scenes == null)
            {
                Debug.LogError($"{name}: no SceneController found, so '{newRunScene}' can't load. Press Play from PersistentScene.", this);
                return;
            }
            if (scenes.IsTransitioning) return;

            RunEncounters run = RunEncounters.instance;
            if (run == null || !run.CanStartNewGamePlus)
            {
                Leave(newRunScene);
                return;
            }

            run.StartNewGamePlus();
            PlayerHealth health = PlayerHealth.instance;
            if (health != null) health.ResetToFull();
            PlayerRunStats stats = PlayerRunStats.instance;
            if (stats != null) stats.Resume();

            if (reveal != null) StopCoroutine(reveal);
            reveal = null;
            offersNewGamePlus = false;
            IsShown = false;
            SetButtonsInteractable(false);

            MenuPanel.SetShown(victoryCard, false);
            MenuPanel.SetShown(defeatCard, false);
            MenuPanel.SetShown(statsPanel, false);
            MenuPanel.SetShown(buttonsPanel, false);
            HideButtonAnimated(mainMenuButton);
            HideButtonAnimated(newRunButton);

            scenes.LoadEnvironment(newRunScene, transition);
        }

        /// <summary>Loads <paramref name="sceneName"/>, reloading this object's scene (the run's state) under the transition.</summary>
        private void Leave(string sceneName)
        {
            if (leaving) return;

            SceneController scenes = SceneController.instance;
            if (scenes == null)
            {
                Debug.LogError($"{name}: no SceneController found, so '{sceneName}' can't load. Press Play from PersistentScene.", this);
                return;
            }
            if (scenes.IsTransitioning) return;

            leaving = true;
            SetButtonsInteractable(false);
            scenes.LoadEnvironmentReloading(sceneName, new[] { gameObject.scene.name }, transition);
        }

        private void SetButtonsInteractable(bool interactable)
        {
            if (mainMenuButton != null) mainMenuButton.interactable = interactable;
            if (newRunButton != null) newRunButton.interactable = interactable;
        }

        /// <summary>Slides in a button that has its own MenuPanel. Buttons without one show with their panel.</summary>
        private static void ShowButton(Button button)
        {
            if (button != null && button.TryGetComponent(out MenuPanel panel)) panel.Show();
        }

        /// <summary>Hides a button that has its own MenuPanel, ready to slide in. Buttons without one are left alone.</summary>
        private static void HideButton(Button button)
        {
            if (button != null && button.TryGetComponent(out MenuPanel panel)) panel.HideImmediate();
        }

        /// <summary>Slides out a button that has its own MenuPanel. Buttons without one hide with their panel.</summary>
        private static void HideButtonAnimated(Button button)
        {
            if (button != null && button.TryGetComponent(out MenuPanel panel)) panel.Hide();
        }

        private static void HideImmediate(GameObject target)
        {
            if (target == null) return;
            if (target.TryGetComponent(out MenuPanel panel)) panel.HideImmediate();
            else target.SetActive(false);
        }
    }
}
