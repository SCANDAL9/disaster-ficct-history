using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Decoupled orchestrator for the progressive destruction of Módulo 236.
    /// Can be triggered by the experimental remote detonator, narrative events,
    /// cinematics, or future giant creature attacks without coupling to any specific trigger.
    /// Preserves original building GameObjects inactive so ResetBuilding() restores them cleanly.
    /// </summary>
    public sealed class BuildingDestructionController : MonoBehaviour
    {
        public static BuildingDestructionController Instance { get; private set; }

        [Header("Building References (Auto-Resolved if null)")]
        [SerializeField] private Transform buildingContentRoot;

        [Header("Explosion Damage Tuning")]
        [SerializeField] private float defaultExplosionRadius = 22f;
        [SerializeField] private float defaultExplosionMaxDamage = 125f;

        private DestructionPhase _phase = DestructionPhase.Intact;
        private DestructionDebrisManager _debris;
        private DestructionVfxController _vfx;
        private DestructionAudioSynthesizer _audio;
        private EzySliceFractureBridge _fractureBridge;
        private CinemachineImpulseSource _impulseSource;

        private readonly List<GameObject> _hiddenParts = new List<GameObject>();
        private Coroutine _sequenceRoutine;

        public DestructionPhase CurrentPhase => _phase;
        public bool IsDestroyedOrActive => _phase != DestructionPhase.Intact || _hiddenParts.Count > 0;

        public event Action<string> OnDestructionStarted;
        public event Action<DestructionPhase> OnPhaseChanged;
        public event Action OnDestructionCompleted;

        private void Awake()
        {
            Instance = this;
            EnsureSubsystems();
            ResolveBuilding();
        }

        private void Start() => ResolveBuilding();

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void EnsureSubsystems()
        {
            _debris = GetComponent<DestructionDebrisManager>() ?? gameObject.AddComponent<DestructionDebrisManager>();
            _vfx = GetComponent<DestructionVfxController>() ?? gameObject.AddComponent<DestructionVfxController>();
            _audio = GetComponent<DestructionAudioSynthesizer>() ?? gameObject.AddComponent<DestructionAudioSynthesizer>();
            _fractureBridge = GetComponent<EzySliceFractureBridge>() ?? gameObject.AddComponent<EzySliceFractureBridge>();
            _debris.BindServices(_vfx, _audio);
            _impulseSource = GetComponent<CinemachineImpulseSource>() ?? gameObject.AddComponent<CinemachineImpulseSource>();
            _impulseSource.ImpulseDefinition.ImpulseDuration = 0.45f;
            _impulseSource.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
        }

        private void ResolveBuilding()
        {
            if (buildingContentRoot == null)
            {
                var content = GameObject.Find("Modulo236_CampusContent") ?? GameObject.Find("Modulo236_CampusPivot");
                if (content != null) buildingContentRoot = content.transform;
            }
            if (buildingContentRoot != null && _phase == DestructionPhase.Intact)
            {
                foreach (Transform t in buildingContentRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "ExteriorShell" || t.name == "Floor_0" || t.name == "UpperFloors" || t.name == "UpperFloorSlabs" || t.name.StartsWith("Floor_") || t.name.StartsWith("Slab_") || t.name.StartsWith("Ceiling_"))
                        t.gameObject.SetActive(true);
                }
            }
            if (buildingContentRoot != null && _debris != null)
                _debris.CacheBuildingMaterials(buildingContentRoot);
        }

        public bool TriggerDestruction(Vector3? impactOrigin = null, string sourceTag = "Manual")
        {
            if (_phase != DestructionPhase.Intact)
                return false;

            EnsureSubsystems();
            ResolveBuilding();

            Vector3 origin = impactOrigin ?? new Vector3(0f, 8.5f, 16f);
            _sequenceRoutine = StartCoroutine(DestructionSequenceRoutine(origin, sourceTag));
            return true;
        }

        /// <summary>
        /// Reusable entry point for future localized impacts (e.g. creature energy beams).
        /// </summary>
        public void TriggerLocalizedImpact(Vector3 worldPoint, float radius, float force)
        {
            EnsureSubsystems();
            ResolveBuilding();
            _vfx.SpawnExplosion(worldPoint, Mathf.Clamp(radius / 10f, 0.7f, 2.2f), true);
            _audio.PlayExplosion(worldPoint, 0.9f, UnityEngine.Random.Range(0.85f, 1.1f));
            _debris.SpawnFloorCollapseDebris(2, worldPoint, new Vector3(radius * 0.4f, 1.5f, radius * 0.4f), worldPoint, force);
            ApplyExplosionDamage(worldPoint, Mathf.Max(8f, radius), defaultExplosionMaxDamage);
            if (InteractiveFireHazard.ActiveHazards.Count < 52)
            {
                int fireCount = 3;
                for (int i = 0; i < fireCount && InteractiveFireHazard.ActiveHazards.Count < 52; i++)
                {
                    Vector2 jitter = i == 0 ? Vector2.zero : UnityEngine.Random.insideUnitCircle * Mathf.Clamp(radius * 0.45f, 1.5f, 4.5f);
                    Vector3 sample = worldPoint + new Vector3(jitter.x, 1.5f, jitter.y);
                    Vector3 firePos = worldPoint + new Vector3(jitter.x, 0f, jitter.y);
                    if (Physics.Raycast(sample, Vector3.down, out RaycastHit gHit, 14f, ~0, QueryTriggerInteraction.Ignore))
                        firePos = gHit.point + Vector3.up * 0.05f;
                    float fireScale = i == 0 ? 3.3f : UnityEngine.Random.Range(2.5f, 3.1f);
                    InteractiveFireHazard.SpawnManagedFire(firePos, null, scale: fireScale, allowSpread: true, interval: 10f, radius: 4.5f, generation: 0, maxGeneration: 2);
                }
            }
            GenerateCameraShake(0.6f);
        }

        /// <summary>
        /// Fractures and hides architectural pieces around worldPoint so targeted Godzilla beam hits
        /// visibly destroy the exact section aimed at while preserving ResetBuilding().
        /// </summary>
        public void TriggerLocalizedZoneDestruction(Vector3 worldPoint, float radius, float force)
        {
            EnsureSubsystems();
            ResolveBuilding();

            if (buildingContentRoot != null)
            {
                var zoneTargets = new List<GameObject>();
                float rSq = radius * radius;
                foreach (var mr in buildingContentRoot.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (mr == null || !mr.gameObject.activeInHierarchy) continue;
                    string n = mr.gameObject.name;
                    if (n.Contains("Slab_F0") || n.Contains("Foundation") || n.Contains("BaseFloor")) continue;
                    if (mr.bounds.SqrDistance(worldPoint) <= rSq)
                        zoneTargets.Add(mr.gameObject);
                }

                int fracturedCount = 0;
                for (int i = 0; i < zoneTargets.Count; i++)
                {
                    var go = zoneTargets[i];
                    if (go == null || !go.activeSelf) continue;
                    if (_fractureBridge != null && fracturedCount < 4)
                    {
                        var mf = go.GetComponent<MeshFilter>();
                        if (mf != null && mf.sharedMesh != null && mf.sharedMesh.triangles.Length <= 4500)
                        {
                            _fractureBridge.FractureSingleTargetSync(go, worldPoint, force, 3, _debris, _debris.ConcreteCutMaterial);
                            fracturedCount++;
                        }
                    }
                    RegisterExternallyHiddenPart(go);
                }
            }

            TriggerLocalizedImpact(worldPoint, radius, force);
        }

        public void ResetBuilding()
        {
            StopAllCoroutines();
            _sequenceRoutine = null;

            for (int i = 0; i < _hiddenParts.Count; i++)
            {
                if (_hiddenParts[i] != null)
                    _hiddenParts[i].SetActive(true);
            }
            _hiddenParts.Clear();

            _debris?.ClearAll();
            _vfx?.ClearAll();
            _audio?.StopResidualFireLoop();

            SetPhase(DestructionPhase.Intact);
        }

        private void SetPhase(DestructionPhase next)
        {
            _phase = next;
            OnPhaseChanged?.Invoke(next);
        }

        private IEnumerator DestructionSequenceRoutine(Vector3 origin, string sourceTag)
        {
            OnDestructionStarted?.Invoke(sourceTag);

            // Phase 1: Activation (0.0s - 1.1s)
            SetPhase(DestructionPhase.Activation);
            _audio.PlayRemoteBeep(Camera.main != null ? Camera.main.transform.position : origin);
            yield return new WaitForSeconds(1.1f);

            // Phase 2: Initial Impact (1.1s - 3.0s) - Roof, towers & Floor 4
            SetPhase(DestructionPhase.InitialImpact);
            Vector3 roofCenter = new Vector3(0f, 17.5f, 16f);
            _vfx.SpawnExplosion(roofCenter + new Vector3(-5f, 0f, -8f), 2.3f, true);
            _vfx.SpawnExplosion(roofCenter + new Vector3(5f, 0.5f, 14f), 2.1f, true);
            _audio.PlayExplosion(roofCenter, 1.0f, 0.95f);
            _audio.PlayGlassShatter(roofCenter, 0.85f, 1.0f);
            ApplyExplosionDamage(roofCenter, defaultExplosionRadius, defaultExplosionMaxDamage * 0.75f);
            GenerateCameraShake(0.95f);

            yield return new WaitForSeconds(0.55f);

            _vfx.SpawnExplosion(new Vector3(4.5f, 15.0f, 22f), 2.4f, true);
            _vfx.SpawnExplosion(new Vector3(-4.5f, 15.5f, 34f), 2.2f, true);
            _audio.PlayExplosion(new Vector3(4.5f, 15.0f, 22f), 0.95f, 1.08f);
            if (_fractureBridge != null)
                StartCoroutine(_fractureBridge.FracturePartSubsetCoroutine(buildingContentRoot, "RoofAndTowers", origin, 12f, _debris, _debris.ConcreteCutMaterial, maxTargets: 4, planeCutsPerTarget: 4));
            HidePartByName("RoofAndTowers");
            HidePartByName("Floor_4");
            ApplyExplosionDamage(new Vector3(4.5f, 15.0f, 22f), defaultExplosionRadius, defaultExplosionMaxDamage * 0.9f);
            _debris.SpawnFloorCollapseDebris(4, new Vector3(0f, 15.5f, 16f), new Vector3(8.5f, 1.6f, 15f), origin, 13f);
            GenerateCameraShake(0.9f);

            yield return new WaitForSeconds(1.25f);

            // Phase 3: Main Destruction (3.0s - 7.5s) - Floors 3, 2, 1 & Facades
            SetPhase(DestructionPhase.MainDestruction);

            // Floor 3 + FrontFacade
            Vector3 f3Pos = new Vector3(-2f, 11.5f, 14f);
            _vfx.SpawnExplosion(f3Pos, 2.6f, true);
            _vfx.SpawnExplosion(new Vector3(3f, 12.0f, 28f), 2.3f, true);
            _audio.PlayExplosion(f3Pos, 1.0f, 0.88f);
            _audio.PlayGlassShatter(f3Pos, 0.85f, 0.92f);
            if (_fractureBridge != null)
                StartCoroutine(_fractureBridge.FracturePartSubsetCoroutine(buildingContentRoot, "FrontFacade", f3Pos, 14f, _debris, _debris.ConcreteCutMaterial, maxTargets: 5, planeCutsPerTarget: 4));
            HidePartByName("Floor_3");
            HidePartByName("FrontFacade");
            ApplyExplosionDamage(f3Pos, defaultExplosionRadius, defaultExplosionMaxDamage);
            _debris.SpawnFloorCollapseDebris(3, new Vector3(0f, 11.5f, 16f), new Vector3(9.0f, 1.6f, 16f), f3Pos, 15f);
            GenerateCameraShake(1.0f);

            yield return new WaitForSeconds(1.4f);

            // Floor 2 + SideFacades_BriseSoleil
            Vector3 f2Pos = new Vector3(2f, 8.0f, 18f);
            _vfx.SpawnExplosion(f2Pos, 2.7f, true);
            _vfx.SpawnExplosion(new Vector3(-5f, 8.5f, 6f), 2.4f, true);
            _vfx.SpawnExplosion(new Vector3(4f, 8.2f, 36f), 2.2f, true);
            _audio.PlayExplosion(f2Pos, 1.0f, 0.82f);
            HidePartByName("Floor_2");
            HidePartByName("SideFacades_BriseSoleil");
            ApplyExplosionDamage(f2Pos, defaultExplosionRadius, defaultExplosionMaxDamage);
            _debris.SpawnFloorCollapseDebris(2, new Vector3(0f, 8.0f, 16f), new Vector3(9.0f, 1.6f, 16f), f2Pos, 14f);
            GenerateCameraShake(1.05f);

            yield return new WaitForSeconds(1.45f);

            // Floor 1 + RearFacade
            Vector3 f1Pos = new Vector3(0f, 4.5f, 20f);
            _vfx.SpawnExplosion(f1Pos, 2.75f, true);
            _vfx.SpawnExplosion(new Vector3(-3f, 4.5f, 40f), 2.3f, true);
            _audio.PlayExplosion(f1Pos, 1.0f, 0.78f);
            _audio.PlayGlassShatter(f1Pos, 0.8f, 1.05f);
            if (_fractureBridge != null)
                StartCoroutine(_fractureBridge.FracturePartSubsetCoroutine(buildingContentRoot, "RearFacade", f1Pos, 12f, _debris, _debris.ConcreteCutMaterial, maxTargets: 4, planeCutsPerTarget: 4));
            HidePartByName("Floor_1");
            HidePartByName("RearFacade");
            ApplyExplosionDamage(f1Pos, defaultExplosionRadius, defaultExplosionMaxDamage);
            _debris.SpawnFloorCollapseDebris(1, new Vector3(0f, 4.5f, 16f), new Vector3(9.0f, 1.6f, 16f), f1Pos, 12f);
            GenerateCameraShake(0.95f);

            yield return new WaitForSeconds(1.35f);

            // Phase 4: Collapse (7.5s - 11.2s) - Structural frame, slabs, elevator, stairs, Floor 0 & full shell cleanup
            SetPhase(DestructionPhase.Collapse);
            Vector3 basePos = new Vector3(0f, 2.2f, 16f);
            _audio.PlayStructuralCollapse(basePos, 1.0f);
            _vfx.SpawnExplosion(basePos + new Vector3(-4f, 1.0f, -6f), 3.0f, false);
            _vfx.SpawnExplosion(basePos + new Vector3(4f, 1.0f, 10f), 2.8f, false);
            _vfx.SpawnExplosion(basePos + new Vector3(0f, 1.2f, 24f), 2.7f, false);
            _vfx.SpawnGroundDustWave(new Vector3(0f, 0f, 16f), 42f);
            ApplyExplosionDamage(basePos, defaultExplosionRadius * 1.25f, defaultExplosionMaxDamage * 1.15f);
            if (_fractureBridge != null)
                StartCoroutine(_fractureBridge.FracturePartSubsetCoroutine(buildingContentRoot, "StructuralConcreteFrame", basePos, 11f, _debris, _debris.ConcreteCutMaterial, maxTargets: 6, planeCutsPerTarget: 4));

            HidePartByName("StructuralConcreteFrame");
            HidePartByName("FloorSlabs");
            HidePartByName("ElevatorCore");
            HidePartByName("Staircases");
            HidePartByName("Floor_0");
            HidePartByName("ExteriorShell");
            HidePartByName("InteriorBuilding");
            ApplyExplosionDamage(basePos, defaultExplosionRadius * 1.25f, defaultExplosionMaxDamage * 1.15f);
            ApplyCollapseCrushToBuildingNpcs();

            _debris.SpawnFloorCollapseDebris(0, basePos, new Vector3(9.5f, 1.4f, 17f), basePos, 11f);
            _debris.SpawnRuinsCore(Vector3.zero);
            GenerateCameraShake(1.2f);

            yield return new WaitForSeconds(2.6f);

            // Phase 5: Ruins / Aftermath (11.2s+)
            SetPhase(DestructionPhase.Ruins);
            _vfx.SpawnResidualFires(Vector3.zero);
            _audio.StartResidualFireLoop(new Vector3(0f, 1.2f, 16f));
            OnDestructionCompleted?.Invoke();
        }

        private void HidePartByName(string partName)
        {
            if (buildingContentRoot == null) return;
            foreach (Transform t in buildingContentRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == partName && t.gameObject.activeSelf)
                {
                    t.gameObject.SetActive(false);
                    _hiddenParts.Add(t.gameObject);
                }
            }
        }

        public void RegisterExternallyHiddenPart(GameObject part)
        {
            if (part != null && part.activeSelf)
            {
                part.SetActive(false);
                if (!_hiddenParts.Contains(part))
                    _hiddenParts.Add(part);
            }
        }

        public void ApplyExplosionDamage(Vector3 origin, float radius, float maxDamage)
        {
            if (radius <= 0.1f || maxDamage <= 0f) return;

            var hitTargets = new HashSet<FicctModulo236.Interaction.IDamageable>();
            var hitFracturables = new HashSet<FractureTool.FractureController>();
            Collider[] cols = Physics.OverlapSphere(origin, radius, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] == null) continue;

                var fc = cols[i].GetComponentInParent<FractureTool.FractureController>();
                if (fc != null && !fc.HasFractured && hitFracturables.Add(fc))
                    fc.Fracture();

                var dmgTarget = cols[i].GetComponentInParent<FicctModulo236.Interaction.IDamageable>();
                if (dmgTarget == null || dmgTarget.IsDead || !hitTargets.Add(dmgTarget)) continue;

                var mb = dmgTarget as MonoBehaviour;
                if (mb == null) continue;

                Vector3 targetPos = mb.transform.position + Vector3.up * 0.9f;
                Vector3 toTarget = targetPos - origin;
                float dist = toTarget.magnitude;
                if (dist > radius) continue;

                float falloff = Mathf.Clamp01(1f - (dist / radius));
                float damage = maxDamage * Mathf.Pow(falloff, 1.2f);

                if (dist > 0.5f && Physics.Raycast(origin, toTarget.normalized, out RaycastHit hit, dist - 0.4f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.collider.transform.IsChildOf(mb.transform))
                        damage *= 0.5f;
                }

                if (damage >= 1f)
                    dmgTarget.TakeDamage(damage, FicctModulo236.Interaction.DamageType.Explosion, origin, "Explosión del Módulo 236");
            }
        }

        public void ApplyCollapseCrushToBuildingNpcs()
        {
            var npcs = FindObjectsByType<FicctModulo236.Interaction.NPC.HumanNpcController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Vector3 center = new Vector3(0f, 0f, 16f);
            for (int i = 0; i < npcs.Length; i++)
            {
                var npc = npcs[i];
                if (npc == null) continue;
                var hp = npc.Health ?? npc.GetComponent<FicctModulo236.Interaction.NPC.NpcHealth>();
                if (hp == null || hp.IsDead) continue;
                Vector3 p = npc.transform.position;
                bool insideModuleFootprint = Mathf.Abs(p.x - center.x) <= 13.5f && Mathf.Abs(p.z - center.z) <= 29f;
                if (insideModuleFootprint && p.y > 1.1f)
                    hp.TakeDamage(200f, FicctModulo236.Interaction.DamageType.Debris, center, "Derrumbe del Módulo 236");
            }
        }

        private void GenerateCameraShake(float intensity)
        {
            if (_impulseSource != null)
            {
                _impulseSource.GenerateImpulse(Vector3.down * intensity * 0.45f);
            }
        }
    }
}
