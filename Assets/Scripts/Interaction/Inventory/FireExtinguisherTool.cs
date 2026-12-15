using System.Collections.Generic;
using UnityEngine;
using FicctModulo236.Destruction;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Portable fire extinguisher tool implementation:
    /// equips 3D model in 1st/3rd person, discharges expanding white CO2/foam particles + continuous audio,
    /// consumes persistent inventory charge even in empty air, and progressively extinguishes InteractiveFireHazard.
    /// </summary>
    public sealed class FireExtinguisherTool : MonoBehaviour, IEquippedTool
    {
        [Header("Extinguisher Tuning")]
        [SerializeField] private float maxRange = 8.5f;
        [SerializeField] private float sprayRadius = 0.85f;
        [SerializeField] private float extinguishRatePerSecond = 0.45f;
        [SerializeField] private float chargeDrainPerSecond = 0.08f;
        [SerializeField] private bool infiniteCharge = true;

        private PlayerInventory _inventory;
        private Transform _fpAnchor;
        private Transform _tpAnchor;
        private GameObject _visualRoot;
        private Transform _nozzleTip;
        private ParticleSystem _sprayPs;
        private ParticleSystem _puffPs;
        private AudioSource _audioSource;
        private AudioClip _hissClip;
        private Material _sprayMat;

        private bool _isEquipped;
        private bool _isSpraying;
        private bool _wasEmptyNotified;

        public string ItemId => "extintor";
        public bool IsSpraying => _isSpraying;

        public void OnEquip(PlayerInventory inventory, Transform fpAnchor, Transform tpAnchor)
        {
            _inventory = inventory;
            _fpAnchor = fpAnchor;
            _tpAnchor = tpAnchor;
            _isEquipped = true;
            _wasEmptyNotified = false;
            EnsureVisualAndFx();
            if (_visualRoot != null) _visualRoot.SetActive(true);
        }

        public void OnUnequip()
        {
            _isEquipped = false;
            StopSpray(emitStopPuff: false);
            if (_visualRoot != null) _visualRoot.SetActive(false);
        }

        public void TickTool(bool useHeld, Ray aimRay, bool isThirdPerson, bool isHidden)
        {
            if (!_isEquipped) return;
            EnsureVisualAndFx();

            if (_visualRoot != null)
            {
                _visualRoot.SetActive(!isHidden);
                Transform targetAnchor = isThirdPerson ? _tpAnchor : _fpAnchor;
                if (targetAnchor != null && _visualRoot.transform.parent != targetAnchor)
                {
                    _visualRoot.transform.SetParent(targetAnchor, false);
                    _visualRoot.transform.localPosition = Vector3.zero;
                    _visualRoot.transform.localRotation = Quaternion.identity;
                    _visualRoot.transform.localScale = Vector3.one * (isThirdPerson ? 0.92f : 0.72f);
                }
            }

            if (isHidden)
            {
                StopSpray(emitStopPuff: false);
                return;
            }

            float charge = _inventory != null ? _inventory.GetItemCharge(ItemId) : 1f;
            if (infiniteCharge)
            {
                if (_inventory != null && charge < 0.999f)
                    _inventory.SetItemCharge(ItemId, 1f);
                charge = 1f;
            }

            if (useHeld && (infiniteCharge || charge > 0.001f))
            {
                _wasEmptyNotified = false;
                if (!_isSpraying)
                    StartSpray();

                // Align spray direction toward aim ray
                if (_sprayPs != null)
                {
                    Vector3 aimTarget = aimRay.origin + aimRay.direction * maxRange;
                    if (Physics.Raycast(aimRay, out RaycastHit aimHit, maxRange, ~0, QueryTriggerInteraction.Ignore))
                        aimTarget = aimHit.point;
                    Vector3 dir = (aimTarget - _sprayPs.transform.position).normalized;
                    if (dir.sqrMagnitude > 0.01f)
                        _sprayPs.transform.rotation = Quaternion.LookRotation(dir);
                }

                if (!infiniteCharge)
                {
                    float nextCharge = Mathf.Max(0f, charge - chargeDrainPerSecond * Time.deltaTime);
                    _inventory?.SetItemCharge(ItemId, nextCharge);
                    if (nextCharge <= 0.001f)
                    {
                        StopSpray(emitStopPuff: true);
                        _inventory?.Notify("Extintor agotado (0%)", true);
                        return;
                    }
                }

                ApplyExtinguishAlongAim(aimRay, Time.deltaTime);
            }
            else
            {
                if (_isSpraying)
                    StopSpray(emitStopPuff: true);

                if (!infiniteCharge && useHeld && charge <= 0.001f && !_wasEmptyNotified)
                {
                    _wasEmptyNotified = true;
                    _inventory?.Notify("El extintor está vacío.", true);
                }
            }
        }

        private void ApplyExtinguishAlongAim(Ray aimRay, float dt)
        {
            float effectiveDist = maxRange;
            if (Physics.Raycast(aimRay, out RaycastHit wallHit, maxRange, ~0, QueryTriggerInteraction.Ignore))
            {
                if (wallHit.collider != null && !wallHit.collider.transform.IsChildOf(transform))
                    effectiveDist = Mathf.Min(maxRange, wallHit.distance + 0.6f);
            }

            RaycastHit[] hits = Physics.SphereCastAll(aimRay, sprayRadius, effectiveDist, ~0, QueryTriggerInteraction.Collide);
            var hitFires = new HashSet<InteractiveFireHazard>();
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;
                var fire = col.GetComponentInParent<InteractiveFireHazard>();
                if (fire != null && fire.IsBurning && hitFires.Add(fire))
                {
                    fire.ApplyExtinguish(extinguishRatePerSecond * dt);
                }
            }
        }

        private void StartSpray()
        {
            _isSpraying = true;
            if (_sprayPs != null && !_sprayPs.isPlaying) _sprayPs.Play();
            if (_puffPs != null) _puffPs.Emit(12);
            if (_audioSource != null && !_audioSource.isPlaying) _audioSource.Play();
        }

        private void StopSpray(bool emitStopPuff)
        {
            bool wasSpraying = _isSpraying;
            _isSpraying = false;
            if (_sprayPs != null && _sprayPs.isPlaying)
                _sprayPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (wasSpraying && emitStopPuff && _puffPs != null)
                _puffPs.Emit(8);
            if (_audioSource != null && _audioSource.isPlaying)
                _audioSource.Stop();
        }

        private void EnsureVisualAndFx()
        {
            if (_visualRoot != null) return;

            _visualRoot = FireExtinguisherVisual.CreateModel(_fpAnchor, "Equipped_FireExtinguisher", out _nozzleTip, false);
            _visualRoot.transform.localScale = Vector3.one * 0.72f;

            var catalog = PyroEffectsCatalog.LoadDefault();
            Texture2D cloudTex = (catalog != null && catalog.smokeCloudTexture != null)
                ? catalog.smokeCloudTexture
                : DestructionVfxController.CreateSoftCloudTextureFallback();

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            _sprayMat = new Material(shader) { name = "Extinguisher_WhiteSmokeMat" };
            DestructionVfxController.ConfigureParticleMaterial(
                _sprayMat, cloudTex, additive: false, new Color(0.96f, 0.98f, 1f, 0.72f));

            Transform tip = _nozzleTip != null ? _nozzleTip : _visualRoot.transform;

            // Main continuous white smoke cloud
            var sprayGo = new GameObject("ExtinguisherSpray");
            sprayGo.transform.SetParent(tip, false);
            _sprayPs = sprayGo.AddComponent<ParticleSystem>();
            var main = _sprayPs.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.90f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(9.5f, 13.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.04f;
            main.maxParticles = 180;

            var em = _sprayPs.emission;
            em.rateOverTime = 95f;

            var shape = _sprayPs.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 15f;
            shape.radius = 0.05f;

            var sizeOverLife = _sprayPs.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.45f, 2.1f), new Keyframe(1f, 3.4f)));

            var rotOverLife = _sprayPs.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);

            var colOverLife = _sprayPs.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.92f, 0.95f, 0.99f), 1f) },
                new[] { new GradientAlphaKey(0.82f, 0f), new GradientAlphaKey(0.45f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var psCol = _sprayPs.collision;
            psCol.enabled = true;
            psCol.type = ParticleSystemCollisionType.World;
            psCol.dampen = 0.6f;

            var rend = sprayGo.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = _sprayMat;

            // Start/stop puff
            var puffGo = new GameObject("ExtinguisherPuff");
            puffGo.transform.SetParent(tip, false);
            _puffPs = puffGo.AddComponent<ParticleSystem>();
            var pMain = _puffPs.main;
            pMain.loop = false;
            pMain.playOnAwake = false;
            pMain.startLifetime = 0.42f;
            pMain.startSpeed = 3.2f;
            pMain.startSize = 0.44f;
            pMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var pSize = _puffPs.sizeOverLifetime;
            pSize.enabled = true;
            pSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.6f), new Keyframe(1f, 2.2f)));
            var pEm = _puffPs.emission;
            pEm.rateOverTime = 0f;
            puffGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = _sprayMat;

            // Pressurized hiss loop
            _hissClip = BuildHissClip();
            _audioSource = _visualRoot.AddComponent<AudioSource>();
            _audioSource.clip = _hissClip;
            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0.25f;
            _audioSource.volume = 0.36f;
        }

        private static AudioClip BuildHissClip()
        {
            int sr = 22050;
            int samples = sr * 2;
            float[] data = new float[samples];
            var rng = new System.Random(1337);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.42f);
                data[i] = (white - lp * 0.65f) * 0.42f;
            }
            var clip = AudioClip.Create("ExtinguisherHiss", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
