using System;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Shared NPC health component implementing IDamageable.
    /// Receives damage from fire, explosions, physical debris, and creature attacks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NpcHealth : MonoBehaviour, IDamageable
    {
        public static readonly List<NpcHealth> ActiveNpcs = new List<NpcHealth>();

        [SerializeField] private float maxHealth = 100f;

        private float _currentHealth;
        private bool _isDead;
        private NpcAnimationBridge _anim;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => _currentHealth;
        public bool IsDead => _isDead;

        public event Action<float, float> OnHealthChanged;
        public event Action<DamageEventInfo> OnDamaged;
        public event Action OnDied;
        public event Action OnRevived;

        private void OnEnable()
        {
            if (!ActiveNpcs.Contains(this))
                ActiveNpcs.Add(this);
        }

        private void OnDisable()
        {
            ActiveNpcs.Remove(this);
        }

        private void Awake()
        {
            _anim = GetComponent<NpcAnimationBridge>();
            _currentHealth = Mathf.Max(1f, maxHealth);
            _isDead = false;
        }

        public void Configure(float hp)
        {
            maxHealth = Mathf.Max(1f, hp);
            _currentHealth = maxHealth;
            _isDead = false;
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        public bool TakeDamage(float amount, DamageType type, Vector3 sourcePosition, string sourceLabel = null)
        {
            if (_isDead || amount <= 0.001f) return false;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            if (type == DamageType.Fire)
                FicctModulo236.Destruction.BodyBurnVfx.TriggerOn(transform, false, 3.2f);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            OnDamaged?.Invoke(new DamageEventInfo(amount, type, sourcePosition, sourceLabel ?? "Daño"));

            if (_currentHealth <= 0f && !_isDead)
            {
                _isDead = true;
                FicctModulo236.Destruction.BodyBurnVfx.ExtinguishOn(transform);
                if (_anim != null) _anim.SetDead(true);
                OnDied?.Invoke();
            }
            return true;
        }

        public void ResetNpc()
        {
            bool wasDead = _isDead;
            _isDead = false;
            _currentHealth = Mathf.Max(1f, maxHealth);
            if (_anim != null) _anim.SetDead(false);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            if (wasDead) OnRevived?.Invoke();
        }
    }
}
