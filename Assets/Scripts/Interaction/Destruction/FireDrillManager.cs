using System;
using System.Collections;
using System.Collections.Generic;
using FicctModulo236.Interaction;
using FicctModulo236.Interaction.NPC;
using Unity.Cinemachine;
using UnityEngine;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Coordinates the multi-floor Emergency Fire Drill inside Módulo 236:
    /// - Triggers staggered explosions across multiple floors without deleting the explorable building.
    /// - Ignites expandable fires (InteractiveFireHazard) extinguishable by the portable extinguisher.
    /// - Traps the Dean under rubble inside the Floor 1 Dean's Office until cleared by the player.
    /// - Puts all building NPCs into Alert mode (staircase evacuation + crouched-in-alert rescue targets).
    /// - Tracks rescue score per character role (Student +100, Professor +250, Dean +1000).
    /// </summary>
    public sealed class FireDrillManager : MonoBehaviour
    {
        public static FireDrillManager Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private Transform safeEvacuationPoint;
        [SerializeField] private GameObject deanRubbleRoot;
        [SerializeField] private HumanNpcController deanNpc;

        private readonly List<InteractiveFireHazard> _spawnedDrillFires = new List<InteractiveFireHazard>();
        private readonly List<HumanNpcController> _trackedNpcs = new List<HumanNpcController>();
        private DestructionVfxController _vfx;
        private DestructionAudioSynthesizer _audio;
        private CinemachineImpulseSource _impulse;
        private Coroutine _drillRoutine;

        public bool IsDrillActive { get; private set; }
        public int TotalScore { get; private set; }
        public int RescuedCount { get; private set; }
        public int TotalRescuableCount => _trackedNpcs.Count;
        public bool IsDeanTrapped => deanNpc != null && deanNpc.IsTrappedUnderRubble;
        public bool IsDeanRescued => deanNpc != null && deanNpc.IsRescued;
        public int ActiveFireCount => InteractiveFireHazard.ActiveHazards.Count;
        public Vector3 SafeEvacuationPosition => safeEvacuationPoint != null ? safeEvacuationPoint.position : new Vector3(0f, 0.2f, 29.5f);

        public event Action OnDrillStateChanged;

        private void Awake()
        {
            Instance = this;
            EnsureSubsystems();
            if (deanRubbleRoot != null) deanRubbleRoot.SetActive(false);
        }

        private void EnsureSubsystems()
        {
            if (_vfx == null) _vfx = GetComponent<DestructionVfxController>() ?? gameObject.AddComponent<DestructionVfxController>();
            if (_audio == null) _audio = GetComponent<DestructionAudioSynthesizer>() ?? gameObject.AddComponent<DestructionAudioSynthesizer>();
            if (_impulse == null)
            {
                _impulse = GetComponent<CinemachineImpulseSource>() ?? gameObject.AddComponent<CinemachineImpulseSource>();
                _impulse.ImpulseDefinition.ImpulseDuration = 0.35f;
                _impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            }
        }

        public void ConfigureReferences(Transform safePoint, GameObject rubbleRoot, HumanNpcController dean)
        {
            safeEvacuationPoint = safePoint;
            deanRubbleRoot = rubbleRoot;
            deanNpc = dean;
            if (deanRubbleRoot != null && !IsDrillActive)
                deanRubbleRoot.SetActive(false);
        }

        public bool StartFireDrill()
        {
            if (IsDrillActive) return false;
            EnsureSubsystems();
            ResolveReferences();

            IsDrillActive = true;
            TotalScore = 0;
            RescuedCount = 0;
            BindAllHumanNpcs();

            // Activate rubble pile trapping the Dean in Floor 1 Office
            if (deanRubbleRoot != null)
                deanRubbleRoot.SetActive(true);

            // Put all NPCs in Alert mode (Dean trapped under rubble, some crouched, others evacuating down stairs)
            Vector3 exitPos = SafeEvacuationPosition;
            for (int i = 0; i < _trackedNpcs.Count; i++)
            {
                var npc = _trackedNpcs[i];
                if (npc == null) continue;
                var hp = npc.Health != null ? npc.Health : npc.GetComponent<NpcHealth>();
                if (hp != null && hp.IsDead) continue;
                bool isDean = (deanNpc != null && npc == deanNpc) || npc.Config.role == NpcRole.Dean;
                npc.TriggerAlertEvacuation(exitPos, trapUnderRubble: isDean);
            }

            // Spawn immediate expandable fires across multiple floors so both runtime & tests see them right away
            SpawnInitialDrillFires();

            // Launch staggered explosions across multiple floors of the module
            if (Application.isPlaying)
                _drillRoutine = StartCoroutine(MultiPointExplosionSequence());

            OnDrillStateChanged?.Invoke();
            return true;
        }

        public void ResetFireDrill()
        {
            if (_drillRoutine != null)
            {
                StopCoroutine(_drillRoutine);
                _drillRoutine = null;
            }

            // Clean up all drill fires + any spread children
            var existingHazards = new List<InteractiveFireHazard>(InteractiveFireHazard.ActiveHazards);
            for (int i = 0; i < existingHazards.Count; i++)
            {
                if (existingHazards[i] != null && existingHazards[i].name.StartsWith("DrillFire_"))
                {
                    if (Application.isPlaying) Destroy(existingHazards[i].gameObject);
                    else DestroyImmediate(existingHazards[i].gameObject);
                }
            }
            for (int i = 0; i < _spawnedDrillFires.Count; i++)
            {
                if (_spawnedDrillFires[i] != null)
                {
                    if (Application.isPlaying) Destroy(_spawnedDrillFires[i].gameObject);
                    else DestroyImmediate(_spawnedDrillFires[i].gameObject);
                }
            }
            _spawnedDrillFires.Clear();

            if (deanRubbleRoot != null)
                deanRubbleRoot.SetActive(false);

            for (int i = 0; i < _trackedNpcs.Count; i++)
            {
                if (_trackedNpcs[i] != null)
                    _trackedNpcs[i].ResetNpcState();
            }

            IsDrillActive = false;
            TotalScore = 0;
            RescuedCount = 0;
            OnDrillStateChanged?.Invoke();
        }

        public void ClearDeanRubble()
        {
            if (deanRubbleRoot != null && deanRubbleRoot.activeSelf)
            {
                Vector3 pos = deanRubbleRoot.transform.position;
                deanRubbleRoot.SetActive(false);
                if (Application.isPlaying)
                {
                    _vfx?.SpawnDebrisImpactDust(pos + Vector3.up * 0.4f, 1.3f);
                    _audio?.PlayDebrisImpact(pos, 0.8f, 0.9f);
                }
            }
            OnDrillStateChanged?.Invoke();
        }

        private void ResolveReferences()
        {
            if (deanNpc == null)
            {
                foreach (var npc in FindObjectsByType<HumanNpcController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (npc != null && npc.Config.role == NpcRole.Dean)
                    {
                        deanNpc = npc;
                        break;
                    }
                }
            }
            if (deanRubbleRoot == null)
            {
                var r = GameObject.Find("DeanRubbleObstacle");
                if (r != null) deanRubbleRoot = r;
            }
            if (safeEvacuationPoint == null)
            {
                var sp = GameObject.Find("SafeEvacuationZone");
                if (sp != null) safeEvacuationPoint = sp.transform;
            }
        }

        private void BindAllHumanNpcs()
        {
            for (int i = 0; i < _trackedNpcs.Count; i++)
            {
                if (_trackedNpcs[i] != null)
                    _trackedNpcs[i].OnRescued -= HandleNpcRescued;
            }
            _trackedNpcs.Clear();

            foreach (var npc in FindObjectsByType<HumanNpcController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (npc == null) continue;
                _trackedNpcs.Add(npc);
                npc.OnRescued += HandleNpcRescued;
            }
        }

        private void HandleNpcRescued(HumanNpcController npc)
        {
            if (npc == null) return;
            RescuedCount++;
            TotalScore += Mathf.Max(50, npc.Config.rescuePoints);
            OnDrillStateChanged?.Invoke();
        }

        private void SpawnInitialDrillFires()
        {
            // World positions inside Modulo 236 (pivoted 180° around (0,0,20)):
            // Corridor X ~ 0, local Z = 16..34 -> world Z = 24..6
            Vector3[] fireSpots =
            {
                new Vector3(0.0f, 0.08f, 22.0f),   // Ground floor lobby / entrance corridor
                new Vector3(1.2f, 3.78f, 23.5f),   // Floor 1 corridor outside Dean's Office (Room_236-101)
                new Vector3(-0.6f, 7.48f, 16.5f),  // Floor 2 central corridor
                new Vector3(0.5f, 11.18f, 19.0f),  // Floor 3 central corridor
                new Vector3(-0.4f, 14.88f, 14.0f)  // Floor 4 labs corridor
            };

            for (int i = 0; i < fireSpots.Length; i++)
            {
                var f = InteractiveFireHazard.SpawnManagedFire(
                    fireSpots[i], transform, scale: 2.1f, allowSpread: true, interval: 10.5f, radius: 3.6f, generation: 0, maxGeneration: 2);
                if (f != null) _spawnedDrillFires.Add(f);
            }
        }

        private IEnumerator MultiPointExplosionSequence()
        {
            Vector3[] blastPoints =
            {
                new Vector3(3.8f, 4.4f, 23.0f),    // Floor 1 Dean's Office blast (triggers rubble!)
                new Vector3(-1.5f, 15.5f, 14.0f),  // Floor 4 lab blast
                new Vector3(0.5f, 11.8f, 20.0f),   // Floor 3 hallway blast
                new Vector3(-0.8f, 8.2f, 16.0f),   // Floor 2 hallway blast
                new Vector3(0.0f, 1.2f, 24.5f)     // Ground floor portico blast
            };

            for (int i = 0; i < blastPoints.Length; i++)
            {
                Vector3 pt = blastPoints[i];
                _vfx?.SpawnExplosion(pt, 1.85f, true);
                BuildingDestructionController.Instance?.ApplyExplosionDamage(pt, 9.5f, 65f);
                _audio?.PlayExplosion(pt, 0.95f, UnityEngine.Random.Range(0.86f, 1.08f));
                _impulse?.GenerateImpulseWithVelocity(UnityEngine.Random.insideUnitSphere * 0.55f);
                yield return new WaitForSeconds(i == 0 ? 0.85f : 1.15f);
            }
        }
    }
}
