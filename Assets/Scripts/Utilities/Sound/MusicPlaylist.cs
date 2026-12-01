using System.Collections;
using UnityEngine;

namespace benjohnson
{
    /// <summary>
    /// Plays a list of songs through the <see cref="MusicManager"/> on the same object, one after another.
    /// Stop it with <see cref="Stop"/> rather than <see cref="MusicManager.StopMusic"/>, which it would read
    /// as the song ending and move on to the next one.
    /// </summary>
    [RequireComponent(typeof(MusicManager))]
    public class MusicPlaylist : MonoBehaviour
    {
        [SerializeField] private AudioClip[] tracks;
        [Range(0f, 1f)][SerializeField] private float trackVolume = 1f;
        [Tooltip("Start from the first track again after the last one ends.")]
        [SerializeField] private bool loopPlaylist = true;
        [SerializeField] private bool playOnStart = true;

        private MusicManager musicManager;
        private Coroutine playRoutine;

        private void Awake()
        {
            musicManager = GetComponent<MusicManager>();
        }

        private void Start()
        {
            if (playOnStart) Play();
        }

        /// <summary>Starts the playlist from the given track index, replacing any music already playing.</summary>
        public void Play(int startIndex = 0)
        {
            if (tracks == null || tracks.Length == 0)
            {
                Debug.LogWarning($"{name}: MusicPlaylist has no tracks.", this);
                return;
            }

            Stop();
            playRoutine = StartCoroutine(PlayTracks(Mathf.Clamp(startIndex, 0, tracks.Length - 1)));
        }

        public void Stop()
        {
            if (playRoutine == null) return;

            StopCoroutine(playRoutine);
            playRoutine = null;
            musicManager.StopMusic();
        }

        private IEnumerator PlayTracks(int index)
        {
            while (index < tracks.Length)
            {
                AudioClip clip = tracks[index];
                if (clip != null)
                {
                    musicManager.PlayMusic(clip, trackVolume, false);

                    // Wait until the clip finishes, or something else replaces it.
                    while (musicManager.IsPlaying && musicManager.CurrentClip == clip)
                    {
                        yield return null;
                    }

                    // Another caller started different music; hand over to it.
                    if (musicManager.CurrentClip != clip)
                    {
                        playRoutine = null;
                        yield break;
                    }
                }
                else
                {
                    // Skip empty slots, but yield so a looping list of only empty slots can't freeze the game.
                    yield return null;
                }

                index++;
                if (loopPlaylist && index >= tracks.Length) index = 0;
            }

            playRoutine = null;
        }
    }
}
