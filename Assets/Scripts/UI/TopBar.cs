using System;
using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Hides the UI scene's top bar outside a run (e.g. in the main menu) and slides it in once a run scene is first
    /// shown. It then stays up for the rest of the run, through fights and events, until <see cref="HideForRunEnd"/>.
    /// Put it on an object that stays active (e.g. the UI <c>Canvas</c>), not on the top bar itself, which is
    /// deactivated while hidden.
    /// </summary>
    public class TopBar : MonoBehaviour
    {
        [Tooltip("The top bar's MenuPanel. Set it to Slide From Top and untick Is Menu, so it doesn't block the board.")]
        [SerializeField] private MenuPanel panel;

        [Tooltip("Environment scenes that bring the top bar in, e.g. Game. Once in, it stays until the run ends.")]
        [SerializeField] private string[] showInScenes = { "Game" };

        private SceneController scenes;

        /// <summary>True while the top bar is in for a run.</summary>
        public bool InRun { get; private set; }

        // Start, not Awake: the top bar's children (coins, deck, charms) must wake before it is deactivated.
        private void Start()
        {
            if (panel == null)
            {
                Debug.LogError($"{name}: TopBar needs its Panel assigned.", this);
                return;
            }
            if (panel.gameObject == gameObject)
            {
                Debug.LogError($"{name}: TopBar must not be on the top bar's own object, which is deactivated while hidden.", this);
            }

            panel.HideImmediate();

            scenes = SceneController.instance;
            if (scenes == null)
            {
                // No SceneController (e.g. a scene played on its own): show it rather than leave it hidden.
                Show();
                return;
            }

            scenes.EnvironmentShown += OnEnvironmentShown;
            // A run scene may already be up if this scene loaded after it.
            if (!scenes.IsTransitioning) OnEnvironmentShown(scenes.CurrentEnvironment);
        }

        private void OnDestroy()
        {
            if (scenes != null) scenes.EnvironmentShown -= OnEnvironmentShown;
        }

        /// <summary>Slides the top bar out at the end of a run. The next run scene shown brings it back in.</summary>
        public void HideForRunEnd()
        {
            InRun = false;
            if (panel != null) panel.Hide();
        }

        private void OnEnvironmentShown(string sceneName)
        {
            if (InRun || string.IsNullOrEmpty(sceneName)) return;
            if (Array.IndexOf(showInScenes, sceneName) < 0) return;

            Show();
        }

        private void Show()
        {
            InRun = true;
            if (panel != null) panel.Show();
        }
    }
}
