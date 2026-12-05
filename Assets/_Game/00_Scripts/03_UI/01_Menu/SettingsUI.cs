using Slafurry.Systems.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Slafurry.UI.Menu
{
    /// <summary>
    /// Binds the Settings sliders to AudioSystem. Sliders carry linear 0-1
    /// values (that is what a player expects to drag); AudioSystem stores and
    /// applies decibels, so both directions go through the same conversion.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        [Header("Sliders (0-1 linear)")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;

        private bool _syncing;

        private void OnEnable()
        {
            Bind();
            SyncFromAudio();
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Bind()
        {
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(OnMasterChanged);
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSFXChanged);
        }

        private void Unbind()
        {
            if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnSFXChanged);
        }

        /// <summary>Pull the stored dB values back into the sliders.</summary>
        public void SyncFromAudio()
        {
            var system = AudioSystem.Instance;
            if (system == null) return;

            _syncing = true;

            if (masterSlider != null) masterSlider.value = AudioSystem.DecibelToLinear(system.MasterDb);
            if (musicSlider != null) musicSlider.value = AudioSystem.DecibelToLinear(system.MusicDb);
            if (sfxSlider != null) sfxSlider.value = AudioSystem.DecibelToLinear(system.SFXDb);

            _syncing = false;
        }

        private void OnMasterChanged(float linear)
        {
            if (_syncing || AudioSystem.Instance == null) return;

            AudioSystem.Instance.UpdateMasterVolume(AudioSystem.LinearToDecibel(linear));
        }

        private void OnMusicChanged(float linear)
        {
            if (_syncing || AudioSystem.Instance == null) return;

            AudioSystem.Instance.UpdateMusicVolume(AudioSystem.LinearToDecibel(linear));
        }

        private void OnSFXChanged(float linear)
        {
            if (_syncing || AudioSystem.Instance == null) return;

            AudioSystem.Instance.UpdateSFXVolume(AudioSystem.LinearToDecibel(linear));
        }
    }
}
