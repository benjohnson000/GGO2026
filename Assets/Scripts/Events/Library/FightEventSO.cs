using System;
using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>Starts the next fight by loading its scene. Offered on its own once every pick is used (<see cref="EventPoolSO.FightEvent"/>).</summary>
    [CreateAssetMenu(menuName = "GGO2026/Events/Fight", fileName = "Fight")]
    public class FightEventSO : EventDataSO
    {
        [Tooltip("Scene loaded for the fight. Must be in Build Settings.")]
        [SerializeField] private string fightScene = "Game";

        public override void Run(EventContext context, Action<bool> onFinished)
        {
            SceneController scenes = SceneController.instance;
            if (scenes == null)
            {
                Debug.LogError($"{name}: no SceneController found, so '{fightScene}' can't load. Press Play from PersistentScene.", this);
                onFinished(false);
                return;
            }
            // Leaves the scene, so onFinished is never called.
            scenes.LoadEnvironment(fightScene);
        }
    }
}
