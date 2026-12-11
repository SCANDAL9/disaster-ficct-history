using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Interaction.NPC
{
    public enum AlligatorState
    {
        Idle,
        Wander,
        Chase,
        Attack,
        Sedated,
        Carried,
        Dead
    }

    /// <summary>
    /// Autonomous alligator creature controller.
    /// Supports zone wandering, line-of-sight target detection (player & human NPCs),
    /// NavMesh chase with abandon timeout, cooldown-gated bite attacks,
    /// non-lethal tranquilization (Sedated), and physical pickup/carry/drop.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(NpcHealth))]
    [RequireComponent(typeof(NpcSensor))]
    [RequireComponent(typeof(NpcAnimationBridge))]
    public sealed class AlligatorController : MonoBehaviour, IInteractable, IItemUseTarget
    {
        public static readonly List<AlligatorController> ActiveAlligators = new List<AlligatorController>();

        [Header("Alligator Tuning")]
        [SerializeField] private string displayName = "Caimán del Laboratorio";
        [SerializeField] private float maxHealth = 180f;
        [SerializeField] private float wanderSpeed = 2.0f;
        [SerializeField] private float chaseSpeed = 4.9f;
        [SerializeField] private float wanderRadius = 12f;
        [SerializeField] private float detectionRadius = 15f;
        [SerializeField] private float maxChaseDistance = 24f;
        [SerializeField] private float loseSightTimeout = 5.0f;
        [SerializeField] private float attackRange = 2.25f;
        [SerializeField] private float attackDamage = 22f;
        [SerializeField] private float attackCooldown = 1.6f;

        private NavMeshAgent _agent;
        private NpcHealth _health;
        private NpcSensor _sensor;
        private NpcAnimationBridge _anim;
        private Collider _collider;
        private AudioSource _audio;
        private AudioClip _biteClip;

        private Transform _visualRoot;
        private Transform[] _legs;
        private Transform _tailPivot;
        private Transform _jawPivot;

        private AlligatorState _state = AlligatorState.Wander;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;

        private Transform _targetTransform;
        private IDamageable _targetDamageable;
        private float _stateTimer;
        private float _timeWithoutSight;
        private float _lastAttackTime = -10f;
        private float _jawOpenTimer;
        private float _gaitPhase;

        public AlligatorState CurrentState => _state;
        public bool IsThreatening => _state == AlligatorState.Wander || _state == AlligatorState.Chase || _state == AlligatorState.Attack;
        public bool IsSedated => _state == AlligatorState.Sedated;
        public bool IsCarried => _state == AlligatorState.Carried;

        public string PromptLabel
        {
            get
            {
                if (_state == AlligatorState.Dead) return $"{displayName} (Muerto)";
                if (_state == AlligatorState.Sedated) return $"<b>[E] Recoger {displayName}</b> (Dormido)";
                if (_state == AlligatorState.Carried) return string.Empty;
                return $"<b>[Clic Izq] Usar Tranquilizante</b> en {displayName}";
            }
        }

        public string UsePromptLabel => IsThreatening ? $"[Clic Izq] Tranquilizar a {displayName}" : string.Empty;

        private void OnEnable()
        {
            if (!ActiveAlligators.Contains(this))
                ActiveAlligators.Add(this);
        }

        private void OnDisable()
        {
            ActiveAlligators.Remove(this);
        }

        private bool _eventsBound;

        private void Awake()
        {
            EnsureInitialized();
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            EnterState(AlligatorState.Wander);
        }

        private void EnsureInitialized()
        {
            if (_agent == null) _agent = GetComponent<NavMeshAgent>();
            if (_health == null) _health = GetComponent<NpcHealth>();
            if (_sensor == null) _sensor = GetComponent<NpcSensor>();
            if (_anim == null) _anim = GetComponent<NpcAnimationBridge>();
            if (_collider == null) _collider = GetComponent<Collider>();

            ConfigureAgent();
            EnsureVisual();
            EnsureAudio();

            if (_health != null && !_eventsBound)
            {
                _eventsBound = true;
                _health.Configure(maxHealth);
                _health.OnDied += HandleDied;
            }
        }

        private void ConfigureAgent()
        {
            if (_agent == null) return;
            _agent.radius = 0.55f;
            _agent.height = 0.75f;
            _agent.speed = wanderSpeed;
            _agent.angularSpeed = 240f;
            _agent.acceleration = 12f;
            _agent.stoppingDistance = 1.4f;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        }

        private void EnsureVisual()
        {
            var existing = transform.Find("VisualRoot");
            if (existing == null)
            {
                var vr = AlligatorVisual.CreateModel(transform, out _legs, out _tailPivot, out _jawPivot);
                _visualRoot = vr.transform;
            }
            else
            {
                _visualRoot = existing;
            }
            _anim.BindVisual(_visualRoot, GetComponentInChildren<Animator>(true));
        }

        private void EnsureAudio()
        {
            _audio = GetComponent<AudioSource>();
            if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0.85f;
            _audio.minDistance = 2f;
            _audio.maxDistance = 25f;
            _biteClip = BuildGrowlClip();
        }

        public void SetHome(Vector3 pos, Quaternion rot)
        {
            EnsureInitialized();
            _homePosition = pos;
            _homeRotation = rot;
            transform.position = pos;
            transform.rotation = rot;
        }

        public void ResetAlligator()
        {
            transform.SetParent(null, true);
            transform.localScale = Vector3.one;
            _health?.ResetNpc();
            _anim?.SetSedated(false);
            if (_collider != null) _collider.enabled = true;
            if (_agent != null)
            {
                _agent.enabled = true;
                if (_agent.isOnNavMesh)
                {
                    _agent.Warp(_homePosition);
                    _agent.ResetPath();
                }
            }
            transform.position = _homePosition;
            transform.rotation = _homeRotation;
            _targetTransform = null;
            _targetDamageable = null;
            EnterState(AlligatorState.Wander);
        }

        public void Interact(GameObject interactor)
        {
            if (interactor == null) return;
            var inv = interactor.GetComponent<PlayerInventory>();

            if (_state == AlligatorState.Sedated)
            {
                var carry = interactor.GetComponent<AlligatorCarryController>() ?? interactor.AddComponent<AlligatorCarryController>();
                if (carry.PickUp(this))
                    inv?.Notify($"Cargando a {displayName}. Pulsa [Q] para depositarlo.", false);
                return;
            }

            if (IsThreatening)
            {
                if (inv != null && inv.HasItem("tranquilizante"))
                    inv.Notify("Selecciona el Tranquilizante y haz Clic Izquierdo para dormir al caimán.", false);
                else
                    inv?.Notify("¡Peligro! Necesitas el Tranquilizante para neutralizar al caimán.", true);
            }
        }

        public bool TryUseItem(GameObject interactor, InventoryItemDefinition item, out string feedbackMessage)
        {
            if (_state == AlligatorState.Dead)
            {
                feedbackMessage = $"{displayName} está muerto.";
                return false;
            }
            if (_state == AlligatorState.Sedated || _state == AlligatorState.Carried)
            {
                feedbackMessage = $"{displayName} ya está dormido.";
                return false;
            }
            if (item == null || item.ItemId != "tranquilizante")
            {
                feedbackMessage = item == null
                    ? "Necesitas el Tranquilizante ficticio."
                    : $"{item.DisplayName} no sirve para dormir al caimán.";
                return false;
            }

            var inv = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
            if (inv != null && item.Category == InventoryItemCategory.Consumable)
                inv.ConsumeItem(item.ItemId, 1);

            Sedate();
            feedbackMessage = $"{displayName} tranquilizado y dormido. Acércate y pulsa [E] para transportarlo.";
            return true;
        }

        public void Sedate()
        {
            EnsureInitialized();
            if (_state == AlligatorState.Dead) return;
            _targetTransform = null;
            _targetDamageable = null;
            EnterState(AlligatorState.Sedated);
        }

        public void OnPickedUp(Transform carryAnchor)
        {
            EnterState(AlligatorState.Carried);
            if (_collider != null) _collider.enabled = false;
            if (_agent != null) _agent.enabled = false;
            transform.SetParent(carryAnchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        public void OnDroppedAt(Vector3 groundPosition)
        {
            transform.SetParent(null, true);
            transform.position = groundPosition + Vector3.up * 0.08f;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (_collider != null) _collider.enabled = true;
            EnterState(AlligatorState.Sedated);
        }

        private void HandleDied()
        {
            EnterState(AlligatorState.Dead);
        }

        private void EnterState(AlligatorState next)
        {
            _state = next;
            _stateTimer = 0f;
            _timeWithoutSight = 0f;

            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                if (next == AlligatorState.Idle || next == AlligatorState.Sedated || next == AlligatorState.Dead)
                    _agent.ResetPath();
            }

            if (next == AlligatorState.Sedated)
            {
                if (_agent != null) _agent.enabled = false;
                _anim?.SetSedated(true);
                _anim?.SetLocomotionSpeed(0f);
            }
            else if (next == AlligatorState.Dead)
            {
                if (_agent != null) _agent.enabled = false;
                if (_collider != null) _collider.enabled = false;
                _anim?.SetLocomotionSpeed(0f);
            }
            else if (next == AlligatorState.Wander)
            {
                _anim?.SetSedated(false);
                if (_agent != null)
                {
                    _agent.enabled = true;
                    _agent.speed = wanderSpeed;
                    _agent.stoppingDistance = 1.0f;
                    PickWanderDestination();
                }
            }
            else if (next == AlligatorState.Chase)
            {
                if (_agent != null)
                {
                    _agent.enabled = true;
                    _agent.speed = chaseSpeed;
                    _agent.stoppingDistance = 1.5f;
                }
            }
        }

        private void Update()
        {
            if (_state == AlligatorState.Dead || _state == AlligatorState.Sedated || _state == AlligatorState.Carried)
                return;

            var player = Object.FindFirstObjectByType<FirstPersonController>();
            Transform playerTf = player != null ? player.transform : null;

            if (_sensor != null && _sensor.ShouldTickNow(playerTf, _state == AlligatorState.Chase || _state == AlligatorState.Attack))
            {
                if (_state == AlligatorState.Idle || _state == AlligatorState.Wander)
                    ScanForTargets(player);
            }

            TickState();
            AnimateProvisionalQuadruped();
        }

        private void ScanForTargets(FirstPersonController player)
        {
            Transform bestTf = null;
            IDamageable bestDmg = null;
            float bestDistSq = detectionRadius * detectionRadius;

            if (player != null && !player.IsInVehicle && player.Health != null && !player.Health.IsDead)
            {
                float sq = (player.transform.position - transform.position).sqrMagnitude;
                if (sq <= bestDistSq && _sensor.HasLineOfSight(player.transform.position + Vector3.up * 1.0f, player.transform))
                {
                    bestDistSq = sq;
                    bestTf = player.transform;
                    bestDmg = player.Health;
                }
            }

            var npcs = NpcHealth.ActiveNpcs;
            for (int i = 0; i < npcs.Count; i++)
            {
                var npc = npcs[i];
                if (npc == null || npc.IsDead || npc.gameObject == gameObject) continue;
                if (npc.GetComponent<HumanNpcController>() == null) continue;

                float sq = (npc.transform.position - transform.position).sqrMagnitude;
                if (sq < bestDistSq && _sensor.HasLineOfSight(npc.transform.position + Vector3.up * 1.0f, npc.transform))
                {
                    bestDistSq = sq;
                    bestTf = npc.transform;
                    bestDmg = npc;
                }
            }

            if (bestTf != null)
            {
                _targetTransform = bestTf;
                _targetDamageable = bestDmg;
                EnterState(AlligatorState.Chase);
            }
        }

        private void TickState()
        {
            switch (_state)
            {
                case AlligatorState.Idle:
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f)
                        EnterState(AlligatorState.Wander);
                    break;

                case AlligatorState.Wander:
                    if (_agent != null && _agent.isOnNavMesh && !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.35f)
                    {
                        _state = AlligatorState.Idle;
                        _stateTimer = Random.Range(1.5f, 3.5f);
                    }
                    break;

                case AlligatorState.Chase:
                case AlligatorState.Attack:
                    if (_targetTransform == null || _targetDamageable == null || _targetDamageable.IsDead)
                    {
                        _targetTransform = null;
                        _targetDamageable = null;
                        EnterState(AlligatorState.Wander);
                        return;
                    }

                    var targetFpc = _targetTransform.GetComponent<FirstPersonController>();
                    if (targetFpc != null && targetFpc.IsInVehicle)
                    {
                        _targetTransform = null;
                        _targetDamageable = null;
                        EnterState(AlligatorState.Wander);
                        return;
                    }

                    float distToTarget = Vector3.Distance(transform.position, _targetTransform.position);
                    float distFromHome = Vector3.Distance(transform.position, _homePosition);
                    bool hasLoS = _sensor != null && _sensor.HasLineOfSight(_targetTransform.position + Vector3.up * 1.0f, _targetTransform);

                    if (hasLoS) _timeWithoutSight = 0f;
                    else _timeWithoutSight += Time.deltaTime;

                    if (_timeWithoutSight >= loseSightTimeout || distFromHome > maxChaseDistance)
                    {
                        _targetTransform = null;
                        _targetDamageable = null;
                        EnterState(AlligatorState.Wander);
                        return;
                    }

                    if (distToTarget <= attackRange && hasLoS)
                    {
                        _state = AlligatorState.Attack;
                        if (_agent != null && _agent.isOnNavMesh) _agent.ResetPath();
                        Vector3 look = _targetTransform.position - transform.position;
                        look.y = 0f;
                        if (look.sqrMagnitude > 0.01f)
                            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 8f);

                        if (Time.time - _lastAttackTime >= attackCooldown)
                        {
                            _lastAttackTime = Time.time;
                            _jawOpenTimer = 0.35f;
                            _anim?.TriggerAttack();
                            if (_audio != null && _biteClip != null)
                                _audio.PlayOneShot(_biteClip, 0.75f);
                            _targetDamageable.TakeDamage(attackDamage, DamageType.Creature, transform.position, "Mordida de caimán");
                        }
                    }
                    else
                    {
                        _state = AlligatorState.Chase;
                        if (_agent != null && _agent.isOnNavMesh)
                            _agent.SetDestination(_targetTransform.position);
                    }
                    break;
            }
        }

        private void PickWanderDestination()
        {
            if (_agent == null || !_agent.isOnNavMesh) return;
            for (int i = 0; i < 4; i++)
            {
                Vector2 rnd = Random.insideUnitCircle * wanderRadius;
                Vector3 candidate = _homePosition + new Vector3(rnd.x, 0f, rnd.y);
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                {
                    _agent.SetDestination(hit.position);
                    return;
                }
            }
        }

        private void AnimateProvisionalQuadruped()
        {
            float speed = (_agent != null && _agent.enabled) ? _agent.velocity.magnitude : 0f;
            _anim?.SetLocomotionSpeed(speed);

            if (speed > 0.1f)
            {
                _gaitPhase += Time.deltaTime * speed * 4.2f;
                float swing = Mathf.Sin(_gaitPhase) * 24f;
                if (_legs != null && _legs.Length == 4)
                {
                    _legs[0].localRotation = Quaternion.Euler(swing, 0f, 0f);
                    _legs[1].localRotation = Quaternion.Euler(-swing, 0f, 0f);
                    _legs[2].localRotation = Quaternion.Euler(-swing, 0f, 0f);
                    _legs[3].localRotation = Quaternion.Euler(swing, 0f, 0f);
                }
                if (_tailPivot != null)
                    _tailPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(_gaitPhase * 0.7f) * 14f, 0f);
            }

            if (_jawPivot != null)
            {
                if (_jawOpenTimer > 0f)
                {
                    _jawOpenTimer -= Time.deltaTime;
                    _jawPivot.localRotation = Quaternion.Euler(28f, 0f, 0f);
                }
                else
                {
                    _jawPivot.localRotation = Quaternion.Slerp(_jawPivot.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                }
            }
        }

        private static AudioClip BuildGrowlClip()
        {
            int sr = 22050;
            int samples = Mathf.RoundToInt(sr * 0.35f);
            float[] data = new float[samples];
            var rng = new System.Random(909);
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                phase += (2f * Mathf.PI * Mathf.Lerp(110f, 65f, t)) / sr;
                float env = Mathf.Sin(t * Mathf.PI);
                float noise = (float)rng.NextDouble() * 2f - 1f;
                data[i] = (Mathf.Sin(phase) * 0.65f + noise * 0.35f) * env * 0.65f;
            }
            var clip = AudioClip.Create("AlligatorGrowl", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
