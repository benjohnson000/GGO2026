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

        /// <summary>True while music is muted. Muted music keeps playing silently, so playlists still advance.</summary>
        public bool IsMuted => musicSource.mute;

        private bool subscribed;

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            // InputManager may wake after this one; try again once every object has woken.
            TrySubscribe();
        }

        private void OnDisable()
        {
            if (!subscribed) return;

            if (InputManager.instance != null)
            {
                InputManager.instance.MutePressed -= ToggleMute;
            }
            subscribed = false;
        }

        private void TrySubscribe()
        {
            if (subscribed || InputManager.instance == null) return;

            InputManager.instance.MutePressed += ToggleMute;
            subscribed = true;
        }

        /// <summary>Mutes or unmutes the music without stopping it.</summary>
        public void SetMuted(bool muted)
        {
            musicSource.mute = muted;
        }

        /// <summary>Flips the music between muted and unmuted. Bound to the M key via InputManager.</summary>
        public void ToggleMute()
        {
            SetMuted(!IsMuted);
        }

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
