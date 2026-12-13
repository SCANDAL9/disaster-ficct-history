using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Cinemachine;
using FicctModulo236.Destruction;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Orchestrates the one-shot Godzilla event in Modulo236_FICCT:
    /// darkens the sky/fog/lighting into an overcast storm, emerges Godzilla from El Curichi lagoon,
    /// walks to firing range with grounded feet, charges dorsal energy, and fires atomic beams
    /// wired directly into BuildingDestructionController without taking player camera/control.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GodzillaFicctDirector : MonoBehaviour
    {
        public static GodzillaFicctDirector Instance { get; private set; }

        [Header("Scene References (Auto-Resolved if null)")]
        [SerializeField] private GodzillaDemoSequence sequence;
        [SerializeField] private Transform godzillaRoot;
        [SerializeField] private Transform beamAimMarker;

        [Header("Staging & Grounding")]
        [SerializeField] private float rootHeightOffset = 0.0f;
        [SerializeField] private float walkApproachSpeed = 4.6f;

        private bool _hasTriggered;
        private bool _isSequenceRunning;
        private AudioSource _roarAudio;
        private AudioClip _roarClip;
        private AudioClip _beamClip;
        private AudioClip _stompClip;
        private CinemachineImpulseSource _impulseSource;
        private Material _runtimeSkyInstance;
        private Material _origSkybox;
        private float _origSunIntensity = 1.15f;
        private Color _origSunColor = Color.white;
        private Color _origAmbient = Color.gray;
        private Color _origFogColor = Color.gray;
        private float _origFogDensity = 0.005f;
        private bool _origFogEnabled;
        private bool _atmosCached;
        private Vector3 _lagoonSurfaceCenter;
        private Vector3 _shoreEntryPoint;
        private Vector3 _firingPosition;
        private Vector3 _moduleCenter;

        public bool HasTriggered => _hasTriggered;
        public bool IsSequenceRunning => _isSequenceRunning;
        public event Action OnEventTriggered;
        public event Action OnEventReset;

        private void Awake()
        {
            Instance = this;
            if (sequence == null)
                sequence = GetComponent<GodzillaDemoSequence>() ?? GetComponentInChildren<GodzillaDemoSequence>(true);
            if (godzillaRoot == null && sequence != null)
                godzillaRoot = sequence.transform;

            if (sequence != null)
                sequence.SetPlayDemoOnStart(false);

            EnsureGodzillaCollider();
            EnsureAudio();
        }

        private void EnsureGodzillaCollider()
        {
            if (godzillaRoot == null) return;
            var col = godzillaRoot.GetComponent<CapsuleCollider>();
            if (col == null)
            {
                col = godzillaRoot.gameObject.AddComponent<CapsuleCollider>();
                float s = Mathf.Max(1f, godzillaRoot.lossyScale.y);
                col.radius = 2.9f / s;
                col.height = 19.5f / s;
                col.center = new Vector3(0f, 9.75f / s, 0f);
            }
        }

        private void Start()
        {
            CacheOriginalAtmosphere();
            ResolveScenePoints();
            PlaceSubmergedInLagoon();
        }

        public void ResetEvent()
        {
            StopAllCoroutines();
            _hasTriggered = false;
            _isSequenceRunning = false;

            if (sequence != null)
            {
                var anim = sequence.GetComponent<Animator>();
                if (anim != null) anim.speed = 1f;
                sequence.ResetDemo();
            }

            RestoreOriginalAtmosphere();

            var hud = FindFirstObjectByType<PlayerHUD>();
            hud?.SetHorrorAlert(false);

            ResolveScenePoints();
            PlaceSubmergedInLagoon();
            OnEventReset?.Invoke();
        }

        public void ConfigureReferences(GodzillaDemoSequence seq, Transform marker, float heightOffset)
        {
            sequence = seq;
            godzillaRoot = seq != null ? seq.transform : transform;
            beamAimMarker = marker;
            rootHeightOffset = heightOffset;
            if (sequence != null)
                sequence.SetPlayDemoOnStart(false);
        }

        public bool TriggerEventOnce()
        {
            if (_hasTriggered) return false;
            _hasTriggered = true;
            _isSequenceRunning = true;
            OnEventTriggered?.Invoke();

            ResolveScenePoints();
            StartCoroutine(RunGodzillaSequenceRoutine());
            return true;
        }

        private void ResolveScenePoints()
        {
            // 1. Resolve El Curichi lagoon position and surface height from scene objects
            var curichiWater = GameObject.Find("MappedCampusEnvironment/ElCurichi_Water");
            var waterVolume = GameObject.Find("ElCurichi_WaterVolume");

            float waterY = waterVolume != null ? waterVolume.transform.position.y : -0.22f;
            Vector3 lagoonCenter = new Vector3(-158.93f, waterY, 132.60f);
            if (curichiWater != null)
            {
                var box = curichiWater.GetComponent<BoxCollider>();
                if (box != null)
                    lagoonCenter = new Vector3(box.bounds.center.x, waterY, box.bounds.center.z);
                else
                    lagoonCenter = new Vector3(curichiWater.transform.position.x, waterY, curichiWater.transform.position.z);
            }
            _lagoonSurfaceCenter = lagoonCenter;

            // 2. Resolve Module 236 center
            var moduleRoot = GameObject.Find("Modulo236_CampusContent") ?? GameObject.Find("Modulo236_CampusPivot");
            _moduleCenter = moduleRoot != null ? new Vector3(0f, 8.5f, 16f) : new Vector3(0f, 8.5f, 16f);
            if (moduleRoot != null)
            {
                var rends = moduleRoot.GetComponentsInChildren<Renderer>(false);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    _moduleCenter = b.center;
                }
            }

            // 3. Compute shore emergence & firing points along vector from El Curichi toward Modulo 236
            Vector3 toModule = _moduleCenter - _lagoonSurfaceCenter;
            toModule.y = 0f;
            Vector3 dir = toModule.sqrMagnitude > 0.01f ? toModule.normalized : new Vector3(1f, 0f, -0.7f).normalized;

            // Emerge near lagoon edge toward campus, then walk to ~38m in front of Modulo 236
            _shoreEntryPoint = SnapToTerrain(_lagoonSurfaceCenter + dir * 24f);
            _firingPosition = SnapToTerrain(_moduleCenter - dir * 42f);

            if (beamAimMarker == null)
            {
                var markerGo = new GameObject("Godzilla_BeamAimMarker");
                markerGo.transform.SetParent(transform, false);
                beamAimMarker = markerGo.transform;
            }
            beamAimMarker.position = _moduleCenter + Vector3.up * 3.5f;
            if (sequence != null)
                sequence.SetBeamTarget(beamAimMarker);
        }

        private void PlaceSubmergedInLagoon()
        {
            if (godzillaRoot == null) return;
            Vector3 submergedPos = _lagoonSurfaceCenter + Vector3.down * 24.0f;
            Vector3 look = _moduleCenter - _lagoonSurfaceCenter;
            look.y = 0f;
            Quaternion rot = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look.normalized, Vector3.up) : Quaternion.identity;
            godzillaRoot.SetPositionAndRotation(submergedPos, rot);
            godzillaRoot.gameObject.SetActive(false);
        }

        private IEnumerator RunGodzillaSequenceRoutine()
        {
            if (godzillaRoot == null || sequence == null)
            {
                _isSequenceRunning = false;
                yield break;
            }

            // 1. Darken sky/fog/lighting into an overcast storm
            StartCoroutine(DarkenAtmosphereRoutine(2.8f));

            // 2. Emerge vertically from El Curichi lagoon
            godzillaRoot.gameObject.SetActive(true);
            Vector3 startSubmerged = new Vector3(_lagoonSurfaceCenter.x, _lagoonSurfaceCenter.y - 21.5f, _lagoonSurfaceCenter.z);
            Vector3 emergedLagoonPos = new Vector3(_lagoonSurfaceCenter.x, _lagoonSurfaceCenter.y + rootHeightOffset, _lagoonSurfaceCenter.z);
            Vector3 lookDir = _moduleCenter - startSubmerged;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.01f)
                godzillaRoot.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);

            sequence.PlayIdle();
            PlayRoarSound(0.75f);

            var vfx = FindFirstObjectByType<DestructionVfxController>();
            vfx?.SpawnGroundDustWave(_lagoonSurfaceCenter + Vector3.up * 0.3f, 22f);

            float emergeTime = 3.2f;
            float t = 0f;
            while (t < emergeTime)
            {
                t += Time.deltaTime;
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / emergeTime));
                godzillaRoot.position = Vector3.Lerp(startSubmerged, emergedLagoonPos, s);
                yield return null;
            }

            // 3. Walk out of lagoon onto shore and toward firing position with grounded feet
            yield return WalkGroundedTo(_shoreEntryPoint, walkApproachSpeed);
            sequence.TurnTowards(_moduleCenter);
            yield return new WaitForSeconds(1.1f);

            sequence.Roar();
            PlayRoarSound(1.0f);
            yield return new WaitForSeconds(2.3f);

            yield return WalkGroundedTo(_firingPosition, walkApproachSpeed);
            sequence.TurnTowards(_moduleCenter);
            yield return new WaitForSeconds(1.0f);

            // 4. Charge dorsal energy and fire coordinated zone-destruction beams at Modulo 236
            var bdc = BuildingDestructionController.Instance ?? FindFirstObjectByType<BuildingDestructionController>();
            Vector3[] localizedTargets =
            {
                _moduleCenter + new Vector3(-5.0f, 7.5f, 8.0f),   // Upper Floor 4 / roof zone
                _moduleCenter + new Vector3(4.5f, 2.5f, 12.0f),   // Front facade Floors 2-3
                _moduleCenter + new Vector3(-3.5f, -3.0f, -6.0f)  // Side / Floor 1 wing
            };

            for (int i = 0; i < localizedTargets.Length; i++)
            {
                if (beamAimMarker != null) beamAimMarker.position = localizedTargets[i];
                sequence.TurnTowards(localizedTargets[i]);
                yield return new WaitForSeconds(0.55f);
                sequence.ChargeEnergy();
                yield return new WaitForSeconds(1.85f);

                sequence.FireBeam();
                PlayBeamSound();
                yield return new WaitForSeconds(0.28f);
                bdc?.TriggerLocalizedZoneDestruction(localizedTargets[i], 10.5f, 13.5f);
                yield return new WaitForSeconds(1.1f);
            }

            // 5. Super-charged final atomic beam triggers full BuildingDestructionController explosion
            Vector3 finalTarget = _moduleCenter + Vector3.up * 1.5f;
            if (beamAimMarker != null) beamAimMarker.position = finalTarget;
            sequence.TurnTowards(finalTarget);
            yield return new WaitForSeconds(0.6f);
            sequence.ChargeEnergy();
            PlayRoarSound(0.95f);
            yield return new WaitForSeconds(3.1f);

            sequence.FireBeam();
            PlayBeamSound();
            yield return new WaitForSeconds(0.35f);
            if (bdc != null && bdc.CurrentPhase == DestructionPhase.Intact)
                bdc.TriggerDestruction(finalTarget, "Godzilla");

            yield return new WaitForSeconds(3.2f);
            yield return StartCoroutine(HuntAndKillPlayerRoutine());

            sequence.PlayIdle();
            _isSequenceRunning = false;
        }

        private IEnumerator HuntAndKillPlayerRoutine()
        {
            var player = FindFirstObjectByType<FirstPersonController>();
            if (player == null || player.Health == null || player.Health.IsDead) yield break;

            var hud = FindFirstObjectByType<PlayerHUD>();
            hud?.SetHorrorAlert(true);
            player.Inventory?.Notify("¡GODZILLA VA POR TI! ¡CORRE!", true);

            sequence.TurnTowards(player.transform.position);
            yield return new WaitForSeconds(0.95f);
            sequence.Roar();
            PlayRoarSound(1.0f);
            yield return new WaitForSeconds(1.8f);

            while (_hasTriggered && player != null && player.Health != null && !player.Health.IsDead)
            {
                float dist = Vector3.Distance(
                    new Vector3(godzillaRoot.position.x, 0f, godzillaRoot.position.z),
                    new Vector3(player.transform.position.x, 0f, player.transform.position.z));

                if (dist > 28f)
                {
                    yield return StartCoroutine(WalkGroundedStepTowardPlayer(player.transform, walkApproachSpeed * 1.15f, 1.85f));
                }

                if (!_hasTriggered || player.Health.IsDead) break;

                sequence.TurnTowards(player.transform.position);
                yield return new WaitForSeconds(0.75f);

                if (beamAimMarker != null)
                    beamAimMarker.position = player.transform.position + Vector3.up * 1.1f;

                sequence.ChargeEnergy();
                yield return new WaitForSeconds(1.35f);

                if (!_hasTriggered || player.Health.IsDead) break;

                if (beamAimMarker != null)
                    beamAimMarker.position = player.transform.position + Vector3.up * 1.1f;

                sequence.FireBeam();
                PlayBeamSound();
                yield return new WaitForSeconds(0.32f);

                if (player != null && player.Health != null && !player.Health.IsDead)
                {
                    if (player.IsInVehicle)
                    {
                        var veh = player.GetComponentInParent<EzerealDriveableVehicle>();
                        veh?.Exit();
                    }
                    player.Health.TakeDamage(42f, DamageType.Explosion, godzillaRoot.position + Vector3.up * 15f, "Aliento Atómico de Godzilla");
                }
                yield return new WaitForSeconds(1.05f);
            }

            hud?.SetHorrorAlert(false);
        }

        private IEnumerator WalkGroundedStepTowardPlayer(Transform target, float speed, float duration)
        {
            if (sequence == null || godzillaRoot == null || target == null) yield break;
            var animator = sequence.GetComponent<Animator>();
            if (animator != null)
            {
                animator.speed = 0.58f;
                animator.CrossFade(Animator.StringToHash("Walk"), 0.22f, 0, 0f);
            }

            float elapsed = 0f;
            float stepTimer = 0.35f;
            while (elapsed < duration && target != null)
            {
                elapsed += Time.deltaTime;
                Vector3 cur = godzillaRoot.position;
                Vector3 flatDelta = new Vector3(target.position.x - cur.x, 0f, target.position.z - cur.z);
                if (flatDelta.magnitude <= 24f) break;

                Vector3 dir = flatDelta.normalized;
                godzillaRoot.rotation = Quaternion.RotateTowards(
                    godzillaRoot.rotation, Quaternion.LookRotation(dir, Vector3.up), 75f * Time.deltaTime);

                Vector3 nextXZ = Vector3.MoveTowards(
                    new Vector3(cur.x, 0f, cur.z),
                    new Vector3(target.position.x, 0f, target.position.z),
                    speed * Time.deltaTime);

                godzillaRoot.position = SnapToTerrain(new Vector3(nextXZ.x, cur.y, nextXZ.z));

                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    stepTimer = 0.78f;
                    TriggerFootstepShake();
                }
                yield return null;
            }

            if (animator != null)
            {
                animator.speed = 1f;
                animator.CrossFade(Animator.StringToHash("Idle"), 0.22f, 0, 0f);
            }
        }

        private IEnumerator WalkGroundedTo(Vector3 destination, float speed)
        {
            if (sequence == null || godzillaRoot == null) yield break;

            var animator = sequence.GetComponent<Animator>();
            if (animator != null)
            {
                animator.speed = 0.58f;
                animator.CrossFade(Animator.StringToHash("Walk"), 0.22f, 0, 0f);
            }

            float stepTimer = 0.35f;
            while (true)
            {
                Vector3 cur = godzillaRoot.position;
                Vector3 flatDelta = new Vector3(destination.x - cur.x, 0f, destination.z - cur.z);
                if (flatDelta.magnitude <= 0.6f) break;

                Vector3 dir = flatDelta.normalized;
                godzillaRoot.rotation = Quaternion.RotateTowards(
                    godzillaRoot.rotation, Quaternion.LookRotation(dir, Vector3.up), 65f * Time.deltaTime);

                Vector3 nextXZ = Vector3.MoveTowards(
                    new Vector3(cur.x, 0f, cur.z),
                    new Vector3(destination.x, 0f, destination.z),
                    speed * Time.deltaTime);

                Vector3 grounded = SnapToTerrain(new Vector3(nextXZ.x, cur.y, nextXZ.z));
                godzillaRoot.position = grounded;

                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    stepTimer = 0.78f;
                    TriggerFootstepShake();
                }
                yield return null;
            }

            if (animator != null)
            {
                animator.speed = 1f;
                animator.CrossFade(Animator.StringToHash("Idle"), 0.22f, 0, 0f);
            }
        }

        private Vector3 SnapToTerrain(Vector3 worldXZ)
        {
            Vector3 probe = new Vector3(worldXZ.x, 35f, worldXZ.z);
            if (Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore))
                return new Vector3(worldXZ.x, hit.point.y + rootHeightOffset, worldXZ.z);
            return new Vector3(worldXZ.x, rootHeightOffset, worldXZ.z);
        }

        private void CacheOriginalAtmosphere()
        {
            if (_atmosCached) return;
            _atmosCached = true;
            _origSkybox = RenderSettings.skybox;
            _origSunIntensity = RenderSettings.sun != null ? RenderSettings.sun.intensity : 1.15f;
            _origSunColor = RenderSettings.sun != null ? RenderSettings.sun.color : Color.white;
            _origAmbient = RenderSettings.ambientLight;
            _origFogColor = RenderSettings.fogColor;
            _origFogDensity = RenderSettings.fogDensity;
            _origFogEnabled = RenderSettings.fog;
        }

        private void RestoreOriginalAtmosphere()
        {
            if (!_atmosCached) return;
            if (_origSkybox != null) RenderSettings.skybox = _origSkybox;
            if (RenderSettings.sun != null)
            {
                RenderSettings.sun.intensity = _origSunIntensity;
                RenderSettings.sun.color = _origSunColor;
            }
            RenderSettings.ambientLight = _origAmbient;
            RenderSettings.fogColor = _origFogColor;
            RenderSettings.fogDensity = _origFogDensity;
            RenderSettings.fog = _origFogEnabled;
        }

        private IEnumerator DarkenAtmosphereRoutine(float duration)
        {
            Material srcSky = RenderSettings.skybox;
            if (srcSky != null && _runtimeSkyInstance == null)
            {
                _runtimeSkyInstance = new Material(srcSky) { name = "Godzilla_OvercastSkyRuntime" };
                RenderSettings.skybox = _runtimeSkyInstance;
            }

            Color startTint = _runtimeSkyInstance != null && _runtimeSkyInstance.HasProperty("_Tint")
                ? _runtimeSkyInstance.GetColor("_Tint") : Color.gray;
            float startExp = _runtimeSkyInstance != null && _runtimeSkyInstance.HasProperty("_Exposure")
                ? _runtimeSkyInstance.GetFloat("_Exposure") : 1f;
            Color targetTint = new Color(0.24f, 0.28f, 0.36f, 1f);
            float targetExp = 0.42f;

            Light sun = RenderSettings.sun;
            float startSunInt = sun != null ? sun.intensity : 1.15f;
            Color startSunCol = sun != null ? sun.color : Color.white;
            Color targetSunCol = new Color(0.55f, 0.64f, 0.78f);

            Color startAmb = RenderSettings.ambientLight;
            Color targetAmb = new Color(0.20f, 0.23f, 0.29f);
            Color startFogCol = RenderSettings.fogColor;
            Color targetFogCol = new Color(0.24f, 0.27f, 0.34f);
            float startFogDen = RenderSettings.fogDensity;
            float targetFogDen = Mathf.Max(startFogDen, 0.011f);
            RenderSettings.fog = true;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));

                if (_runtimeSkyInstance != null)
                {
                    if (_runtimeSkyInstance.HasProperty("_Tint"))
                        _runtimeSkyInstance.SetColor("_Tint", Color.Lerp(startTint, targetTint, k));
                    if (_runtimeSkyInstance.HasProperty("_Exposure"))
                        _runtimeSkyInstance.SetFloat("_Exposure", Mathf.Lerp(startExp, targetExp, k));
                }
                if (sun != null)
                {
                    sun.intensity = Mathf.Lerp(startSunInt, 0.35f, k);
                    sun.color = Color.Lerp(startSunCol, targetSunCol, k);
                }
                RenderSettings.ambientLight = Color.Lerp(startAmb, targetAmb, k);
                RenderSettings.fogColor = Color.Lerp(startFogCol, targetFogCol, k);
                RenderSettings.fogDensity = Mathf.Lerp(startFogDen, targetFogDen, k);
                yield return null;
            }
        }

        private void EnsureAudio()
        {
            _roarAudio = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            _roarAudio.spatialBlend = 0.2f;
            _roarAudio.volume = 0.85f;
            _roarAudio.playOnAwake = false;
            _roarClip = BuildRoarClip();
            _beamClip = BuildBeamClip();
            _stompClip = BuildStompClip();
            _impulseSource = GetComponent<CinemachineImpulseSource>() ?? FindFirstObjectByType<CinemachineImpulseSource>();
        }

        private void TriggerFootstepShake()
        {
            if (_impulseSource == null)
                _impulseSource = FindFirstObjectByType<CinemachineImpulseSource>();

            float camDist = Camera.main != null && godzillaRoot != null
                ? Vector3.Distance(Camera.main.transform.position, godzillaRoot.position)
                : 45f;
            float proximity = Mathf.Clamp(1.35f - camDist / 160f, 0.45f, 1.35f);

            if (_impulseSource != null)
            {
                Vector3 vel = new Vector3(
                    UnityEngine.Random.Range(-0.22f, 0.22f),
                    -0.95f,
                    UnityEngine.Random.Range(-0.22f, 0.22f)) * proximity;
                _impulseSource.GenerateImpulse(vel);
            }

            if (_roarAudio != null && _stompClip != null)
                _roarAudio.PlayOneShot(_stompClip, Mathf.Clamp01(0.75f * proximity));
        }

        private void PlayRoarSound(float volumeScale)
        {
            if (_roarAudio != null && _roarClip != null)
                _roarAudio.PlayOneShot(_roarClip, Mathf.Clamp01(volumeScale));
        }

        private void PlayBeamSound()
        {
            if (_roarAudio != null && _beamClip != null)
                _roarAudio.PlayOneShot(_beamClip, 0.85f);
        }

        private static AudioClip BuildRoarClip()
        {
            const int sr = 22050;
            const int samples = sr * 2;
            float[] data = new float[samples];
            var rng = new System.Random(77);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.Clamp01(t / 2f) * Mathf.PI);
                float sub = Mathf.Sin(2f * Mathf.PI * (52f - t * 9f) * t);
                float growl = Mathf.Sin(2f * Mathf.PI * 108f * t) * 0.4f;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, 0.08f);
                data[i] = Mathf.Clamp((sub * 0.55f + growl * 0.25f + lp * 0.65f) * env, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("GodzillaRoar", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildBeamClip()
        {
            const int sr = 22050;
            const int samples = (int)(sr * 1.4f);
            float[] data = new float[samples];
            var rng = new System.Random(99);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((1.4f - t) / 0.25f);
                float hum = Mathf.Sin(2f * Mathf.PI * (140f + Mathf.Sin(t * 24f) * 35f) * t);
                float crack = ((float)rng.NextDouble() * 2f - 1f) * 0.35f;
                data[i] = Mathf.Clamp((hum * 0.55f + crack) * env, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create("GodzillaAtomicBeam", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildStompClip()
        {
            const int sr = 22050;
            const int samples = (int)(sr * 0.48f);
            float[] data = new float[samples];
            var rng = new System.Random(313);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 8.5f);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(68f, 28f, Mathf.Clamp01(t * 3f)) * t);
                float rumble = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, rumble, 0.05f);
                data[i] = Mathf.Clamp((sub * 0.82f + lp * 0.45f) * env, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("GodzillaStomp", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
