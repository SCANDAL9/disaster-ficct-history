using System;
using UnityEngine;
using UnityEngine.AI;
using FicctModulo236.Architecture;
using FicctModulo236.Destruction;

namespace FicctModulo236.Interaction.NPC
{
    public enum HumanNpcState
    {
        Idle,
        Observe,
        MoveToPoint,
        PatrolWaypoints,
        FollowPlayer,
        Flee,
        CrouchedInAlert,
        TrappedUnderRubble,
        Evacuating,
        Rescued,
        Dead
    }

    /// <summary>
    /// Autonomous human NPC controller for students, professors, scientists, and the Dean.
    /// Supports calm ambient patrol across Floors 1-4, automatic opening of unlocked doors,
    /// multi-floor staircase evacuation during fire drills, crouched-in-alert rescue states,
    /// rubble entrapment for the Dean, and differentiated rescue scoring.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(NpcHealth))]
    [RequireComponent(typeof(NpcSensor))]
    [RequireComponent(typeof(NpcAnimationBridge))]
    public sealed class HumanNpcController : MonoBehaviour, IInteractable
    {
        [SerializeField] private NpcConfig config = new NpcConfig();

        private NavMeshAgent _agent;
        private NpcHealth _health;
        private NpcSensor _sensor;
        private NpcAnimationBridge _anim;
        private CapsuleCollider _bodyCollider;
        private Transform _playerTransform;
        private BuildingDestructionController _destructionCtrl;

        private HumanNpcState _state = HumanNpcState.Idle;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private int _waypointIndex;
        private float _stateTimer;
        private float _observeTargetYaw;
        private Vector3 _lastThreatPos;
        private float _fleeTimer;
        private float _followRepathTimer;
        private float _doorCheckTimer;
        private float _evacRepathTimer;
        private float _stuckTimer;
        private float _groundCheckTimer;
        private Vector3 _lastCheckPos;
        private Vector3 _evacuationExitPos = new Vector3(0f, 0.2f, 29.5f);
        private bool _hasAwardedRescueScore;
        private readonly Collider[] _doorHits = new Collider[12];

        public HumanNpcState CurrentState => _state;
        public NpcConfig Config => config;
        public NpcHealth Health => _health;
        public bool IsRescued => _hasAwardedRescueScore || _state == HumanNpcState.Rescued;
        public bool IsTrappedUnderRubble => _state == HumanNpcState.TrappedUnderRubble;
        public bool IsCrouchedInAlert => _state == HumanNpcState.CrouchedInAlert;

        public event Action<HumanNpcController> OnRescued;

        public string PromptLabel
        {
            get
            {
                if (_state == HumanNpcState.Dead) return string.Empty;
                if (_state == HumanNpcState.TrappedUnderRubble)
                    return $"<b>[E] Retirar escombros y salvar a {config.displayName}</b> (+{config.rescuePoints} pts)";
                if (_state == HumanNpcState.CrouchedInAlert)
                    return $"<b>[E] Rescatar a {config.displayName}</b> (+{config.rescuePoints} pts)";
                if (_state == HumanNpcState.Rescued)
                    return $"{config.displayName} (A salvo)";
                if (!config.canFollowPlayer) return config.displayName;
                return _state == HumanNpcState.FollowPlayer
                    ? $"<b>[E] Detener a {config.displayName}</b>"
                    : $"<b>[E] Evacuar con {config.displayName}</b> (Seguir)";
            }
        }

        private bool _eventsBound;

        private void Awake()
        {
            EnsureInitialized();
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
            ApplyDefaultState();
        }

        private void EnsureInitialized()
        {
            if (_agent == null) _agent = GetComponent<NavMeshAgent>();
            if (_health == null) _health = GetComponent<NpcHealth>();
            if (_sensor == null) _sensor = GetComponent<NpcSensor>();
            if (_anim == null) _anim = GetComponent<NpcAnimationBridge>();
            if (_bodyCollider == null) _bodyCollider = GetComponent<CapsuleCollider>();

            ConfigureAgentDefaults();
            BindVisualAnimator();
            if (_bodyCollider != null)
                EzerealDriveableVehicle.IgnoreColliderWithAllVehicles(_bodyCollider);

            if (_health != null && !_eventsBound)
            {
                _eventsBound = true;
                _health.Configure(config.maxHealth);
                _health.OnDied += HandleDied;
                _health.OnDamaged += HandleDamaged;
            }
        }

        private void OnEnable()
        {
            _destructionCtrl = BuildingDestructionController.Instance
                ?? UnityEngine.Object.FindFirstObjectByType<BuildingDestructionController>();
            if (_destructionCtrl != null)
                _destructionCtrl.OnDestructionStarted += HandleDestructionStarted;
        }

        private void OnDisable()
        {
            if (_destructionCtrl != null)
                _destructionCtrl.OnDestructionStarted -= HandleDestructionStarted;
        }

        private void ConfigureAgentDefaults()
        {
            if (_agent == null) return;
            _agent.radius = 0.34f;
            _agent.height = 1.75f;
            _agent.speed = config.walkSpeed;
            _agent.angularSpeed = 360f;
            _agent.acceleration = 12f;
            _agent.stoppingDistance = 0.5f;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            _agent.avoidancePriority = UnityEngine.Random.Range(35, 70);
        }

        private void BindVisualAnimator()
        {
            var anim = GetComponentInChildren<Animator>(true);
            Transform vis = anim != null ? anim.transform : (transform.childCount > 0 ? transform.GetChild(0) : null);
            _anim.BindVisual(vis, anim);
        }

        public void Configure(NpcConfig newConfig, Vector3 spawnPos, Quaternion spawnRot)
        {
            config = newConfig ?? new NpcConfig();
            EnsureInitialized();
            _spawnPosition = spawnPos;
            _spawnRotation = spawnRot;
            transform.position = spawnPos;
            transform.rotation = spawnRot;
            ConfigureAgentDefaults();
            BindVisualAnimator();
            if (_bodyCollider != null)
                EzerealDriveableVehicle.IgnoreColliderWithAllVehicles(_bodyCollider);
            _health?.Configure(config.maxHealth);
            _hasAwardedRescueScore = false;
            ApplyDefaultState();
        }

        public void ResetNpcState()
        {
            _health?.ResetNpc();
            _hasAwardedRescueScore = false;
            if (_bodyCollider != null) _bodyCollider.enabled = true;
            if (_agent != null)
            {
                _agent.enabled = true;
                if (_agent.isOnNavMesh)
                {
                    _agent.Warp(_spawnPosition);
                    _agent.ResetPath();
                }
            }
            transform.position = _spawnPosition;
            transform.rotation = _spawnRotation;
            _waypointIndex = 0;
            _fleeTimer = 0f;
            _anim?.SetFleeing(false);
            _anim?.SetCrouched(false);
            _anim?.SetTrappedUnderRubble(false);
            ApplyDefaultState();
        }

        private void ApplyDefaultState()
        {
            switch (config.defaultBehavior)
            {
                case HumanDefaultBehavior.ObserveArea:
                    EnterState(HumanNpcState.Observe);
                    break;
                case HumanDefaultBehavior.PatrolWaypoints:
                    EnterState(config.patrolPoints != null && config.patrolPoints.Length > 0
                        ? HumanNpcState.PatrolWaypoints
                        : HumanNpcState.Observe);
                    break;
                default:
                    EnterState(HumanNpcState.Idle);
                    break;
            }
        }

        public void TriggerAlertEvacuation(Vector3 safeExitPos, bool trapUnderRubble = false)
        {
            EnsureInitialized();
            if (_state == HumanNpcState.Dead || _state == HumanNpcState.Rescued) return;
            _evacuationExitPos = safeExitPos;

            if (trapUnderRubble)
            {
                EnterState(HumanNpcState.TrappedUnderRubble);
            }
            else if (config.crouchOnAlert)
            {
                EnterState(HumanNpcState.CrouchedInAlert);
            }
            else
            {
                EnterState(HumanNpcState.Evacuating);
            }
        }

        public bool RescueFromAlertOrRubble(GameObject rescuer)
        {
            if (_state == HumanNpcState.Dead) return false;
            if (_state != HumanNpcState.CrouchedInAlert && _state != HumanNpcState.TrappedUnderRubble)
                return false;

            var inv = rescuer != null ? rescuer.GetComponent<PlayerInventory>() : null;
            AwardRescueScoreOnce();
            _anim?.SetCrouched(false);
            _anim?.SetTrappedUnderRubble(false);

            if (rescuer != null) _playerTransform = rescuer.transform;
            EnterState(HumanNpcState.Evacuating);

            string label = config.role == NpcRole.Dean
                ? $"¡Rescataste al Decano de los escombros! (+{config.rescuePoints} pts)"
                : $"¡Rescataste a {config.displayName}! (+{config.rescuePoints} pts)";
            inv?.Notify(label, false);
            return true;
        }

        private void AwardRescueScoreOnce()
        {
            if (_hasAwardedRescueScore) return;
            _hasAwardedRescueScore = true;
            OnRescued?.Invoke(this);
        }

        public void Interact(GameObject interactor)
        {
            if (_state == HumanNpcState.Dead) return;
            var inv = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;

            if (_state == HumanNpcState.TrappedUnderRubble || _state == HumanNpcState.CrouchedInAlert)
            {
                var drill = FireDrillManager.Instance ?? UnityEngine.Object.FindFirstObjectByType<FireDrillManager>();
                if (_state == HumanNpcState.TrappedUnderRubble && drill != null)
                    drill.ClearDeanRubble();

                RescueFromAlertOrRubble(interactor);
                return;
            }

            if (!config.canFollowPlayer)
            {
                inv?.Notify($"{config.displayName}: \"¡Ten cuidado dentro del Módulo 236!\"", false);
                return;
            }

            if (_state == HumanNpcState.FollowPlayer)
            {
                EnterState(HumanNpcState.Observe);
                inv?.Notify($"{config.displayName} esperará aquí.", false);
            }
            else
            {
                _playerTransform = interactor.transform;
                EnterState(HumanNpcState.FollowPlayer);
                inv?.Notify($"{config.displayName} te está siguiendo.", false);
            }
        }

        public void SetFollowPlayer(Transform player)
        {
            if (_state == HumanNpcState.Dead || player == null) return;
            _playerTransform = player;
            EnterState(HumanNpcState.FollowPlayer);
        }

        public void MoveToDestination(Vector3 worldPos)
        {
            if (_state == HumanNpcState.Dead || _agent == null || !_agent.isOnNavMesh) return;
            EnterState(HumanNpcState.MoveToPoint);
            _agent.speed = config.walkSpeed;
            _agent.stoppingDistance = 0.6f;
            _agent.SetDestination(worldPos);
        }

        public void TriggerFleeFrom(Vector3 threatPosition)
        {
            if (_state == HumanNpcState.Dead || _state == HumanNpcState.TrappedUnderRubble || !config.fleeFromDanger) return;
            _lastThreatPos = threatPosition;
            _fleeTimer = 6.5f;
            if (_state != HumanNpcState.Flee)
                EnterState(HumanNpcState.Flee);
            else
                PickFleeDestination();
        }

        private void HandleDestructionStarted(string source)
        {
            if (_state == HumanNpcState.Dead || _state == HumanNpcState.TrappedUnderRubble || !config.fleeFromDanger) return;
            Vector3 moduleCenter = new Vector3(0f, 1f, 16f);
            if (Vector3.Distance(transform.position, moduleCenter) <= 38f)
                TriggerAlertEvacuation(_evacuationExitPos, false);
        }

        private void HandleDamaged(DamageEventInfo info)
        {
            if (_state == HumanNpcState.Dead || _state == HumanNpcState.TrappedUnderRubble || _state == HumanNpcState.CrouchedInAlert || !config.fleeFromDanger) return;
            TriggerFleeFrom(info.SourcePosition);
        }

        private void HandleDied()
        {
            EnterState(HumanNpcState.Dead);
        }

        private void EnterState(HumanNpcState next)
        {
            _state = next;
            _stateTimer = 0f;
            _stuckTimer = 0f;
            _lastCheckPos = transform.position;
            _anim?.SetFleeing(next == HumanNpcState.Flee || next == HumanNpcState.Evacuating);
            _anim?.SetCrouched(next == HumanNpcState.CrouchedInAlert);
            _anim?.SetTrappedUnderRubble(next == HumanNpcState.TrappedUnderRubble);

            if (_agent == null) return;

            if (next == HumanNpcState.Dead)
            {
                if (_agent.isOnNavMesh) _agent.ResetPath();
                _agent.enabled = false;
                if (_bodyCollider != null) _bodyCollider.enabled = false;
                _anim?.SetLocomotionSpeed(0f);
                if (transform.position.y > 0.35f)
                {
                    Vector3 dropPos = transform.position;
                    if (Physics.Raycast(dropPos + Vector3.up * 0.5f, Vector3.down, out RaycastHit groundHit, 30f, ~0, QueryTriggerInteraction.Ignore))
                        dropPos.y = groundHit.point.y;
                    else
                        dropPos.y = 0.05f;
                    transform.position = dropPos;
                }
                return;
            }

            if (next == HumanNpcState.TrappedUnderRubble || next == HumanNpcState.CrouchedInAlert)
            {
                if (_agent.enabled && _agent.isOnNavMesh) _agent.ResetPath();
                _anim?.SetLocomotionSpeed(0f);
                return;
            }

            if (!_agent.enabled) _agent.enabled = true;

            switch (next)
            {
                case HumanNpcState.Idle:
                case HumanNpcState.Rescued:
                    if (_agent.isOnNavMesh) _agent.ResetPath();
                    _stateTimer = UnityEngine.Random.Range(2.5f, 5.5f);
                    break;

                case HumanNpcState.Observe:
                    if (_agent.isOnNavMesh) _agent.ResetPath();
                    _stateTimer = UnityEngine.Random.Range(2.5f, 4.8f);
                    _observeTargetYaw = transform.eulerAngles.y + UnityEngine.Random.Range(-70f, 70f);
                    break;

                case HumanNpcState.PatrolWaypoints:
                    _agent.speed = config.walkSpeed;
                    _agent.stoppingDistance = 0.6f;
                    SetNextPatrolDestination();
                    break;

                case HumanNpcState.FollowPlayer:
                    _agent.speed = config.runSpeed * 0.9f;
                    _agent.stoppingDistance = 2.4f;
                    _followRepathTimer = 0f;
                    break;

                case HumanNpcState.Evacuating:
                    _agent.speed = config.runSpeed;
                    _agent.stoppingDistance = 1.2f;
                    _evacRepathTimer = 0f;
                    UpdateEvacuationDestination();
                    break;

                case HumanNpcState.Flee:
                    _agent.speed = config.runSpeed;
                    _agent.stoppingDistance = 0.8f;
                    PickFleeDestination();
                    break;
            }
        }

        private void Update()
        {
            if (_state == HumanNpcState.Dead) return;

            if (_playerTransform == null)
            {
                var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
                if (player != null) _playerTransform = player.transform;
            }

            if (_state == HumanNpcState.TrappedUnderRubble || _state == HumanNpcState.CrouchedInAlert)
            {
                _anim?.SetLocomotionSpeed(0f);
                return;
            }

            if (_agent != null && _agent.enabled && transform.position.y > 1.35f
                && _destructionCtrl != null && _destructionCtrl.CurrentPhase != DestructionPhase.Intact)
            {
                _groundCheckTimer -= Time.deltaTime;
                if (_groundCheckTimer <= 0f)
                {
                    _groundCheckTimer = 0.35f;
                    if (!Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, 1.35f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        _health?.TakeDamage(200f, DamageType.Debris, transform.position, "Derrumbe de piso");
                        return;
                    }
                }
            }

            // Automatically open nearby unlocked doors while moving
            if (_state == HumanNpcState.PatrolWaypoints || _state == HumanNpcState.MoveToPoint ||
                _state == HumanNpcState.FollowPlayer || _state == HumanNpcState.Evacuating || _state == HumanNpcState.Flee)
            {
                _doorCheckTimer -= Time.deltaTime;
                if (_doorCheckTimer <= 0f)
                {
                    _doorCheckTimer = 0.22f;
                    TryOpenNearbyUnlockedDoors();
                }
            }

            // Staggered hazard perception (ambient -> alert/flee)
            bool forceSensor = _state == HumanNpcState.FollowPlayer || _state == HumanNpcState.Flee || _state == HumanNpcState.Evacuating;
            if (_sensor != null && _sensor.ShouldTickNow(_playerTransform, forceSensor) && config.fleeFromDanger)
            {
                if (_state != HumanNpcState.Evacuating && _state != HumanNpcState.Rescued)
                {
                    if (_sensor.TryFindNearestAlligator(config.detectionRadius, out var gator))
                        TriggerFleeFrom(gator.transform.position);
                    else if (_sensor.TryFindNearestFire(7.5f, out Vector3 firePos))
                        TriggerEvacuationOrFlee(firePos);
                }
            }

            TickCurrentState();

            float speed = (_agent != null && _agent.enabled) ? _agent.velocity.magnitude : 0f;
            _anim?.SetLocomotionSpeed(speed);
        }

        private void TriggerEvacuationOrFlee(Vector3 firePos)
        {
            if (transform.position.y > 2.0f)
                TriggerAlertEvacuation(_evacuationExitPos, false);
            else
                TriggerFleeFrom(firePos);
        }

        private void TryOpenNearbyUnlockedDoors()
        {
            Vector3 probe = transform.position + transform.forward * 0.65f + Vector3.up * 1.0f;
            int count = Physics.OverlapSphereNonAlloc(probe, 1.85f, _doorHits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (_doorHits[i] == null) continue;
                var door = _doorHits[i].GetComponentInParent<DoorController>();
                if (door != null && !door.IsLocked && !door.IsOpen)
                    door.OpenFromNpc();
            }
        }

        private void TickCurrentState()
        {
            switch (_state)
            {
                case HumanNpcState.Idle:
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f)
                        EnterState(HumanNpcState.Observe);
                    break;

                case HumanNpcState.Observe:
                    _stateTimer -= Time.deltaTime;
                    Quaternion targetRot = Quaternion.Euler(0f, _observeTargetYaw, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 2.2f);
                    if (_stateTimer <= 0f)
                    {
                        if (config.defaultBehavior == HumanDefaultBehavior.PatrolWaypoints
                            && config.patrolPoints != null && config.patrolPoints.Length > 0)
                            EnterState(HumanNpcState.PatrolWaypoints);
                        else
                            _stateTimer = UnityEngine.Random.Range(2.5f, 4.8f);
                    }
                    break;

                case HumanNpcState.MoveToPoint:
                    if (_agent != null && _agent.isOnNavMesh && !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.15f)
                        EnterState(HumanNpcState.Observe);
                    break;

                case HumanNpcState.PatrolWaypoints:
                    if (_agent == null || !_agent.isOnNavMesh) break;
                    if (!_agent.pathPending && (_agent.remainingDistance <= _agent.stoppingDistance + 0.25f || _agent.pathStatus == NavMeshPathStatus.PathInvalid))
                    {
                        _waypointIndex = (_waypointIndex + 1) % Mathf.Max(1, config.patrolPoints.Length);
                        EnterState(HumanNpcState.Observe);
                    }
                    else
                    {
                        CheckStuckAndRecover();
                    }
                    break;

                case HumanNpcState.FollowPlayer:
                    if (_playerTransform == null || _agent == null || !_agent.isOnNavMesh) break;
                    _followRepathTimer -= Time.deltaTime;
                    if (_followRepathTimer <= 0f)
                    {
                        _followRepathTimer = 0.35f;
                        float dist = Vector3.Distance(transform.position, _playerTransform.position);
                        if (dist > _agent.stoppingDistance)
                        {
                            _agent.speed = dist > 6.5f ? config.runSpeed : config.walkSpeed * 1.15f;
                            _agent.SetDestination(_playerTransform.position);
                        }
                        else
                        {
                            _agent.ResetPath();
                        }
                    }
                    break;

                case HumanNpcState.Evacuating:
                    if (_agent == null || !_agent.isOnNavMesh) break;
                    float distToExit = Vector3.Distance(transform.position, _evacuationExitPos);
                    if (distToExit <= 5.5f && transform.position.y < 1.8f)
                    {
                        AwardRescueScoreOnce();
                        EnterState(HumanNpcState.Rescued);
                        break;
                    }

                    _evacRepathTimer -= Time.deltaTime;
                    if (_evacRepathTimer <= 0f)
                    {
                        _evacRepathTimer = 1.2f;
                        UpdateEvacuationDestination();
                    }
                    break;

                case HumanNpcState.Flee:
                    _fleeTimer -= Time.deltaTime;
                    if (_fleeTimer <= 0f)
                    {
                        ApplyDefaultState();
                    }
                    else if (_agent != null && _agent.isOnNavMesh && !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.4f)
                    {
                        PickFleeDestination();
                    }
                    break;
            }
        }

        private void UpdateEvacuationDestination()
        {
            if (_agent == null || !_agent.isOnNavMesh) return;

            var path = new NavMeshPath();
            if (_agent.CalculatePath(_evacuationExitPos, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                _agent.SetPath(path);
                return;
            }

            // Fallback multi-floor descent: head toward main staircase landing on current or next lower floor
            int curFloor = Mathf.Clamp(Mathf.RoundToInt(transform.position.y / BuildingSpec.FloorHeight), 0, BuildingSpec.FloorCount - 1);
            int targetFloor = Mathf.Max(0, curFloor - 1);
            // CampusPivot rotates Module 236 180° around (0,0,20): local (-3.5, fy, 8.5) -> world (+3.5, fy, 31.5)
            Vector3 stairLandingWorld = new Vector3(3.5f, BuildingSpec.FloorY(targetFloor) + 0.1f, 31.5f);
            Vector3 desired = curFloor > 0 ? stairLandingWorld : _evacuationExitPos;
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                _agent.SetDestination(hit.position);
        }

        private void SetNextPatrolDestination()
        {
            if (_agent == null || !_agent.isOnNavMesh || config.patrolPoints == null || config.patrolPoints.Length == 0)
                return;

            Vector3 target = config.patrolPoints[_waypointIndex % config.patrolPoints.Length];
            if (NavMesh.SamplePosition(target, out NavMeshHit hit, 4.0f, NavMesh.AllAreas))
                _agent.SetDestination(hit.position);
            else
                _agent.SetDestination(target);
        }

        private void PickFleeDestination()
        {
            if (_agent == null || !_agent.isOnNavMesh) return;
            Vector3 away = (transform.position - _lastThreatPos);
            away.y = 0f;
            if (away.sqrMagnitude < 0.1f) away = transform.forward;
            away.Normalize();

            for (int attempt = 0; attempt < 4; attempt++)
            {
                Vector3 candidate = transform.position + Quaternion.Euler(0f, attempt * 45f - 45f, 0f) * away * config.fleeDistance;
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 6.0f, NavMesh.AllAreas))
                {
                    _agent.SetDestination(hit.position);
                    return;
                }
            }
        }

        private void CheckStuckAndRecover()
        {
            _stuckTimer += Time.deltaTime;
            if (_stuckTimer < 3.0f) return;
            _stuckTimer = 0f;
            if (Vector3.Distance(transform.position, _lastCheckPos) < 0.35f)
            {
                _waypointIndex = (_waypointIndex + 1) % Mathf.Max(1, config.patrolPoints.Length);
                SetNextPatrolDestination();
            }
            _lastCheckPos = transform.position;
        }
    }
}
