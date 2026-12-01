using System.Collections;
using UnityEngine;

namespace benjohnson
{
    /// <summary>
    /// Should be attached to a canvas component, responsible for instantiating transition prefabs.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class TransitionController : Singleton<TransitionController>
    {
        /// <param name="startClosed">Skip the close animation and start with the screen already covered
        /// (used on startup so the first scene only plays the open).</param>
        public IEnumerator Transition(TransitionInfoSO transition, IEnumerator switchSceneCallback, bool startClosed = false)
        {
            // Transition close (duration 0 snaps the behaviour straight to its fully closed state)
            TransitionBehavior tb = Instantiate(transition.close.behavior, transform);
            try
            {
                float closeDuration = startClosed ? 0f : transition.close.duration;
                yield return StartCoroutine(tb.Trigger(closeDuration, transition.close.color));

                // Switch scene
                yield return StartCoroutine(switchSceneCallback);
            }
            finally
            {
                // Destroy transition close (also if the scene switch throws, so the screen isn't left covered)
                Destroy(tb.gameObject);
            }

            // Transition open
            tb = Instantiate(transition.open.behavior, transform);
            try
            {
                yield return StartCoroutine(tb.Trigger(transition.open.duration, transition.open.color));
            }
            finally
            {
                Destroy(tb.gameObject);
            }
        }
    }
}
