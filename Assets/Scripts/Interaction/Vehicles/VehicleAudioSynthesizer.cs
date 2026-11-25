using System;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Procedural audio DSP synthesizer for vehicle engine harmonic rumble and horn tone.
    /// Runs directly on the audio thread via OnAudioFilterRead.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class VehicleAudioSynthesizer : MonoBehaviour
    {
        private AudioSource _audioSource;
        private bool _isBeingDriven;
        private float _engineRpm = 900f;
        private bool _hornActive;

        private double _phaseEngine;
        private double _phaseHorn;
        private int _sampleRate = 44100;

        private void Awake()
        {
            EnsureAudioSource();
        }

        public void EnsureAudioSource()
        {
            if (_audioSource == null)
            {
                _audioSource = GetComponent<AudioSource>();
                if (_audioSource == null)
                    _audioSource = gameObject.AddComponent<AudioSource>();

                _audioSource.spatialBlend = 0.75f;
                _audioSource.minDistance = 3f;
                _audioSource.maxDistance = 45f;
                _audioSource.playOnAwake = false;
                _audioSource.loop = true;
            }

            if (_sampleRate <= 0)
                _sampleRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 44100;
        }

        public void StartAudio()
        {
            EnsureAudioSource();
            _isBeingDriven = true;
            if (_audioSource != null && !_audioSource.isPlaying)
                _audioSource.Play();
        }

        public void StopAudio()
        {
            _isBeingDriven = false;
            _hornActive = false;
            if (_audioSource != null && _audioSource.isPlaying)
                _audioSource.Stop();
        }

        public void SetAudioState(float rpm, bool horn)
        {
            _engineRpm = rpm;
            _hornActive = horn;
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (!_isBeingDriven) return;

            double engineFreq = _engineRpm / 60.0 * 2.8; // Harmonic engine frequency
            double hornFreq = 440.0;                     // Concert A horn tone

            double engineIncrement = engineFreq * 2.0 * Math.PI / _sampleRate;
            double hornIncrement = hornFreq * 2.0 * Math.PI / _sampleRate;

            for (int i = 0; i < data.Length; i += channels)
            {
                _phaseEngine += engineIncrement;
                if (_phaseEngine > 2.0 * Math.PI) _phaseEngine -= 2.0 * Math.PI;

                // Rich engine wave (sine + triangle harmonics)
                float engineSample = (float)(Math.Sin(_phaseEngine) * 0.16 + Math.Sin(_phaseEngine * 2.0) * 0.08);

                float hornSample = 0f;
                if (_hornActive)
                {
                    _phaseHorn += hornIncrement;
                    if (_phaseHorn > 2.0 * Math.PI) _phaseHorn -= 2.0 * Math.PI;
                    hornSample = (float)(Math.Sin(_phaseHorn) * 0.28 + Math.Sin(_phaseHorn * 1.25) * 0.22);
                }

                float finalSample = engineSample + hornSample;
                for (int c = 0; c < channels; c++)
                {
                    data[i + c] = finalSample;
                }
            }
        }
    }
}
