using System.Collections.Generic;
using UnityEngine;
using FicctModulo236.Destruction;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Portable Flamethrower equipped tool built on PyroParticles Flamethrower_URP.
    /// Fires continuously while Left Mouse Button is held, ignites/rekindles InteractiveFireHazard,
    /// and applies progressive fire damage to IDamageable entities within range.
    /// </summary>
    public sealed class FlamethrowerTool : MonoBehaviour, IEquippedTool
    {
        [SerializeField] private float range = 8.0f;
        [SerializeField] private float coneRadius = 1.15f;
        [SerializeField] private float damagePerSecond = 26f;

        private Transform _fpAnchor;
        private Transform _tpAnchor;
        private GameObject _visualRoot;
        private Transform _nozzleTip;
        private GameObject _flameStreamInstance;
        private ParticleSystem[] _flameParticles = System.Array.Empty<ParticleSystem>();
        private AudioSource _audioSource;
        private Light _muzzleLight;

        private bool _isEquipped;
        private bool _isFiring;
        private float _damageTickTimer;
        private float _igniteCooldown;

        public string ItemId => "lanzallamas";
        public bool IsFiring => _isFiring;

        public void OnEquip(PlayerInventory inventory, Transform fpAnchor, Transform tpAnchor)
        {
            _fpAnchor = fpAnchor;
            _tpAnchor = tpAnchor;
            _isEquipped = true;
            EnsureVisualAndFx();
            if (_visualRoot != null) _visualRoot.SetActive(true);
        }

        public void OnUnequip()
        {
            _isEquipped = false;
            StopFlame();
            if (_visualRoot != null) _visualRoot.SetActive(false);
        }

        public void TickTool(bool useHeld, Ray aimRay, bool isThirdPerson, bool isHidden)
        {
            if (!_isEquipped) return;
            EnsureVisualAndFx();

            if (_visualRoot != null)
            {
                _visualRoot.SetActive(!isHidden);
                Transform anchor = isThirdPerson ? _tpAnchor : _fpAnchor;
                if (anchor != null && _visualRoot.transform.parent != anchor)
                {
                    _visualRoot.transform.SetParent(anchor, false);
                    _visualRoot.transform.localPosition = new Vector3(0.02f, -0.02f, 0.08f);
                    _visualRoot.transform.localRotation = Quaternion.identity;
                    _visualRoot.transform.localScale = Vector3.one * (isThirdPerson ? 0.95f : 0.78f);
                }
            }

            if (isHidden || !useHeld)
            {
                StopFlame();
                return;
            }

            if (!_isFiring)
                StartFlame();

            if (_flameStreamInstance != null && aimRay.direction.sqrMagnitude > 0.01f)
            {
                Vector3 targetPt = aimRay.origin + aimRay.direction * range;
                if (Physics.Raycast(aimRay, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
                    targetPt = hit.point;
                Vector3 dir = (targetPt - _flameStreamInstance.transform.position).normalized;
                if (dir.sqrMagnitude > 0.01f)
                    _flameStreamInstance.transform.rotation = Quaternion.LookRotation(dir);
            }

            ApplyFlameEffects(aimRay);
        }

        private void ApplyFlameEffects(Ray aimRay)
        {
            float frameDt = Time.deltaTime > 0f ? Time.deltaTime : 0.02f;
            _igniteCooldown = Mathf.Max(0f, _igniteCooldown - frameDt);
            _damageTickTimer += frameDt;
            if (_damageTickTimer < 0.2f) return;

            float dt = _damageTickTimer;
            _damageTickTimer = 0f;

            float effectiveRange = range;
            bool hitSurface = false;
            RaycastHit surfaceHit = default;
            if (Physics.Raycast(aimRay, out RaycastHit wallHit, range, ~0, QueryTriggerInteraction.Ignore))
            {
                if (wallHit.collider != null && !wallHit.collider.transform.IsChildOf(transform))
                {
                    effectiveRange = Mathf.Min(range, wallHit.distance + 0.4f);
                    hitSurface = true;
                    surfaceHit = wallHit;
                }
            }

            if (hitSurface && _igniteCooldown <= 0f)
            {
                InteractiveFireHazard nearbyFire = null;
                var active = InteractiveFireHazard.ActiveHazards;
                for (int i = 0; i < active.Count; i++)
                {
                    var h = active[i];
                    if (h != null && h.IsBurning && Vector3.Distance(h.transform.position, surfaceHit.point) < 2.1f)
                    {
                        nearbyFire = h;
                        break;
                    }
                }

                if (nearbyFire != null)
                {
                    nearbyFire.FeedFire(0.28f);
                    _igniteCooldown = 0.25f;
                }
                else if (active.Count < 28)
                {
                    Vector3 spawnPos = surfaceHit.point + surfaceHit.normal * 0.04f;
                    InteractiveFireHazard.SpawnManagedFire(
                        spawnPos, null, scale: 2.0f, allowSpread: true, interval: 11f, radius: 3.4f, generation: 0, maxGeneration: 2);
                    _igniteCooldown = 0.45f;
                }
            }

            RaycastHit[] hits = Physics.SphereCastAll(aimRay, coneRadius, effectiveRange, ~0, QueryTriggerInteraction.Collide);
            var hitDamageables = new HashSet<IDamageable>();
            var hitFires = new HashSet<InteractiveFireHazard>();

            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;

                var fire = col.GetComponentInParent<InteractiveFireHazard>();
                if (fire != null && hitFires.Add(fire))
                    fire.FeedFire(0.22f);

                var dmg = col.GetComponentInParent<IDamageable>();
                if (dmg == null || dmg.IsDead || !hitDamageables.Add(dmg)) continue;
                var mb = dmg as MonoBehaviour;
                if (mb != null && mb.transform.IsChildOf(transform)) continue;

                dmg.TakeDamage(damagePerSecond * dt, DamageType.Fire, aimRay.origin, "Lanzallamas");
            }
        }

        private void StartFlame()
        {
            _isFiring = true;
            for (int i = 0; i < _flameParticles.Length; i++)
            {
                if (_flameParticles[i] != null && !_flameParticles[i].isPlaying)
                    _flameParticles[i].Play();
            }
            if (_muzzleLight != null) _muzzleLight.enabled = true;
            if (_audioSource != null && !_audioSource.isPlaying) _audioSource.Play();
        }

        private void StopFlame()
        {
            _isFiring = false;
            for (int i = 0; i < _flameParticles.Length; i++)
            {
                if (_flameParticles[i] != null && _flameParticles[i].isPlaying)
                    _flameParticles[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (_muzzleLight != null) _muzzleLight.enabled = false;
            if (_audioSource != null && _audioSource.isPlaying) _audioSource.Stop();
        }

        private void EnsureVisualAndFx()
        {
            if (_visualRoot != null) return;

            _visualRoot = WeaponVisualBuilder.CreateFlamethrowerVisual(_fpAnchor, "Equipped_Flamethrower", out _nozzleTip, false);
            Transform tip = _nozzleTip != null ? _nozzleTip : _visualRoot.transform;

            var catalog = PyroEffectsCatalog.LoadDefault();
            if (catalog != null && catalog.flamethrowerPrefab != null)
            {
                _flameStreamInstance = Instantiate(catalog.flamethrowerPrefab, tip, false);
                _flameStreamInstance.transform.localPosition = Vector3.zero;
                _flameStreamInstance.transform.localScale = Vector3.one * 0.65f;
                _flameParticles = _flameStreamInstance.GetComponentsInChildren<ParticleSystem>(true);
                foreach (var ps in _flameParticles)
                {
                    var m = ps.main;
                    m.playOnAwake = false;
                    m.loop = true;
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                _audioSource = _flameStreamInstance.GetComponentInChildren<AudioSource>(true);
            }
            else
            {
                var streamGo = new GameObject("FallbackFlamethrower");
                streamGo.transform.SetParent(tip, false);
                var ps = streamGo.AddComponent<ParticleSystem>();
                var m = ps.main;
                m.loop = true;
                m.playOnAwake = false;
                m.startLifetime = 0.55f;
                m.startSpeed = 12f;
                m.startSize = 0.6f;
                m.startColor = new Color(1f, 0.55f, 0.1f, 0.85f);
                var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                var mat = new Material(sh);
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 2f);
                streamGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
                _flameStreamInstance = streamGo;
                _flameParticles = new[] { ps };
            }

            if (_audioSource != null)
            {
                _audioSource.loop = true;
                _audioSource.playOnAwake = false;
                _audioSource.volume = 0.45f;
            }

            var lightGo = new GameObject("FlamethrowerGlow");
            lightGo.transform.SetParent(tip, false);
            _muzzleLight = lightGo.AddComponent<Light>();
            _muzzleLight.type = LightType.Point;
            _muzzleLight.color = new Color(1f, 0.55f, 0.15f);
            _muzzleLight.intensity = 4.0f;
            _muzzleLight.range = 11f;
            _muzzleLight.enabled = false;
        }
    }
}
