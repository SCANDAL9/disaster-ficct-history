using System;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    public enum DamageType
    {
        Generic,
        Debris,
        Explosion,
        Fire,
        Creature
    }

    public readonly struct DamageEventInfo
    {
        public readonly float Amount;
        public readonly DamageType Type;
        public readonly Vector3 SourcePosition;
        public readonly string SourceLabel;

        public DamageEventInfo(float amount, DamageType type, Vector3 sourcePosition, string sourceLabel)
        {
            Amount = amount;
            Type = type;
            SourcePosition = sourcePosition;
            SourceLabel = sourceLabel;
        }
    }

    /// <summary>
    /// Reusable damage contract for the player or future world entities.
    /// </summary>
    public interface IDamageable
    {
        bool IsDead { get; }
        bool TakeDamage(float amount, DamageType type, Vector3 sourcePosition, string sourceLabel = null);
    }

    /// <summary>
    /// General, reusable player health system (default 100 HP) decoupled from destruction logic.
    /// Supports configurable max health, healing, death state, reset, and procedural impact audio.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        [Header("Health Settings")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float criticalThreshold = 0.25f;

        private float _currentHealth;
        private bool _isDead;
        private string _lastDamageCause = "Impacto fatal";
        private AudioSource _audioSource;
        private AudioClip _hurtClip;
        private AudioClip _fireTickClip;
        private float _lastFeedbackSoundTime = -10f;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => _currentHealth;
        public float NormalizedHealth => maxHealth > 0f ? Mathf.Clamp01(_currentHealth / maxHealth) : 0f;
        public bool IsDead => _isDead;
        public bool IsCritical => !_isDead && NormalizedHealth <= criticalThreshold;
        public string LastDamageCause => _lastDamageCause;

        public event Action<float, float> OnHealthChanged;
        public event Action<DamageEventInfo> OnDamaged;
        public event Action OnDied;
        public event Action OnRevived;

        private void Awake()
        {
            maxHealth = Mathf.Max(1f, maxHealth);
            _currentHealth = maxHealth;
            _isDead = false;
            EnsureAudio();
        }

        public void ConfigureMaxHealth(float newMaxHealth, bool refill = true)
        {
            maxHealth = Mathf.Max(1f, newMaxHealth);
            if (refill)
            {
                _currentHealth = maxHealth;
                _isDead = false;
            }
            else
            {
                _currentHealth = Mathf.Min(_currentHealth, maxHealth);
            }
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        public bool TakeDamage(float amount, DamageType type, Vector3 sourcePosition, string sourceLabel = null)
        {
            if (_isDead || amount <= 0.001f) return false;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            _lastDamageCause = !string.IsNullOrEmpty(sourceLabel) ? sourceLabel : type switch
            {
                DamageType.Debris => "Impacto de escombro",
                DamageType.Explosion => "Onda expansiva",
                DamageType.Fire => "Quemaduras por incendio",
                DamageType.Creature => "Ataque de criatura",
                _ => "Herida grave"
            };

            PlayHurtFeedback(type, amount);
            if (type == DamageType.Fire)
                FicctModulo236.Destruction.BodyBurnVfx.TriggerOn(transform, true, 3.2f);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            OnDamaged?.Invoke(new DamageEventInfo(amount, type, sourcePosition, _lastDamageCause));

            if (_currentHealth <= 0f && !_isDead)
            {
                _isDead = true;
                FicctModulo236.Destruction.BodyBurnVfx.ExtinguishOn(transform);
                OnDied?.Invoke();
            }

            return true;
        }

        public float Heal(float amount)
        {
            if (_isDead || amount <= 0f) return 0f;
            float prev = _currentHealth;
            _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
            float healed = _currentHealth - prev;
            if (healed > 0f)
                OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            return healed;
        }

        public void ResetHealth()
        {
            bool wasDead = _isDead;
            _isDead = false;
            _currentHealth = maxHealth;
            _lastDamageCause = string.Empty;
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            if (wasDead)
                OnRevived?.Invoke();
        }

        private void EnsureAudio()
        {
            if (_audioSource != null) return;
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
            }
            _hurtClip = BuildThudClip(180f, 55f, 0.16f);
            _fireTickClip = BuildNoiseClip(0.12f);
        }

        private void PlayHurtFeedback(DamageType type, float amount)
        {
            if (_audioSource == null) EnsureAudio();
            if (_audioSource == null) return;

            float minGap = type == DamageType.Fire ? 0.55f : 0.18f;
            if (Time.unscaledTime - _lastFeedbackSoundTime < minGap) return;
            _lastFeedbackSoundTime = Time.unscaledTime;

            var clip = type == DamageType.Fire ? _fireTickClip : _hurtClip;
            if (clip != null)
            {
                float vol = Mathf.Clamp(0.28f + amount * 0.015f, 0.25f, 0.78f);
                _audioSource.PlayOneShot(clip, vol);
            }
        }

        private static AudioClip BuildThudClip(float startFreq, float endFreq, float duration)
        {
            int sr = 22050;
            int samples = Mathf.Max(256, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / sr;
                float env = Mathf.Pow(1f - t, 1.8f);
                data[i] = Mathf.Sin(phase) * env * 0.75f;
            }
            var clip = AudioClip.Create("PlayerHurtThud", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildNoiseClip(float duration)
        {
            int sr = 22050;
            int samples = Mathf.Max(256, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            var rng = new System.Random(42);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = ((float)rng.NextDouble() * 2f - 1f) * env * 0.35f;
            }
            var clip = AudioClip.Create("PlayerFireSinge", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
