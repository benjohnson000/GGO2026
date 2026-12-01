using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace benjohnson
{
    /// <summary>
    /// A - / + volume control for the music or SFX master volume. The volume lives on the manager, so it
    /// survives this control's scene being reloaded.
    /// </summary>
    public class VolumeStepper : MonoBehaviour
    {
        public enum Channel
        {
            Music,
            SFX
        }

        [SerializeField] private Channel channel;
        [SerializeField] private Button minusButton;
        [SerializeField] private Button plusButton;
        [Tooltip("Optional. Shows the volume as a percentage.")]
        [SerializeField] private TMP_Text valueLabel;
        [Tooltip("How much one press changes the volume (0 to 1).")]
        [Range(0.01f, 1f)][SerializeField] private float step = 0.1f;

        private void OnEnable()
        {
            if (minusButton != null) minusButton.onClick.AddListener(Decrease);
            if (plusButton != null) plusButton.onClick.AddListener(Increase);
            Refresh();
        }

        private void OnDisable()
        {
            if (minusButton != null) minusButton.onClick.RemoveListener(Decrease);
            if (plusButton != null) plusButton.onClick.RemoveListener(Increase);
        }

        private void Start()
        {
            // The managers live in another scene and may wake after this, so read them in Start.
            Refresh();
        }

        private void Decrease() => Change(-step);

        private void Increase() => Change(step);

        private void Change(float delta)
        {
            if (!TryGetVolume(out float volume)) return;

            // Round to whole steps so repeated presses don't drift through float error.
            float steps = Mathf.Round((volume + delta) / step);
            float next = Mathf.Clamp01(steps * step);

            switch (channel)
            {
                case Channel.Music: MusicManager.instance.SetMusicVolume(next); break;
                case Channel.SFX: SFXManager.instance.SetVolume(next); break;
            }
            Refresh();
        }

        private void Refresh()
        {
            bool found = TryGetVolume(out float volume);

            if (valueLabel != null) valueLabel.text = found ? $"{Mathf.RoundToInt(volume * 100f)}%" : "-";
            if (minusButton != null) minusButton.interactable = found && volume > 0f;
            if (plusButton != null) plusButton.interactable = found && volume < 1f;
        }

        private bool TryGetVolume(out float volume)
        {
            switch (channel)
            {
                case Channel.Music when MusicManager.instance != null:
                    volume = MusicManager.instance.Volume;
                    return true;
                case Channel.SFX when SFXManager.instance != null:
                    volume = SFXManager.instance.Volume;
                    return true;
                default:
                    volume = 0f;
                    return false;
            }
        }
    }
}
