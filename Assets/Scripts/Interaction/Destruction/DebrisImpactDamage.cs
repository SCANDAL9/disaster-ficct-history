using UnityEngine;
using FicctModulo236.Interaction;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Attached to dynamic physics debris chunks. Deals velocity- and mass-scaled impact damage
    /// to the player while moving fast, prevents continuous/duplicate damage from resting debris,
    /// and triggers optional impact dust + thud audio on heavy world bounces.
    /// </summary>
    public sealed class DebrisImpactDamage : MonoBehaviour
    {
        private Rigidbody _rb;
        private DestructionVfxController _vfx;
        private DestructionAudioSynthesizer _audio;

        private float _lastPlayerHitTime = -10f;
        private float _lastWorldFxTime = -10f;
        private int _worldFxCount;
        private bool _disabled;

        private const float MinPlayerImpactSpeed = 3.6f;
        private const float PlayerHitCooldown = 1.0f;
        private const float MinWorldFxSpeed = 4.8f;

        public void Initialize(Rigidbody rb, DestructionVfxController vfx, DestructionAudioSynthesizer audio)
        {
            _rb = rb;
            _vfx = vfx;
            _audio = audio;
        }

        public void DisableHazard()
        {
            _disabled = true;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_disabled || _rb == null || _rb.isKinematic) return;

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < MinPlayerImpactSpeed) return;

            var damageable = collision.gameObject.GetComponentInParent<IDamageable>();
            if (damageable != null && !damageable.IsDead)
            {
                if (Time.time - _lastPlayerHitTime < PlayerHitCooldown) return;
                _lastPlayerHitTime = Time.time;

                float massFactor = Mathf.Clamp(_rb.mass / 35f, 0.55f, 2.2f);
                float speedFactor = Mathf.Clamp((impactSpeed - MinPlayerImpactSpeed) / 11f, 0.25f, 1.5f);
                float damage = Mathf.Clamp(12f * massFactor * speedFactor, 6f, 44f);

                Vector3 hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
                damageable.TakeDamage(damage, DamageType.Debris, hitPoint, "Impacto de escombro");
                return;
            }

            if (_worldFxCount < 2 && impactSpeed >= MinWorldFxSpeed && Time.time - _lastWorldFxTime > 0.45f)
            {
                _lastWorldFxTime = Time.time;
                _worldFxCount++;
                Vector3 hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
                if (_vfx != null)
                    _vfx.SpawnDebrisImpactDust(hitPoint, Mathf.Clamp(_rb.mass / 60f, 0.6f, 1.4f));
                if (_audio != null)
                    _audio.PlayDebrisImpact(hitPoint, _rb.mass, impactSpeed);
            }
        }
    }
}
