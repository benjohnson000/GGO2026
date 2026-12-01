using UnityEngine;

namespace benjohnson
{
    public class MusicManager : Singleton<MusicManager>
    {
        [SerializeField] private AudioSource musicSource;
        [Range(0f, 1f)][SerializeField] private float volume = 1f;

        // Per-track volume of the current clip, so master volume changes keep the relative level
        private float trackVolume = 1f;

        /// <summary>The clip assigned to the music source, or null.</summary>
        public AudioClip CurrentClip => musicSource.clip;

        /// <summary>Master music volume, 0 to 1.</summary>
        public float Volume => volume;

        /// <summary>True while the music source is playing.</summary>
        public bool IsPlaying => musicSource.isPlaying;

        public void PlayMusic(AudioClip clip, float volume = 1f, bool loop = true)
        {
            if (clip == null)
            {
                Debug.LogWarning("Music clip is null.");
                return;
            }

            trackVolume = Mathf.Clamp01(volume);
            musicSource.clip = clip;
            musicSource.volume = trackVolume * this.volume;
            musicSource.loop = loop;
            musicSource.Play();
        }

        public void StopMusic()
        {
            musicSource.Stop();
        }

        public void SetMusicVolume(float volume)
        {
            this.volume = Mathf.Clamp01(volume);
            if (musicSource.isPlaying)
            {
                musicSource.volume = trackVolume * this.volume;
            }
        }
    }
}
