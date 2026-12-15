using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Cinemachine;
using DynamicWeatherSystem;
using DigitalRuby.LightningBolt;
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

        [Header("Weather & Lightning (DynamicWeatherSystem + LightningBolt)")]
        [SerializeField] private WeatherManager weatherManager;
        [SerializeField] private WeatherStateData stormWeatherPreset;
        [SerializeField] private AudioClip rainLoopClip;
        [SerializeField] private AudioClip stormWindClip;
        [SerializeField] private Texture2D lightningTexture;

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
        private readonly System.Collections.Generic.List<GameObject> _crushedStaticProps = new System.Collections.Generic.List<GameObject>();
        private readonly System.Collections.Generic.Dictionary<EzerealDriveableVehicle, (Vector3 pos, Quaternion rot)> _crushedVehicles = new System.Collections.Generic.Dictionary<EzerealDriveableVehicle, (Vector3, Quaternion)>();
        private readonly Collider[] _crushHits = new Collider[64];

        private WeatherStateData _clearWeatherState;
        private WeatherStateData _stormWeatherState;
        private LightningModule _lightningModule;
        private LightningBoltScript[] _skyBolts;
        private Material _skyBoltMat;
        private Light _beamAmbientLight;
        private float _beamAmbientBlend;
        private float _skyFlashAlpha;
        private float _skyStrikeBackupTimer = 3.5f;
        private Color _stormBaseAmbient = new Color(0.20f, 0.23f, 0.29f);
        private Color _stormBaseFog = new Color(0.24f, 0.27f, 0.34f);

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
            EnsureWeatherAndLightning();
        }

        private void OnDestroy()
        {
            if (_lightningModule != null)
                _lightningModule.Struck -= HandleSkyLightningStrike;
        }

        private void Update()
        {
            if (!_hasTriggered) return;

            bool firing = sequence != null && sequence.IsFiringBeam;
            float targetBeam = firing ? 1f : 0f;
            _beamAmbientBlend = Mathf.MoveTowards(_beamAmbientBlend, targetBeam, Time.deltaTime * (firing ? 6.5f : 2.5f));
            _skyFlashAlpha = Mathf.Max(0f, _skyFlashAlpha - Time.deltaTime * 2.1f);

            _skyStrikeBackupTimer -= Time.deltaTime;
            if (_skyStrikeBackupTimer <= 0f)
                HandleSkyLightningStrike();

            if (_beamAmbientLight != null)
                _beamAmbientLight.intensity = _beamAmbientBlend * 1.15f + _skyFlashAlpha * 1.4f;

            float blueMix = Mathf.Clamp01(_beamAmbientBlend * 0.55f + _skyFlashAlpha * 0.75f);
            Color electricBlue = new Color(0.18f, 0.52f, 0.96f);
            if (_hasTriggered)
            {
                RenderSettings.ambientLight = Color.Lerp(_stormBaseAmbient, electricBlue, blueMix);
                RenderSettings.fogColor = Color.Lerp(_stormBaseFog, new Color(0.20f, 0.48f, 0.88f), blueMix);
                if (_runtimeSkyInstance != null)
                {
                    Color stormTint = new Color(0.24f, 0.28f, 0.36f, 1f);
                    Color flashTint = new Color(0.32f, 0.65f, 1.0f, 1f);
                    if (_runtimeSkyInstance.HasProperty("_Tint"))
                        _runtimeSkyInstance.SetColor("_Tint", Color.Lerp(stormTint, flashTint, _skyFlashAlpha));
                    if (_runtimeSkyInstance.HasProperty("_Exposure"))
                        _runtimeSkyInstance.SetFloat("_Exposure", Mathf.Lerp(0.42f, 1.15f, _skyFlashAlpha));
                }
            }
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
            if (godzillaRoot != null)
                godzillaRoot.gameObject.SetActive(true);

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
            RestoreCrushedObstacles();
            _beamAmbientBlend = 0f;
            _skyFlashAlpha = 0f;
            if (_beamAmbientLight != null) _beamAmbientLight.intensity = 0f;
            if (weatherManager != null && _clearWeatherState != null)
                weatherManager.SetWeather(_clearWeatherState, 0.2f);

            var hud = FindFirstObjectByType<PlayerHUD>();
            hud?.SetHorrorAlert(false);

            if (godzillaRoot != null)
                godzillaRoot.gameObject.SetActive(true);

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
            if (weatherManager != null && _stormWeatherState != null)
                weatherManager.SetWeather(_stormWeatherState, 3.0f);
            _lightningModule?.Strike(1.0f);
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

            // 2. Resolve Module 236 center (prefer ExteriorShell/InteriorBuilding so plaza/parking don't skew center)
            var moduleRoot = GameObject.Find("ExteriorShell")
                ?? GameObject.Find("InteriorBuilding")
                ?? GameObject.Find("Modulo236_CampusContent")
                ?? GameObject.Find("Modulo236_CampusPivot");
            _moduleCenter = new Vector3(0f, 8.5f, 16f);
            if (moduleRoot != null)
            {
                var rends = moduleRoot.GetComponentsInChildren<Renderer>(true);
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
                Vector3 aimTarget = localizedTargets[i];
                if (beamAimMarker != null) beamAimMarker.position = aimTarget;
                sequence.TurnTowards(aimTarget);
                yield return new WaitForSeconds(0.55f);
                sequence.ChargeEnergy();
                yield return new WaitForSeconds(1.85f);

                Vector3 impactPoint = ResolveBeamBuildingImpactPoint(aimTarget, 0.5f + i * 1.2f);
                if (beamAimMarker != null) beamAimMarker.position = impactPoint;
                sequence.FireBeam();
                PlayBeamSound();
                yield return new WaitForSeconds(0.28f);
                bdc?.TriggerLocalizedZoneDestruction(impactPoint, 11.5f, 13.5f);
                yield return new WaitForSeconds(1.1f);
            }

            // 5. Super-charged final atomic beam lasts ~7.0s and sweeps procedurally across the collapse
            Vector3 finalTarget = _moduleCenter + new Vector3(0f, 8.0f, 6.0f);
            if (beamAimMarker != null) beamAimMarker.position = finalTarget;
            sequence.TurnTowards(finalTarget);
            yield return new WaitForSeconds(0.6f);
            sequence.ChargeEnergy();
            PlayRoarSound(0.95f);
            yield return new WaitForSeconds(3.1f);

            const float finalBeamDuration = 9.5f;
            sequence.FireBeam(finalBeamDuration);
            PlayBeamSound();
            yield return new WaitForSeconds(0.35f);
            if (bdc != null && bdc.CurrentPhase == DestructionPhase.Intact)
                bdc.TriggerDestruction(finalTarget, "Godzilla");

            yield return StartCoroutine(SweepFinalBuildingBeamRoutine(finalBeamDuration - 0.35f));
            yield return new WaitForSeconds(1.0f);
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

                if (dist > 80f)
                {
                    Vector3 dirToPlayer = (player.transform.position - godzillaRoot.position);
                    dirToPlayer.y = 0f;
                    dirToPlayer = dirToPlayer.sqrMagnitude > 0.01f ? dirToPlayer.normalized : godzillaRoot.forward;
                    Vector3 landingPos = SnapToTerrain(player.transform.position - dirToPlayer * 16f);

                    sequence.TurnTowards(player.transform.position);
                    yield return new WaitForSeconds(0.55f);
                    PlayRoarSound(1.0f);
                    sequence.JumpToWorldPoint(landingPos, 14f);
                    yield return new WaitForSeconds(sequence.LandingTimeSeconds + 0.05f);

                    TriggerFootstepShake(2.2f);
                    FindFirstObjectByType<DestructionVfxController>()?.SpawnGroundDustWave(landingPos, 28f);
                    CrushObstaclesInPath(9.5f);
                    float postJumpDist = Vector3.Distance(godzillaRoot.position, player.transform.position);
                    if (postJumpDist < 16f && player.Health != null && !player.Health.IsDead)
                        player.Health.TakeDamage(24f, DamageType.Debris, landingPos, "Onda sísmica de Godzilla");
                    continue;
                }

                if (dist > 62f)
                {
                    yield return StartCoroutine(WalkGroundedStepTowardPlayer(player.transform, walkApproachSpeed * 1.25f, 3.2f));
                    continue;
                }

                if (!_hasTriggered || player.Health.IsDead) break;

                sequence.TurnTowards(player.transform.position);
                yield return new WaitForSeconds(0.45f);

                if (beamAimMarker != null)
                    beamAimMarker.position = player.transform.position + Vector3.up * 1.1f;

                sequence.ChargeEnergy();
                yield return new WaitForSeconds(1.45f);

                if (!_hasTriggered || player.Health.IsDead) break;

                // Brief telegraph lock before beam fires so player can react and dodge/drive
                if (beamAimMarker != null)
                    beamAimMarker.position = player.transform.position + Vector3.up * 1.0f;
                yield return new WaitForSeconds(0.22f);

                if (!_hasTriggered || player.Health.IsDead) break;

                const float minHuntBeamDuration = 2.4f;
                const float maxHuntBeamDuration = 6.0f;
                sequence.FireBeam(minHuntBeamDuration);
                PlayBeamSound();
                yield return StartCoroutine(SweepHuntBeamAndApplyProceduralDamageRoutine(player, minHuntBeamDuration, maxHuntBeamDuration));
                yield return new WaitForSeconds(0.45f);
            }

            hud?.SetHorrorAlert(false);

            if (player != null && player.Health != null && player.Health.IsDead)
                yield return StartCoroutine(RetreatIntoFogRoutine(player.transform.position));
        }

        private IEnumerator RetreatIntoFogRoutine(Vector3 playerDeathPos)
        {
            if (sequence == null || godzillaRoot == null) yield break;

            yield return new WaitForSeconds(0.85f);
            sequence.Roar();
            PlayRoarSound(0.95f);
            yield return new WaitForSeconds(1.35f);

            Vector3 cur = godzillaRoot.position;
            Vector3 away = new Vector3(cur.x - playerDeathPos.x, 0f, cur.z - playerDeathPos.z);
            if (away.sqrMagnitude < 4f)
                away = -godzillaRoot.forward;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : new Vector3(-0.7f, 0f, -0.7f);

            Vector3 retreatTarget = cur + away * 190f;
            float turnElapsed = 0f;
            while (turnElapsed < 1.1f && godzillaRoot != null)
            {
                turnElapsed += Time.deltaTime;
                godzillaRoot.rotation = Quaternion.RotateTowards(
                    godzillaRoot.rotation, Quaternion.LookRotation(away, Vector3.up), 110f * Time.deltaTime);
                yield return null;
            }

            var animator = sequence.GetComponent<Animator>();
            if (animator != null)
            {
                animator.speed = 0.62f;
                animator.CrossFade(Animator.StringToHash("Walk"), 0.22f, 0, 0f);
            }

            float walkElapsed = 0f;
            float stepTimer = 0.4f;
            while (walkElapsed < 15f && godzillaRoot != null)
            {
                walkElapsed += Time.deltaTime;
                Vector3 p = godzillaRoot.position;
                Vector3 nextXZ = Vector3.MoveTowards(
                    new Vector3(p.x, 0f, p.z),
                    new Vector3(retreatTarget.x, 0f, retreatTarget.z),
                    walkApproachSpeed * 1.15f * Time.deltaTime);
                godzillaRoot.position = SnapToTerrain(new Vector3(nextXZ.x, p.y, nextXZ.z));
                godzillaRoot.rotation = Quaternion.RotateTowards(
                    godzillaRoot.rotation, Quaternion.LookRotation(away, Vector3.up), 65f * Time.deltaTime);

                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    stepTimer = 0.85f;
                    TriggerFootstepShake(0.45f);
                }

                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(playerDeathPos.x, playerDeathPos.z)) >= 175f)
                    break;
                yield return null;
            }

            if (animator != null)
            {
                animator.speed = 1f;
                animator.CrossFade(Animator.StringToHash("Idle"), 0.22f, 0, 0f);
            }

            if (godzillaRoot != null)
                godzillaRoot.gameObject.SetActive(false);
        }

        private IEnumerator SweepFinalBuildingBeamRoutine(float duration)
        {
            Vector3[] waypoints =
            {
                _moduleCenter + new Vector3(-4.5f, 8.5f, 6.0f),
                _moduleCenter + new Vector3(4.5f, 5.5f, 12.0f),
                _moduleCenter + new Vector3(-2.5f, 2.5f, 18.0f),
                _moduleCenter + new Vector3(2.0f, -1.5f, 10.0f),
                _moduleCenter + new Vector3(0.0f, -3.5f, 16.0f)
            };

            float elapsed = 0f;
            float soundTimer = 1.6f;
            float fireTimer = 0.25f;
            var vfx = FindFirstObjectByType<DestructionVfxController>();

            while (elapsed < duration && _hasTriggered)
            {
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
                float segFloat = u * (waypoints.Length - 1);
                int idx = Mathf.Min((int)segFloat, waypoints.Length - 2);
                float segT = segFloat - idx;
                Vector3 aim = Vector3.Lerp(waypoints[idx], waypoints[idx + 1], segT);
                aim += new Vector3(Mathf.Sin(elapsed * 4.5f) * 1.4f, Mathf.Cos(elapsed * 3.7f) * 0.6f, 0f);

                if (beamAimMarker != null)
                    beamAimMarker.position = aim;
                sequence.RotateTowardsSmooth(aim, 65f);

                soundTimer -= Time.deltaTime;
                if (soundTimer <= 0f)
                {
                    PlayBeamSound();
                    soundTimer = 1.85f;
                }

                fireTimer -= Time.deltaTime;
                if (fireTimer <= 0f)
                {
                    fireTimer = 0.55f;
                    vfx?.SpawnExplosion(aim, 1.45f, false);
                    TriggerFootstepShake(0.85f);
                    SpawnBeamSurfaceFire(sequence.BeamOriginWorld, aim, 3.2f, 54);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private IEnumerator SweepHuntBeamAndApplyProceduralDamageRoutine(FirstPersonController player, float minDuration, float maxDuration)
        {
            const float maxAimTrackSpeed = 7.5f;   // Escapable by lateral sprint or vehicle speed
            const float beamDamageRadius = 2.45f;
            const float damageTickInterval = 0.18f;
            const float damagePerTick = 12f;
            const float fireTrailInterval = 0.22f;
            const float fireTrailMinSpacing = 2.2f;

            float elapsed = 0f;
            float damageTimer = 0.05f;
            float soundTimer = 1.8f;
            float fireTimer = 0.05f;
            float outOfBeamMovingTimer = 0f;
            Vector3 prevPlayerPos = player.transform.position;
            Vector3 lastFirePos = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            while (elapsed < maxDuration && _hasTriggered && sequence != null && sequence.IsFiringBeam && player != null && player.Health != null && !player.Health.IsDead)
            {
                float dt = Mathf.Max(0.0001f, Time.deltaTime);
                float playerSpeed = Vector3.Distance(player.transform.position, prevPlayerPos) / dt;
                prevPlayerPos = player.transform.position;

                Vector3 desiredTarget = player.transform.position + Vector3.up * 1.0f;
                if (beamAimMarker != null)
                {
                    Vector3 current = beamAimMarker.position;
                    Vector3 toPlayer = desiredTarget - current;
                    Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
                    float maxStep = maxAimTrackSpeed * Time.deltaTime;
                    if (flat.magnitude > maxStep)
                        flat = flat.normalized * maxStep;
                    float nextY = Mathf.MoveTowards(current.y, desiredTarget.y, maxAimTrackSpeed * 0.65f * Time.deltaTime);
                    beamAimMarker.position = new Vector3(current.x + flat.x, nextY, current.z + flat.z);
                    sequence.RotateTowardsSmooth(beamAimMarker.position, 85f);
                }

                soundTimer -= Time.deltaTime;
                if (soundTimer <= 0f)
                {
                    PlayBeamSound();
                    soundTimer = 1.85f;
                }

                Vector3 beamOrigin = sequence.BeamOriginWorld;
                Vector3 beamEnd = beamAimMarker != null ? beamAimMarker.position : desiredTarget;
                float distToBeam = DistancePointToSegment(desiredTarget, beamOrigin, beamEnd);

                // Adaptive AI: keep firing continuously while player stays still or inside the beam;
                // stop early and resume chasing if the player moves away out of the beam.
                bool playerStationaryOrCaught = playerSpeed < 1.3f || distToBeam < 4.5f;
                if (elapsed < maxDuration - 0.3f && playerStationaryOrCaught)
                {
                    sequence.ExtendBeamIfActive(0.45f);
                    outOfBeamMovingTimer = 0f;
                }
                else if (elapsed >= minDuration && playerSpeed >= 2.0f && distToBeam > 4.8f)
                {
                    outOfBeamMovingTimer += Time.deltaTime;
                    if (outOfBeamMovingTimer >= 0.65f)
                    {
                        sequence.StopBeamEarly();
                        break;
                    }
                }

                fireTimer -= Time.deltaTime;
                if (fireTimer <= 0f)
                {
                    fireTimer = fireTrailInterval;
                    Vector3 spawnedAt = SpawnBeamSurfaceFire(beamOrigin, beamEnd, 2.6f, 56, lastFirePos, fireTrailMinSpacing);
                    if (spawnedAt.x > float.MinValue * 0.5f)
                        lastFirePos = spawnedAt;
                }

                damageTimer -= Time.deltaTime;
                if (damageTimer <= 0f)
                {
                    damageTimer = damageTickInterval;
                    if (distToBeam <= beamDamageRadius)
                    {
                        player.Health.TakeDamage(damagePerTick, DamageType.Explosion, beamOrigin, "Aliento Atómico de Godzilla");
                        TriggerFootstepShake(0.9f);
                        if (player.IsInVehicle)
                        {
                            var veh = player.GetComponentInParent<EzerealDriveableVehicle>();
                            var vehRb = veh != null ? veh.GetComponent<Rigidbody>() : null;
                            if (vehRb != null)
                            {
                                Vector3 pushDir = (beamEnd - beamOrigin);
                                pushDir.y = 0f;
                                if (pushDir.sqrMagnitude > 0.01f)
                                    vehRb.AddForce(pushDir.normalized * 1800f, ForceMode.Impulse);
                            }
                        }
                    }
                }

                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private static float DistancePointToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq <= 0.0001f) return Vector3.Distance(p, a);
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
            Vector3 closest = a + ab * t;
            return Vector3.Distance(p, closest);
        }

        private Vector3 ResolveBeamBuildingImpactPoint(Vector3 aimPoint, float penetrationDepth)
        {
            if (sequence == null) return aimPoint;
            Vector3 beamOrigin = sequence.BeamOriginWorld;
            Vector3 delta = aimPoint - beamOrigin;
            float dist = delta.magnitude;
            if (dist < 0.5f) return aimPoint;

            Vector3 dir = delta / dist;
            Ray ray = new Ray(beamOrigin, dir);

            // Prefer closest ExteriorShell MeshRenderer bounds hit (expanded for beam width so it never slips through window gaps).
            var extShell = GameObject.Find("ExteriorShell")?.transform
                ?? GameObject.Find("Modulo236_CampusContent")?.transform.Find("ExteriorShell");
            if (extShell != null)
            {
                if (!extShell.gameObject.activeSelf) extShell.gameObject.SetActive(true);
                float bestDist = float.MaxValue;
                foreach (var mr in extShell.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr == null || !mr.enabled) continue;
                    Bounds b = mr.bounds;
                    b.Expand(2.5f);
                    if (b.IntersectRay(ray, out float hitDist) && hitDist > 1f && hitDist < bestDist)
                        bestDist = hitDist;
                }
                if (bestDist < float.MaxValue)
                    return beamOrigin + dir * (bestDist + penetrationDepth);
            }

            var hits = Physics.RaycastAll(beamOrigin, dir, dist + 25f, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;
                if (godzillaRoot != null && col.transform.IsChildOf(godzillaRoot)) continue;
                if (col.GetComponentInParent<FirstPersonController>() != null) continue;
                if (col is TerrainCollider) continue;
                return hits[i].point + dir * penetrationDepth;
            }
            return aimPoint;
        }

        private Vector3 SpawnBeamSurfaceFire(Vector3 beamOrigin, Vector3 aimPoint, float scale, int maxHazards, Vector3? lastPos = null, float minSpacing = 0f)
        {
            if (InteractiveFireHazard.ActiveHazards.Count >= maxHazards)
                return new Vector3(float.MinValue, float.MinValue, float.MinValue);

            Vector3 dir = aimPoint - beamOrigin;
            float dist = dir.magnitude;
            if (dist < 0.5f) return new Vector3(float.MinValue, float.MinValue, float.MinValue);

            Vector3 firePos = SnapToTerrain(aimPoint);
            var hits = Physics.RaycastAll(beamOrigin, dir / dist, dist + 18f, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;
                if (godzillaRoot != null && col.transform.IsChildOf(godzillaRoot)) continue;
                if (col.GetComponentInParent<FirstPersonController>() != null) continue;
                firePos = hits[i].point + Vector3.up * 0.05f;
                break;
            }

            if (lastPos.HasValue && lastPos.Value.x > float.MinValue * 0.5f)
            {
                if (Vector3.Distance(firePos, lastPos.Value) < minSpacing)
                    return new Vector3(float.MinValue, float.MinValue, float.MinValue);
            }

            InteractiveFireHazard.SpawnManagedFire(firePos, null, scale: scale, allowSpread: true, interval: 10f, radius: 3.8f, generation: 0, maxGeneration: 2);
            return firePos;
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
            float crushTimer = 0.1f;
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

                crushTimer -= Time.deltaTime;
                if (crushTimer <= 0f)
                {
                    crushTimer = 0.22f;
                    CrushObstaclesInPath(6.2f);
                }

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
            float crushTimer = 0.1f;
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

                crushTimer -= Time.deltaTime;
                if (crushTimer <= 0f)
                {
                    crushTimer = 0.22f;
                    CrushObstaclesInPath(6.2f);
                }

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

        public Vector3 SnapToTerrain(Vector3 worldXZ)
        {
            Vector3 probe = new Vector3(worldXZ.x, 35f, worldXZ.z);
            RaycastHit[] hits = Physics.RaycastAll(probe, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i].collider;
                if (c == null) continue;
                if (godzillaRoot != null && c.transform.IsChildOf(godzillaRoot)) continue;
                if (c.GetComponentInParent<EzerealDriveableVehicle>() != null) continue;
                if (FindCrushablePropRoot(c.transform) != null) continue;
                if (hits[i].point.y > bestY && hits[i].point.y < 12f)
                    bestY = hits[i].point.y;
            }
            if (bestY > float.NegativeInfinity)
                return new Vector3(worldXZ.x, bestY + rootHeightOffset, worldXZ.z);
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
            float targetFogDen = Mathf.Max(startFogDen, 0.0055f);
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
            _impulseSource = GetComponent<CinemachineImpulseSource>() ?? gameObject.AddComponent<CinemachineImpulseSource>();
            _impulseSource.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            _impulseSource.ImpulseDefinition.ImpulseChannel = 1;
            _impulseSource.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            _impulseSource.ImpulseDefinition.ImpulseDuration = 0.42f;
        }

        private void TriggerFootstepShake(float multiplier = 1f)
        {
            if (_impulseSource == null)
            {
                _impulseSource = GetComponent<CinemachineImpulseSource>() ?? gameObject.AddComponent<CinemachineImpulseSource>();
                _impulseSource.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
                _impulseSource.ImpulseDefinition.ImpulseChannel = 1;
                _impulseSource.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
                _impulseSource.ImpulseDefinition.ImpulseDuration = 0.42f;
            }

            float camDist = Camera.main != null && godzillaRoot != null
                ? Vector3.Distance(Camera.main.transform.position, godzillaRoot.position)
                : 45f;
            float proximity = Mathf.Clamp(1.35f - camDist / 160f, 0.45f, 1.35f) * multiplier;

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

        public int CrushObstaclesInPath(float radius = 6.2f)
        {
            if (godzillaRoot == null) return 0;
            Vector3 center = godzillaRoot.position + Vector3.up * 2.5f;
            int count = Physics.OverlapSphereNonAlloc(center, radius, _crushHits, ~0, QueryTriggerInteraction.Collide);
            int crushed = 0;
            var vfx = FindFirstObjectByType<DestructionVfxController>();

            for (int i = 0; i < count; i++)
            {
                var col = _crushHits[i];
                if (col == null || col.transform.IsChildOf(godzillaRoot)) continue;

                var veh = col.GetComponentInParent<EzerealDriveableVehicle>();
                if (veh != null)
                {
                    if (!_crushedVehicles.ContainsKey(veh))
                    {
                        Transform tr = veh.CarController != null && veh.CarController.vehicleRB != null
                            ? veh.CarController.vehicleRB.transform : veh.transform;
                        _crushedVehicles[veh] = (tr.position, tr.rotation);
                    }
                    if (veh.IsBeingDriven) veh.Exit();
                    if (veh.CarController != null && veh.CarController.vehicleRB != null)
                    {
                        veh.CarController.vehicleRB.AddExplosionForce(42000f, godzillaRoot.position, radius * 1.8f, 3.2f, ForceMode.Impulse);
                        crushed++;
                    }
                    continue;
                }

                var dmg = col.GetComponentInParent<IDamageable>();
                if (dmg != null && !dmg.IsDead && !(dmg is PlayerHealth))
                {
                    dmg.TakeDamage(200f, DamageType.Debris, godzillaRoot.position, "Pisotón de Godzilla");
                    crushed++;
                    continue;
                }

                GameObject prop = FindCrushablePropRoot(col.transform);
                if (prop != null && prop.activeSelf)
                {
                    prop.SetActive(false);
                    _crushedStaticProps.Add(prop);
                    vfx?.SpawnDebrisImpactDust(prop.transform.position + Vector3.up * 1.2f, 1.15f);
                    crushed++;
                }
            }
            return crushed;
        }

        private static GameObject FindCrushablePropRoot(Transform t)
        {
            Transform cur = t;
            while (cur != null)
            {
                string n = cur.name;
                if (n.StartsWith("ForestPine_") || n.StartsWith("LagoonTree_") || n == "RoyalPalmTree" ||
                    n == "CampusShadeTree" || n.StartsWith("rock4") || n.StartsWith("rock5") ||
                    n.StartsWith("bush_") || n.StartsWith("broken_pine") || n.StartsWith("stump7") ||
                    n.StartsWith("CampusBench") || n.StartsWith("StreetLamp"))
                {
                    return cur.gameObject;
                }
                cur = cur.parent;
            }
            return null;
        }

        private void RestoreCrushedObstacles()
        {
            for (int i = 0; i < _crushedStaticProps.Count; i++)
            {
                if (_crushedStaticProps[i] != null)
                    _crushedStaticProps[i].SetActive(true);
            }
            _crushedStaticProps.Clear();

            foreach (var kv in _crushedVehicles)
            {
                if (kv.Key == null) continue;
                Transform tr = kv.Key.CarController != null && kv.Key.CarController.vehicleRB != null
                    ? kv.Key.CarController.vehicleRB.transform : kv.Key.transform;
                tr.SetPositionAndRotation(kv.Value.pos, kv.Value.rot);
                if (kv.Key.CarController != null && kv.Key.CarController.vehicleRB != null)
                {
                    kv.Key.CarController.vehicleRB.linearVelocity = Vector3.zero;
                    kv.Key.CarController.vehicleRB.angularVelocity = Vector3.zero;
                }
            }
            _crushedVehicles.Clear();
        }

        private void PlayRoarSound(float volumeScale)
        {
            if (_roarAudio != null && _roarClip != null)
                _roarAudio.PlayOneShot(_roarClip, Mathf.Clamp01(volumeScale));
        }

        private void PlayBeamSound()
        {
            if (_roarAudio != null && _beamClip != null)
                _roarAudio.PlayOneShot(_beamClip, 1.0f);
        }

        private static AudioClip BuildRoarClip()
        {
            const int sr = 22050;
            const int samples = sr * 2;
            float[] data = new float[samples];
            var rng = new System.Random(77);
            float lp = 0f;
            float phaseSub = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.Clamp01(t / 2f) * Mathf.PI);
                phaseSub += 2f * Mathf.PI * (52f - t * 9f) / sr;
                float sub = Mathf.Sin(phaseSub);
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
            const int samples = (int)(sr * 1.55f);
            float[] data = new float[samples];
            var rng = new System.Random(99);
            float phaseBase = 0f;
            float phaseHarm = 0f;
            float lpFast = 0f;
            float lpSlow = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((1.55f - t) / 0.28f);
                float punch = Mathf.Exp(-t * 9f);
                float baseFreq = 115f - t * 14f;
                float harmFreq = 230f - t * 22f;
                phaseBase += 2f * Mathf.PI * baseFreq / sr;
                phaseHarm += 2f * Mathf.PI * harmFreq / sr;
                float body = Mathf.Sin(phaseBase) * 0.48f + Mathf.Sin(phaseHarm) * 0.30f;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lpFast = Mathf.Lerp(lpFast, white, 0.45f);
                lpSlow = Mathf.Lerp(lpSlow, white, 0.06f);
                float plasmaWhoosh = (lpFast - lpSlow) * (1.15f + 0.65f * punch);
                float mixed = (float)System.Math.Tanh((body + plasmaWhoosh) * 1.35f) * env;
                data[i] = Mathf.Clamp(mixed, -0.95f, 0.95f);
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

        private void EnsureWeatherAndLightning()
        {
            if (weatherManager == null)
                weatherManager = FindFirstObjectByType<WeatherManager>();

            if (weatherManager == null)
            {
                var wsGo = new GameObject("Campus_WeatherSystem");
                wsGo.transform.SetParent(transform, false);
                weatherManager = wsGo.AddComponent<WeatherManager>();

                var rainGo = new GameObject("RainEmitter");
                rainGo.transform.SetParent(wsGo.transform, false);
                var rainMod = rainGo.AddComponent<RainModule>();
                var fRate = typeof(RainModule).GetField("maxEmissionRate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                fRate?.SetValue(rainMod, 950);
                if (Camera.main != null)
                {
                    var fFollow = typeof(RainModule).GetField("followTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    fFollow?.SetValue(rainMod, Camera.main.transform);
                }

                var audioMod = wsGo.AddComponent<AudioModule>();
                var fogMod = wsGo.AddComponent<FogModule>();
                var lightMod = wsGo.AddComponent<LightModule>();
                wsGo.AddComponent<WindModule>();
                _lightningModule = wsGo.AddComponent<LightningModule>();

                if (rainLoopClip != null)
                {
                    var fRain = typeof(AudioModule).GetField("rainClip", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    fRain?.SetValue(audioMod, rainLoopClip);
                }
                if (stormWindClip != null)
                {
                    var fWind = typeof(AudioModule).GetField("windClip", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    fWind?.SetValue(audioMod, stormWindClip);
                }
                weatherManager.RefreshModules();
            }
            else
            {
                _lightningModule = weatherManager.GetComponentInChildren<LightningModule>(true);
            }

            if (_lightningModule != null)
            {
                _lightningModule.Struck -= HandleSkyLightningStrike;
                _lightningModule.Struck += HandleSkyLightningStrike;
            }

            if (_clearWeatherState == null)
            {
                _clearWeatherState = ScriptableObject.CreateInstance<WeatherStateData>();
                _clearWeatherState.stateName = "ClearCampus";
                _clearWeatherState.rainIntensity = 0f;
                _clearWeatherState.windStrength = 0.08f;
                _clearWeatherState.lightningFrequency = 0f;
                _clearWeatherState.fogEnabled = RenderSettings.fog;
                _clearWeatherState.fogDensity = RenderSettings.fogDensity;
                _clearWeatherState.fogColor = RenderSettings.fogColor;
                _clearWeatherState.lightIntensity = RenderSettings.sun != null ? RenderSettings.sun.intensity : 1.15f;
                _clearWeatherState.lightColor = RenderSettings.sun != null ? RenderSettings.sun.color : Color.white;
                _clearWeatherState.ambientColor = RenderSettings.ambientLight;
            }

            if (_stormWeatherState == null)
            {
                if (stormWeatherPreset != null)
                {
                    _stormWeatherState = stormWeatherPreset;
                }
                else
                {
                    _stormWeatherState = ScriptableObject.CreateInstance<WeatherStateData>();
                    _stormWeatherState.stateName = "GodzillaStorm";
                    _stormWeatherState.rainIntensity = 0.92f;
                    _stormWeatherState.windStrength = 0.80f;
                    _stormWeatherState.lightningFrequency = 11f;
                    _stormWeatherState.fogEnabled = true;
                    _stormWeatherState.fogDensity = 0.0055f;
                    _stormWeatherState.fogColor = _stormBaseFog;
                    _stormWeatherState.lightIntensity = 0.35f;
                    _stormWeatherState.lightColor = new Color(0.55f, 0.64f, 0.78f);
                    _stormWeatherState.ambientColor = _stormBaseAmbient;
                }
            }

            if (_beamAmbientLight == null)
            {
                var blGo = new GameObject("GodzillaBeamAmbientLight");
                blGo.transform.SetParent(transform, false);
                blGo.transform.eulerAngles = new Vector3(42f, -35f, 0f);
                _beamAmbientLight = blGo.AddComponent<Light>();
                _beamAmbientLight.type = LightType.Directional;
                _beamAmbientLight.color = new Color(0.18f, 0.62f, 1.0f);
                _beamAmbientLight.shadows = LightShadows.None;
                _beamAmbientLight.intensity = 0f;
            }

            if (_skyBolts == null)
            {
                Shader pUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                _skyBoltMat = new Material(pUnlit) { name = "SkyLightning_URP" };
                if (_skyBoltMat.HasProperty("_Surface")) _skyBoltMat.SetFloat("_Surface", 1f);
                if (_skyBoltMat.HasProperty("_Blend")) _skyBoltMat.SetFloat("_Blend", 2f);
                if (lightningTexture != null && _skyBoltMat.HasProperty("_BaseMap"))
                    _skyBoltMat.SetTexture("_BaseMap", lightningTexture);
                if (_skyBoltMat.HasProperty("_BaseColor"))
                    _skyBoltMat.SetColor("_BaseColor", new Color(0.45f, 1.85f, 4.5f, 1f));
                _skyBoltMat.renderQueue = 3120;

                _skyBolts = new LightningBoltScript[2];
                for (int i = 0; i < _skyBolts.Length; i++)
                {
                    var boltGo = new GameObject($"SkyLightningBolt_{i}");
                    boltGo.transform.SetParent(transform, false);
                    var lr = boltGo.AddComponent<LineRenderer>();
                    lr.useWorldSpace = true;
                    lr.sharedMaterial = _skyBoltMat;
                    lr.startWidth = 2.8f;
                    lr.endWidth = 1.6f;
                    lr.startColor = new Color(0.75f, 0.92f, 1f, 1f);
                    lr.endColor = new Color(0.25f, 0.68f, 1f, 0.9f);

                    var bolt = boltGo.AddComponent<LightningBoltScript>();
                    bolt.Generations = 7;
                    bolt.Duration = 0.35f;
                    bolt.ChaosFactor = 0.28f;
                    bolt.ManualMode = true;
                    _skyBolts[i] = bolt;
                }
            }

            if (weatherManager != null && _clearWeatherState != null)
                weatherManager.SetWeather(_clearWeatherState, 0f);
        }

        private void HandleSkyLightningStrike()
        {
            if (!_hasTriggered) return;
            _skyFlashAlpha = 1.0f;
            _skyStrikeBackupTimer = UnityEngine.Random.Range(4.5f, 8.0f);
            if (_skyBolts == null) return;

            Transform camTr = Camera.main != null ? Camera.main.transform : null;
            for (int i = 0; i < _skyBolts.Length; i++)
            {
                var b = _skyBolts[i];
                if (b == null) continue;
                var lr = b.GetComponent<LineRenderer>();
                if (lr != null) lr.enabled = true;
                Vector3 groundPt;
                if (camTr != null)
                {
                    Vector3 fwd = camTr.forward;
                    fwd.y = 0f;
                    if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                    fwd.Normalize();
                    Vector3 right = Vector3.Cross(Vector3.up, fwd);
                    float dist = UnityEngine.Random.Range(45f, 95f);
                    float side = UnityEngine.Random.Range(-45f, 45f);
                    groundPt = camTr.position + fwd * dist + right * side;
                    groundPt.y = UnityEngine.Random.Range(8f, 20f);
                }
                else
                {
                    float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    float dist = UnityEngine.Random.Range(45f, 125f);
                    groundPt = new Vector3(Mathf.Cos(angle) * dist, UnityEngine.Random.Range(12f, 24f), 16f + Mathf.Sin(angle) * dist);
                }
                Vector3 skyPt = groundPt + new Vector3(
                    UnityEngine.Random.Range(-18f, 18f),
                    UnityEngine.Random.Range(68f, 95f),
                    UnityEngine.Random.Range(-18f, 18f));
                b.StartPosition = skyPt;
                b.EndPosition = groundPt;
                b.Trigger();
            }
        }
    }
}
