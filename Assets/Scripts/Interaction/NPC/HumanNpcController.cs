using UnityEngine;
using UnityEngine.AI;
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
        Dead
    }

    /// <summary>
    /// Autonomous human NPC controller for students, professors, scientists, and guards.
    /// Supports ambient standing, observation, waypoint patrol, hazard fleeing (fire, destruction, alligator),
    /// and player-following for evacuation using NavMeshAgent.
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
        private float _stuckTimer;
        private Vector3 _lastCheckPos;

        public HumanNpcState CurrentState => _state;
        public NpcConfig Config => config;
        public NpcHealth Health => _health;

        public string PromptLabel
        {
            get
            {
                if (_state == HumanNpcState.Dead) return string.Empty;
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
                ?? Object.FindFirstObjectByType<BuildingDestructionController>();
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
            _agent.radius = 0.36f;
            _agent.height = 1.75f;
            _agent.speed = config.walkSpeed;
            _agent.angularSpeed = 320f;
            _agent.acceleration = 10f;
            _agent.stoppingDistance = 0.5f;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            _agent.avoidancePriority = Random.Range(35, 70);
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
            _health?.Configure(config.maxHealth);
            ApplyDefaultState();
        }

        public void ResetNpcState()
        {
            _health?.ResetNpc();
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

        public void Interact(GameObject interactor)
        {
            if (_state == HumanNpcState.Dead) return;
            var inv = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;

            if (!config.canFollowPlayer)
            {
                inv?.Notify($"{config.displayName}: \"¡Ten cuidado cerca del Módulo 236!\"", false);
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
            if (_state == HumanNpcState.Dead || !config.fleeFromDanger) return;
            _lastThreatPos = threatPosition;
            _fleeTimer = 6.5f;
            if (_state != HumanNpcState.Flee)
                EnterState(HumanNpcState.Flee);
            else
                PickFleeDestination();
        }

        private void HandleDestructionStarted(string source)
        {
            if (_state == HumanNpcState.Dead || !config.fleeFromDanger) return;
            Vector3 moduleCenter = new Vector3(0f, 1f, 16f);
            if (Vector3.Distance(transform.position, moduleCenter) <= 38f)
                TriggerFleeFrom(moduleCenter);
        }

        private void HandleDamaged(DamageEventInfo info)
        {
            if (_state == HumanNpcState.Dead || !config.fleeFromDanger) return;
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
            _anim?.SetFleeing(next == HumanNpcState.Flee);

            if (_agent == null) return;

            if (next == HumanNpcState.Dead)
            {
                if (_agent.isOnNavMesh) _agent.ResetPath();
                _agent.enabled = false;
                if (_bodyCollider != null) _bodyCollider.enabled = false;
                _anim?.SetLocomotionSpeed(0f);
                return;
            }

            if (!_agent.enabled) _agent.enabled = true;

            switch (next)
            {
                case HumanNpcState.Idle:
                    if (_agent.isOnNavMesh) _agent.ResetPath();
                    _stateTimer = Random.Range(2.5f, 5.5f);
                    break;

                case HumanNpcState.Observe:
                    if (_agent.isOnNavMesh) _agent.ResetPath();
                    _stateTimer = Random.Range(2.5f, 4.8f);
                    _observeTargetYaw = transform.eulerAngles.y + Random.Range(-70f, 70f);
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
                var player = Object.FindFirstObjectByType<FirstPersonController>();
                if (player != null) _playerTransform = player.transform;
            }

            // Staggered hazard perception
            bool forceSensor = _state == HumanNpcState.FollowPlayer || _state == HumanNpcState.Flee;
            if (_sensor != null && _sensor.ShouldTickNow(_playerTransform, forceSensor) && config.fleeFromDanger)
            {
                if (_sensor.TryFindNearestAlligator(config.detectionRadius, out var gator))
                {
                    TriggerFleeFrom(gator.transform.position);
                }
                else if (_sensor.TryFindNearestFire(7.5f, out Vector3 firePos))
                {
                    TriggerFleeFrom(firePos);
                }
            }

            TickCurrentState();

            float speed = (_agent != null && _agent.enabled) ? _agent.velocity.magnitude : 0f;
            _anim?.SetLocomotionSpeed(speed);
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
                            _stateTimer = Random.Range(2.5f, 4.8f);
                    }
                    break;

                case HumanNpcState.MoveToPoint:
                    if (_agent != null && _agent.isOnNavMesh && !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.15f)
                        EnterState(HumanNpcState.Observe);
                    break;

                case HumanNpcState.PatrolWaypoints:
                    if (_agent == null || !_agent.isOnNavMesh) break;
                    if (!_agent.pathPending && (_agent.remainingDistance <= _agent.stoppingDistance + 0.2f || _agent.pathStatus == NavMeshPathStatus.PathInvalid))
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
