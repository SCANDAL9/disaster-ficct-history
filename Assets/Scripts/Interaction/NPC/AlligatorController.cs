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
        [SerializeField] private float maxChaseDistance = 38f;
        [SerializeField] private float loseSightTimeout = 5.0f;
        [SerializeField] private float attackRange = 2.25f;
        [SerializeField] private float attackDamage = 22f;
        [SerializeField] private float attackCooldown = 1.6f;

        [Header("Enclosure Cage (Optional)")]
        [SerializeField] private AlligatorCageController homeCage;

        private NavMeshAgent _agent;
        private NpcHealth _health;
        private NpcSensor _sensor;
        private NpcAnimationBridge _anim;
        private Collider _collider;
        private AudioSource _audio;
        private AudioClip _biteClip;

        private Transform _visualRoot;
        private Transform _torsoPivot;
        private Transform _headPivot;
        private Transform[] _legs;
        private Transform[] _lowerLegs;
        private Transform[] _tailSegments;
        private Transform _jawPivot;
        private float _attackLungeTimer;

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
        public AlligatorCageController HomeCage => homeCage;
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
            ResolveHomeCage();
            if (_collider != null)
                EzerealDriveableVehicle.IgnoreColliderWithAllVehicles(_collider);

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
                var rig = AlligatorVisual.CreateDetailedModel(transform);
                _visualRoot = rig.VisualRoot.transform;
                _torsoPivot = rig.TorsoPivot;
                _headPivot = rig.HeadPivot;
                _legs = rig.Legs;
                _lowerLegs = rig.LowerLegs;
                _tailSegments = rig.TailSegments;
                _jawPivot = rig.JawPivot;
            }
            else
            {
                _visualRoot = existing;
                _torsoPivot = existing.Find("TorsoPivot");
                _headPivot = _torsoPivot != null ? _torsoPivot.Find("HeadPivot") : null;
                _jawPivot = _headPivot != null ? _headPivot.Find("JawPivot") : existing.Find("JawPivot");

                var legsList = new List<Transform>();
                var lowerList = new List<Transform>();
                for (int i = 0; i < 4; i++)
                {
                    var leg = _torsoPivot != null ? _torsoPivot.Find($"Leg_{i}") : existing.Find($"Leg_{i}");
                    if (leg != null)
                    {
                        legsList.Add(leg);
                        var low = leg.Find($"LowerLeg_{i}");
                        if (low != null) lowerList.Add(low);
                    }
                }
                _legs = legsList.ToArray();
                _lowerLegs = lowerList.ToArray();

                var tailList = new List<Transform>();
                Transform cur = _torsoPivot;
                for (int s = 0; s < 3 && cur != null; s++)
                {
                    cur = cur.Find($"Tail_{s}");
                    if (cur != null) tailList.Add(cur);
                }
                _tailSegments = tailList.ToArray();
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

        public void BindHomeCage(AlligatorCageController cage)
        {
            homeCage = cage;
        }

        private void ResolveHomeCage()
        {
            if (homeCage != null) return;
            var cages = Object.FindObjectsByType<AlligatorCageController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < cages.Length; i++)
            {
                if (cages[i] != null && cages[i].ContainsPoint(transform.position))
                {
                    homeCage = cages[i];
                    return;
                }
            }
        }

        public bool IsConfinedByClosedCage()
        {
            return homeCage != null && !homeCage.IsGateOpen && homeCage.ContainsPoint(transform.position);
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
            if (_state == AlligatorState.Carried)
                return;

            if (_state == AlligatorState.Sedated || _state == AlligatorState.Dead)
            {
                AnimateProvisionalQuadruped();
                return;
            }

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
                bool confined = IsConfinedByClosedCage();
                if (!confined || homeCage.ContainsPoint(player.transform.position))
                {
                    float sq = (player.transform.position - transform.position).sqrMagnitude;
                    if (sq <= bestDistSq && _sensor.HasLineOfSight(player.transform.position + Vector3.up * 1.0f, player.transform))
                    {
                        bestDistSq = sq;
                        bestTf = player.transform;
                        bestDmg = player.Health;
                    }
                }
            }

            var npcs = NpcHealth.ActiveNpcs;
            for (int i = 0; i < npcs.Count; i++)
            {
                var npc = npcs[i];
                if (npc == null || npc.IsDead || npc.gameObject == gameObject) continue;
                if (npc.GetComponent<HumanNpcController>() == null) continue;
                if (IsConfinedByClosedCage() && !homeCage.ContainsPoint(npc.transform.position)) continue;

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

                    if (_timeWithoutSight >= loseSightTimeout || distFromHome > maxChaseDistance ||
                        (IsConfinedByClosedCage() && !homeCage.ContainsPoint(_targetTransform.position)))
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
                            _jawOpenTimer = 0.42f;
                            _attackLungeTimer = 0.25f;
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

        public Vector3 GetNextWanderCandidate()
        {
            if (IsConfinedByClosedCage())
                return homeCage.GetRandomInteriorPoint(0.95f);

            Vector2 rnd = Random.insideUnitCircle * wanderRadius;
            return _homePosition + new Vector3(rnd.x, 0f, rnd.y);
        }

        private void PickWanderDestination()
        {
            if (_agent == null || !_agent.isOnNavMesh) return;
            for (int i = 0; i < 6; i++)
            {
                Vector3 candidate = GetNextWanderCandidate();
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                {
                    if (IsConfinedByClosedCage() && !homeCage.ContainsPoint(hit.position, 0.35f))
                        continue;
                    _agent.SetDestination(hit.position);
                    return;
                }
            }
        }

        private void AnimateProvisionalQuadruped()
        {
            if (_state == AlligatorState.Sedated)
            {
                float breath = Mathf.Sin(Time.time * 1.6f) * 0.025f;
                if (_torsoPivot != null)
                {
                    _torsoPivot.localPosition = Vector3.Lerp(_torsoPivot.localPosition, new Vector3(0f, 0.14f, 0f), Time.deltaTime * 6f);
                    _torsoPivot.localScale = new Vector3(1f + breath * 0.8f, 1f + breath, 1f);
                }
                if (_headPivot != null)
                    _headPivot.localRotation = Quaternion.Slerp(_headPivot.localRotation, Quaternion.Euler(8f, 12f, -6f), Time.deltaTime * 4f);
                if (_jawPivot != null)
                    _jawPivot.localRotation = Quaternion.Slerp(_jawPivot.localRotation, Quaternion.Euler(4f, 0f, 0f), Time.deltaTime * 4f);
                return;
            }

            if (_state == AlligatorState.Dead)
            {
                if (_torsoPivot != null)
                {
                    _torsoPivot.localPosition = Vector3.Lerp(_torsoPivot.localPosition, new Vector3(0f, 0.13f, 0f), Time.deltaTime * 8f);
                    _torsoPivot.localRotation = Quaternion.Slerp(_torsoPivot.localRotation, Quaternion.Euler(0f, 0f, 145f), Time.deltaTime * 6f);
                }
                return;
            }

            if (_torsoPivot != null)
            {
                _torsoPivot.localScale = Vector3.Lerp(_torsoPivot.localScale, Vector3.one, Time.deltaTime * 8f);
                _torsoPivot.localRotation = Quaternion.Slerp(_torsoPivot.localRotation, Quaternion.identity, Time.deltaTime * 8f);
            }

            float speed = (_agent != null && _agent.enabled) ? _agent.velocity.magnitude : 0f;
            _anim?.SetLocomotionSpeed(speed);

            float lungeZ = 0f;
            if (_attackLungeTimer > 0f)
            {
                _attackLungeTimer -= Time.deltaTime;
                lungeZ = Mathf.Sin((_attackLungeTimer / 0.25f) * Mathf.PI) * 0.28f;
            }
            if (_torsoPivot != null)
            {
                float targetY = _state == AlligatorState.Chase ? 0.21f : 0.24f;
                _torsoPivot.localPosition = Vector3.Lerp(_torsoPivot.localPosition, new Vector3(0f, targetY, lungeZ), Time.deltaTime * 12f);
            }

            if (speed > 0.1f)
            {
                _gaitPhase += Time.deltaTime * speed * 4.0f;
                float swing = Mathf.Sin(_gaitPhase) * 26f;
                float kneeFlex = Mathf.Max(0f, Mathf.Cos(_gaitPhase)) * 18f;

                if (_legs != null && _legs.Length == 4)
                {
                    _legs[0].localRotation = Quaternion.Euler(swing, 0f, 0f);
                    _legs[1].localRotation = Quaternion.Euler(-swing, 0f, 0f);
                    _legs[2].localRotation = Quaternion.Euler(-swing, 0f, 0f);
                    _legs[3].localRotation = Quaternion.Euler(swing, 0f, 0f);
                }
                if (_lowerLegs != null && _lowerLegs.Length == 4)
                {
                    _lowerLegs[0].localRotation = Quaternion.Euler(-kneeFlex, 0f, 0f);
                    _lowerLegs[1].localRotation = Quaternion.Euler(kneeFlex, 0f, 0f);
                    _lowerLegs[2].localRotation = Quaternion.Euler(kneeFlex, 0f, 0f);
                    _lowerLegs[3].localRotation = Quaternion.Euler(-kneeFlex, 0f, 0f);
                }

                // S-curve undulation across 3 tail segments + counter-swaying head
                if (_tailSegments != null)
                {
                    for (int s = 0; s < _tailSegments.Length; s++)
                    {
                        if (_tailSegments[s] == null) continue;
                        float amp = 11f + s * 5f;
                        _tailSegments[s].localRotation = Quaternion.Euler(0f, Mathf.Sin(_gaitPhase * 0.85f - s * 0.85f) * amp, 0f);
                    }
                }
                if (_headPivot != null)
                    _headPivot.localRotation = Quaternion.Euler(0f, -Mathf.Sin(_gaitPhase * 0.85f) * 6f, 0f);
            }
            else if (_tailSegments != null)
            {
                // Subtle idle tail sway
                for (int s = 0; s < _tailSegments.Length; s++)
                {
                    if (_tailSegments[s] == null) continue;
                    _tailSegments[s].localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.4f - s * 0.7f) * (3.5f + s * 2f), 0f);
                }
            }

            if (_jawPivot != null)
            {
                if (_jawOpenTimer > 0f)
                {
                    _jawOpenTimer -= Time.deltaTime;
                    _jawPivot.localRotation = Quaternion.Euler(40f, 0f, 0f);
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
