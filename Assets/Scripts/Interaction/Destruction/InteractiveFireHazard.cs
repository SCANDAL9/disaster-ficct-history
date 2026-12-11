using UnityEngine;
using FicctModulo236.Interaction;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Reusable interactive fire hazard with variable intensity (0..1).
    /// Scales flame particles, light, audio crackling, and progressive player damage.
    /// Leaves residual smoke briefly after being extinguished.
    /// </summary>
    public sealed class InteractiveFireHazard : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<InteractiveFireHazard> ActiveHazards =
            new System.Collections.Generic.List<InteractiveFireHazard>();

        [Header("Fire Tuning")]
        [SerializeField] private float damageRadius = 3.2f;
        [SerializeField] private float damagePerSecond = 14f;
        [SerializeField] private float residualSmokeDuration = 6.0f;

        private ParticleSystem _flamePs;
        private ParticleSystem _smokePs;
        private Light _fireLight;
        private AudioSource _fireAudio;
        private SphereCollider _extinguishCollider;

        private float _intensity = 1f;
        private float _baseLightIntensity = 4.5f;
        private float _baseFlameRate = 18f;
        private float _baseFlameSize = 1.55f;
        private float _baseSmokeRate = 9f;

        private float _damageTickTimer;
        private float _postExtinguishSmokeTimer;
        private bool _smokePostActive;

        public float Intensity => _intensity;
        public bool IsBurning => _intensity > 0.02f;

        private void OnEnable()
        {
            if (!ActiveHazards.Contains(this))
                ActiveHazards.Add(this);
        }

        private void OnDisable()
        {
            ActiveHazards.Remove(this);
        }

        public void Initialize(
            ParticleSystem flamePs,
            ParticleSystem smokePs,
            Light fireLight,
            AudioSource fireAudio,
            float initialIntensity = 1f)
        {
            _flamePs = flamePs;
            _smokePs = smokePs;
            _fireLight = fireLight;
            _fireAudio = fireAudio;

            if (_fireLight != null) _baseLightIntensity = _fireLight.intensity;
            if (_flamePs != null)
            {
                _baseFlameRate = _flamePs.emission.rateOverTime.constant;
                _baseFlameSize = _flamePs.main.startSize.constantMax;
            }
            if (_smokePs != null)
                _baseSmokeRate = _smokePs.emission.rateOverTime.constant;

            _extinguishCollider = GetComponent<SphereCollider>();
            if (_extinguishCollider == null)
            {
                _extinguishCollider = gameObject.AddComponent<SphereCollider>();
                _extinguishCollider.isTrigger = true;
                _extinguishCollider.radius = 1.65f;
                _extinguishCollider.center = Vector3.up * 0.85f;
            }

            Ignite(initialIntensity);
        }

        public void Ignite(float intensity = 1f)
        {
            _intensity = Mathf.Clamp01(intensity);
            _smokePostActive = false;
            _postExtinguishSmokeTimer = 0f;
            _damageTickTimer = 0f;
            if (!ActiveHazards.Contains(this)) ActiveHazards.Add(this);
            if (_extinguishCollider != null) _extinguishCollider.enabled = true;
            SyncVisualsAndAudio();
        }

        public bool ApplyExtinguish(float amount)
        {
            if (!IsBurning || amount <= 0f) return false;

            _intensity = Mathf.Max(0f, _intensity - amount);
            if (_intensity <= 0.02f)
            {
                _intensity = 0f;
                EnterExtinguishedState();
                return true;
            }

            SyncVisualsAndAudio();
            return true;
        }

        public void ExtinguishImmediately()
        {
            _intensity = 0f;
            EnterExtinguishedState();
        }

        public void ResetFire()
        {
            Ignite(1f);
        }

        private void EnterExtinguishedState()
        {
            _smokePostActive = true;
            _postExtinguishSmokeTimer = residualSmokeDuration;
            ActiveHazards.Remove(this);
            if (_extinguishCollider != null) _extinguishCollider.enabled = false;
            SyncVisualsAndAudio();
        }

        private void Update()
        {
            if (IsBurning)
            {
                UpdateBurnDamage();
                if (_fireLight != null)
                {
                    float flicker = 0.86f + 0.24f * Mathf.PerlinNoise(Time.time * 7.5f, transform.position.x);
                    _fireLight.intensity = _baseLightIntensity * _intensity * flicker;
                }
            }
            else if (_smokePostActive)
            {
                _postExtinguishSmokeTimer -= Time.deltaTime;
                if (_postExtinguishSmokeTimer <= 0f)
                {
                    _smokePostActive = false;
                    if (_smokePs != null)
                        _smokePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }

        private void UpdateBurnDamage()
        {
            _damageTickTimer += Time.deltaTime;
            if (_damageTickTimer < 0.25f) return;

            float dt = _damageTickTimer;
            _damageTickTimer = 0f;

            var hitSet = new System.Collections.Generic.HashSet<IDamageable>();
            Collider[] cols = Physics.OverlapSphere(transform.position, damageRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] == null) continue;
                var dmgTarget = cols[i].GetComponentInParent<IDamageable>();
                if (dmgTarget == null || dmgTarget.IsDead || !hitSet.Add(dmgTarget)) continue;

                var mb = dmgTarget as MonoBehaviour;
                if (mb == null) continue;
                var fpc = mb.GetComponent<FirstPersonController>();
                if (fpc != null && fpc.IsInVehicle) continue;

                float dist = Vector3.Distance(mb.transform.position + Vector3.up * 0.8f, transform.position);
                if (dist > damageRadius) continue;

                float proximity = Mathf.Clamp01(1f - (dist / damageRadius) * 0.45f);
                float dmg = damagePerSecond * _intensity * proximity * dt;
                if (dmg >= 0.4f)
                    dmgTarget.TakeDamage(dmg, DamageType.Fire, transform.position, "Fuego del edificio");
            }
        }

        private void SyncVisualsAndAudio()
        {
            if (_flamePs != null)
            {
                var em = _flamePs.emission;
                em.rateOverTime = _baseFlameRate * _intensity;
                var main = _flamePs.main;
                main.startSize = new ParticleSystem.MinMaxCurve(_baseFlameSize * 0.6f * _intensity, _baseFlameSize * 1.15f * _intensity);

                if (IsBurning && !_flamePs.isPlaying) _flamePs.Play();
                else if (!IsBurning && _flamePs.isPlaying) _flamePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (_smokePs != null)
            {
                var em = _smokePs.emission;
                em.rateOverTime = IsBurning ? _baseSmokeRate * Mathf.Lerp(0.45f, 1f, _intensity) : (_smokePostActive ? _baseSmokeRate * 0.45f : 0f);
                if ((IsBurning || _smokePostActive) && !_smokePs.isPlaying) _smokePs.Play();
            }

            if (_fireLight != null)
            {
                _fireLight.enabled = IsBurning;
                _fireLight.intensity = _baseLightIntensity * _intensity;
            }

            if (_fireAudio != null)
            {
                _fireAudio.volume = 0.28f * _intensity;
                if (IsBurning && !_fireAudio.isPlaying) _fireAudio.Play();
                else if (!IsBurning && _fireAudio.isPlaying) _fireAudio.Stop();
            }
        }
    }
}
