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
        [SerializeField] private float damagePerSecond = 20f;
        [SerializeField] private float residualSmokeDuration = 6.0f;

        [Header("Fire Spread / Expansion")]
        [SerializeField] private bool enableSpread;
        [SerializeField] private float spreadInterval = 9.5f;
        [SerializeField] private float spreadRadius = 3.6f;
        [SerializeField] private int maxSpreadGeneration = 2;
        [SerializeField] private int maxGlobalSpreadFires = 22;

        private int _spreadGeneration;
        private int _childrenSpawned;
        private float _spreadTimer;
        private float _growthMultiplier = 1f;
        private Vector3 _baseLocalScale = Vector3.one;
        public bool IsSpreadChild { get; set; }
        public bool EnableSpread => enableSpread;
        public float GrowthMultiplier => _growthMultiplier;

        private ParticleSystem[] _flameSystems = System.Array.Empty<ParticleSystem>();
        private ParticleSystem[] _smokeSystems = System.Array.Empty<ParticleSystem>();
        private float[] _baseFlameRates = System.Array.Empty<float>();
        private float[] _baseFlameMinSizes = System.Array.Empty<float>();
        private float[] _baseFlameMaxSizes = System.Array.Empty<float>();
        private float[] _baseSmokeRates = System.Array.Empty<float>();
        private Light _fireLight;
        private AudioSource _fireAudio;
        private SphereCollider _extinguishCollider;

        private float _intensity = 1f;
        private float _baseLightIntensity = 4.5f;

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
            InitializeMulti(
                flamePs != null ? new[] { flamePs } : System.Array.Empty<ParticleSystem>(),
                smokePs != null ? new[] { smokePs } : System.Array.Empty<ParticleSystem>(),
                fireLight,
                fireAudio,
                initialIntensity);
        }

        public void InitializeMulti(
            ParticleSystem[] flameSystems,
            ParticleSystem[] smokeSystems,
            Light fireLight,
            AudioSource fireAudio,
            float initialIntensity = 1f)
        {
            _flameSystems = flameSystems ?? System.Array.Empty<ParticleSystem>();
            _smokeSystems = smokeSystems ?? System.Array.Empty<ParticleSystem>();
            _fireLight = fireLight;
            _fireAudio = fireAudio;

            if (_fireLight != null) _baseLightIntensity = Mathf.Max(0.5f, _fireLight.intensity);

            _baseFlameRates = new float[_flameSystems.Length];
            _baseFlameMinSizes = new float[_flameSystems.Length];
            _baseFlameMaxSizes = new float[_flameSystems.Length];
            for (int i = 0; i < _flameSystems.Length; i++)
            {
                var ps = _flameSystems[i];
                if (ps == null) continue;
                _baseFlameRates[i] = Mathf.Max(0.25f, ps.emission.rateOverTimeMultiplier);
                _baseFlameMinSizes[i] = Mathf.Max(0.1f, ps.main.startSizeMultiplier);
                _baseFlameMaxSizes[i] = _baseFlameMinSizes[i];
            }

            _baseSmokeRates = new float[_smokeSystems.Length];
            for (int i = 0; i < _smokeSystems.Length; i++)
            {
                var ps = _smokeSystems[i];
                if (ps == null) continue;
                _baseSmokeRates[i] = Mathf.Max(0.25f, ps.emission.rateOverTimeMultiplier);
            }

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

        public void ConfigureSpread(bool allowSpread, float interval = 9.5f, float radius = 3.6f, int generation = 0, int maxGeneration = 2)
        {
            enableSpread = allowSpread;
            spreadInterval = Mathf.Max(2.0f, interval);
            spreadRadius = Mathf.Clamp(radius, 1.8f, 6.0f);
            _spreadGeneration = Mathf.Max(0, generation);
            maxSpreadGeneration = Mathf.Max(0, maxGeneration);
            _spreadTimer = 0f;
            _childrenSpawned = 0;
        }

        public void ResetFire()
        {
            _spreadTimer = 0f;
            _childrenSpawned = 0;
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
                UpdateFireSpread();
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
                    for (int i = 0; i < _smokeSystems.Length; i++)
                    {
                        if (_smokeSystems[i] != null)
                            _smokeSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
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
            Collider[] cols = Physics.OverlapSphere(transform.position, damageRadius, ~0, QueryTriggerInteraction.Collide);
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

        private void UpdateFireSpread()
        {
            if (!enableSpread || _intensity < 0.45f || _spreadGeneration >= maxSpreadGeneration || _childrenSpawned >= 2)
                return;
            if (ActiveHazards.Count >= maxGlobalSpreadFires)
                return;

            _spreadTimer += Time.deltaTime;
            if (_spreadTimer < spreadInterval) return;
            _spreadTimer = 0f;

            TrySpawnSpreadChild();
        }

        public InteractiveFireHazard TrySpawnSpreadChild()
        {
            if (ActiveHazards.Count >= maxGlobalSpreadFires) return null;

            for (int attempt = 0; attempt < 6; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(2.2f, spreadRadius);
                Vector3 candidate = transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);

                if (UnityEngine.AI.NavMesh.SamplePosition(candidate, out UnityEngine.AI.NavMeshHit navHit, 1.5f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    if (Mathf.Abs(navHit.position.y - transform.position.y) > 0.75f) continue;

                    bool tooClose = false;
                    for (int i = 0; i < ActiveHazards.Count; i++)
                    {
                        if (ActiveHazards[i] != null && Vector3.Distance(ActiveHazards[i].transform.position, navHit.position) < 2.0f)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;

                    var child = SpawnManagedFire(navHit.position + Vector3.up * 0.05f, transform.parent, 2.0f, true, spreadInterval + 2.5f, spreadRadius, _spreadGeneration + 1, maxSpreadGeneration);
                    if (child != null)
                    {
                        child.IsSpreadChild = true;
                        _childrenSpawned++;
                    }
                    return child;
                }
            }
            return null;
        }

        public static InteractiveFireHazard SpawnManagedFire(
            Vector3 worldPos,
            Transform parent,
            float scale = 2.2f,
            bool allowSpread = true,
            float interval = 9.5f,
            float radius = 3.6f,
            int generation = 0,
            int maxGeneration = 2)
        {
            var catalog = PyroEffectsCatalog.LoadDefault();
            GameObject fireGo;
            ParticleSystem[] flamePs;
            ParticleSystem[] smokePs = System.Array.Empty<ParticleSystem>();

            GameObject firePrefab = catalog != null ? (catalog.campFirePrefab ?? catalog.smallFiresPrefab) : null;
            if (firePrefab != null)
            {
                fireGo = Object.Instantiate(firePrefab, worldPos, Quaternion.identity, parent);
                fireGo.name = $"DrillFire_G{generation}";
                fireGo.transform.localScale = Vector3.one * scale;
                flamePs = fireGo.GetComponentsInChildren<ParticleSystem>(true);
                foreach (var ps in flamePs)
                {
                    var main = ps.main;
                    main.startSizeMultiplier *= 1.65f;
                    var em = ps.emission;
                    em.rateOverTimeMultiplier *= 2.8f;
                }
            }
            else
            {
                fireGo = new GameObject($"DrillFire_G{generation}");
                if (parent != null) fireGo.transform.SetParent(parent, true);
                fireGo.transform.position = worldPos;
                var ps = fireGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startColor = new Color(1f, 0.45f, 0.08f, 0.9f);
                main.startSize = 0.9f;
                main.startLifetime = 0.9f;
                flamePs = new[] { ps };
            }

            var lightGo = new GameObject("FireLight");
            lightGo.transform.SetParent(fireGo.transform, false);
            lightGo.transform.localPosition = Vector3.up * 0.8f;
            var fireLight = lightGo.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.52f, 0.14f);
            fireLight.range = 8.5f;
            fireLight.intensity = 3.2f;

            var audio = fireGo.AddComponent<AudioSource>();
            audio.loop = true;
            audio.spatialBlend = 1f;
            audio.minDistance = 2f;
            audio.maxDistance = 18f;
            if (catalog != null && catalog.fireLoopClips != null && catalog.fireLoopClips.Length > 0)
            {
                audio.clip = catalog.fireLoopClips[0];
                audio.Play();
            }

            // Attach constant rising dark smoke plume so every managed fire smokes until extinguished
            var smokeGo = new GameObject("ConstantFireSmoke");
            smokeGo.transform.SetParent(fireGo.transform, false);
            smokeGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var cSmoke = smokeGo.AddComponent<ParticleSystem>();
            var smMain = cSmoke.main;
            smMain.loop = true;
            smMain.startLifetime = 4.6f;
            smMain.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
            smMain.startSize = new ParticleSystem.MinMaxCurve(2.4f, 3.8f);
            smMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            smMain.gravityModifier = -0.14f;
            smMain.maxParticles = 60;
            var smCol = cSmoke.colorOverLifetime;
            smCol.enabled = true;
            var smGrad = new Gradient();
            smGrad.SetKeys(
                new[] { new GradientColorKey(new Color(0.16f, 0.16f, 0.17f), 0f), new GradientColorKey(new Color(0.08f, 0.08f, 0.09f), 1f) },
                new[] { new GradientAlphaKey(0.60f, 0f), new GradientAlphaKey(0f, 1f) });
            smCol.color = smGrad;
            var smSize = cSmoke.sizeOverLifetime;
            smSize.enabled = true;
            smSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.65f), new Keyframe(1f, 1.85f)));
            var smEm = cSmoke.emission;
            smEm.rateOverTime = 10f;
            var smShape = cSmoke.shape;
            smShape.shapeType = ParticleSystemShapeType.Cone;
            smShape.angle = 20f;
            smShape.radius = 0.6f;
            var smSh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            var smMat = new Material(smSh) { name = "ManagedFire_SmokeMat" };
            Texture2D cloudTex = catalog != null && catalog.smokeCloudTexture != null
                ? catalog.smokeCloudTexture
                : DestructionVfxController.CreateSoftCloudTextureFallback();
            DestructionVfxController.ConfigureParticleMaterial(smMat, cloudTex, additive: false, Color.white);
            smokeGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = smMat;
            cSmoke.Play();
            smokePs = new[] { cSmoke };

            var hazard = fireGo.AddComponent<InteractiveFireHazard>();
            hazard._baseLocalScale = fireGo.transform.localScale;
            hazard.InitializeMulti(flamePs, smokePs, fireLight, audio, 1.0f);
            hazard.ConfigureSpread(allowSpread, interval, radius, generation, maxGeneration);
            return hazard;
        }

        public void FeedFire(float boostAmount)
        {
            if (boostAmount <= 0f) return;
            if (_baseLocalScale == Vector3.zero) _baseLocalScale = transform.localScale;
            _intensity = Mathf.Clamp(_intensity + boostAmount, 0.25f, 1.0f);
            _growthMultiplier = Mathf.Clamp(_growthMultiplier + boostAmount * 0.45f, 1.0f, 2.35f);
            transform.localScale = _baseLocalScale * _growthMultiplier;
            _smokePostActive = false;
            SyncVisualsAndAudio();
        }

        private void SyncVisualsAndAudio()
        {
            for (int i = 0; i < _flameSystems.Length; i++)
            {
                var ps = _flameSystems[i];
                if (ps == null) continue;
                var em = ps.emission;
                em.rateOverTimeMultiplier = _baseFlameRates[i] * _intensity;
                var main = ps.main;
                main.startSizeMultiplier = _baseFlameMinSizes[i] * Mathf.Lerp(0.20f, 1f, _intensity);

                if (IsBurning && !ps.isPlaying) ps.Play();
                else if (!IsBurning && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            for (int i = 0; i < _smokeSystems.Length; i++)
            {
                var ps = _smokeSystems[i];
                if (ps == null) continue;
                var em = ps.emission;
                em.rateOverTimeMultiplier = IsBurning
                    ? _baseSmokeRates[i] * Mathf.Lerp(0.45f, 1f, _intensity)
                    : (_smokePostActive ? _baseSmokeRates[i] * 0.45f : 0f);
                if ((IsBurning || _smokePostActive) && !ps.isPlaying) ps.Play();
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
