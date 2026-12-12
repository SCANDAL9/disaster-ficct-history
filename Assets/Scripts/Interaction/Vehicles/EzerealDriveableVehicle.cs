using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using Ezereal;
using FicctModulo236.Destruction;
using FicctModulo236.Interaction.NPC;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Connects the Ezereal Car Controller asset to the FICCT campus interaction architecture.
    /// Implements IInteractable for seamless prompt display and E-key boarding/exit with FirstPersonController.
    /// Manages Cinemachine camera hierarchy and input arbitration to prevent input or audio listener conflicts.
    /// </summary>
    [DisallowMultipleComponent]
    public class EzerealDriveableVehicle : MonoBehaviour, IInteractable
    {
        [Header("Seat & Exit Offsets")]
        [SerializeField] private Vector3 driverSeatLocalPos = new Vector3(-0.42f, -0.05f, 0.08f);
        [SerializeField] private Vector3 exitOffsetLocal = new Vector3(-2.2f, 0.10f, 0.0f);
        [SerializeField] private string vehicleDisplayName = "Camioneta Eléctrica";

        [Header("Internal References")]
        [SerializeField] private EzerealCarController carController;
        [SerializeField] private PlayerInput vehiclePlayerInput;
        [SerializeField] private GameObject overlayCanvas;
        [SerializeField] private GameObject camerasRoot;
        [SerializeField] private CinemachineCamera[] vehicleCameras;

        private FirstPersonController _driver;
        private bool _isBeingDriven;
        private int _enterFrame = -1;
        private Collider[] _vehicleColliders;
        private NavMeshObstacle _navObstacle;
        private readonly Dictionary<IDamageable, float> _runOverCooldowns = new Dictionary<IDamageable, float>();
        private static readonly List<EzerealDriveableVehicle> ActiveVehicles = new List<EzerealDriveableVehicle>();

        [Header("NPC Collision & Run-Over")]
        [SerializeField] private float minRunOverSpeed = 3.2f;
        [SerializeField] private float lethalRunOverSpeed = 8.5f;

        public bool IsBeingDriven => _isBeingDriven;
        public string VehicleDisplayName => vehicleDisplayName;
        public EzerealCarController CarController => carController;
        public FirstPersonController Driver => _driver;
        public GameObject CamerasRoot => camerasRoot;

        public string PromptLabel => _isBeingDriven
            ? string.Empty
            : $"<b>[F] Conducir {vehicleDisplayName}</b>";

        private void OnEnable()
        {
            if (!ActiveVehicles.Contains(this))
                ActiveVehicles.Add(this);
        }

        private void OnDisable()
        {
            ActiveVehicles.Remove(this);
        }

        private void Awake()
        {
            ResolveReferences();
            SetUnoccupiedState();
            SetupNavMeshObstacleAndNpcCollision();
        }

        private void Start()
        {
            IgnoreAllExistingNpcColliders();
        }

        private void FixedUpdate()
        {
            if (carController == null || carController.vehicleRB == null) return;
            float speed = carController.vehicleRB.linearVelocity.magnitude;
            if (speed >= minRunOverSpeed)
                ProcessRunOverStep(speed, carController.vehicleRB.transform);
        }

        public static void IgnoreColliderWithAllVehicles(Collider npcCollider)
        {
            if (npcCollider == null) return;
            for (int i = 0; i < ActiveVehicles.Count; i++)
            {
                var v = ActiveVehicles[i];
                if (v != null) v.IgnoreNpcCollider(npcCollider);
            }
        }

        public void IgnoreNpcCollider(Collider npcCollider)
        {
            if (npcCollider == null) return;
            if (_vehicleColliders == null || _vehicleColliders.Length == 0)
                _vehicleColliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < _vehicleColliders.Length; i++)
            {
                var vc = _vehicleColliders[i];
                if (vc != null && vc != npcCollider && !vc.isTrigger)
                    Physics.IgnoreCollision(vc, npcCollider, true);
            }
        }

        public void SetupNavMeshObstacleAndNpcCollision()
        {
            _vehicleColliders = GetComponentsInChildren<Collider>(true);
            Transform host = carController != null && carController.vehicleRB != null
                ? carController.vehicleRB.transform
                : transform;

            var nav = host.GetComponent<NavMeshObstacle>();
            if (nav == null) nav = host.gameObject.AddComponent<NavMeshObstacle>();
            _navObstacle = nav;
            _navObstacle.shape = NavMeshObstacleShape.Box;
            _navObstacle.center = new Vector3(0f, 1.0f, 0f);
            _navObstacle.size = new Vector3(2.25f, 2.0f, 5.15f);
            _navObstacle.carving = true;
            _navObstacle.carveOnlyStationary = true;
            _navObstacle.carvingMoveThreshold = 0.25f;

            IgnoreAllExistingNpcColliders();
        }

        private void IgnoreAllExistingNpcColliders()
        {
            foreach (var npc in FindObjectsByType<HumanNpcController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (npc == null) continue;
                var col = npc.GetComponent<Collider>();
                if (col != null) IgnoreNpcCollider(col);
            }
            foreach (var gator in FindObjectsByType<AlligatorController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (gator == null) continue;
                var col = gator.GetComponent<Collider>();
                if (col != null) IgnoreNpcCollider(col);
            }
        }

        public int ProcessRunOverStep(float speed, Transform vehicleFrame)
        {
            if (vehicleFrame == null || speed < minRunOverSpeed) return 0;

            Vector3 worldCenter = vehicleFrame.TransformPoint(new Vector3(0f, 1.05f, 0f));
            Vector3 halfExtents = new Vector3(1.15f, 0.95f, 2.65f);
            Collider[] hits = Physics.OverlapBox(worldCenter, halfExtents, vehicleFrame.rotation, ~0, QueryTriggerInteraction.Collide);

            int hitCount = 0;
            float now = Time.time;
            float damage = speed >= lethalRunOverSpeed ? 150f : speed * 14f;

            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i];
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (_driver != null && c.transform.IsChildOf(_driver.transform)) continue;

                var dmg = c.GetComponentInParent<IDamageable>();
                if (dmg == null || dmg.IsDead) continue;
                if (dmg is PlayerHealth) continue;

                if (_runOverCooldowns.TryGetValue(dmg, out float nextTime) && now < nextTime)
                    continue;
                _runOverCooldowns[dmg] = now + 0.65f;

                Vector3 hitPoint = c.ClosestPoint(worldCenter);
                if (dmg.TakeDamage(damage, DamageType.Generic, hitPoint, $"Atropello ({vehicleDisplayName})"))
                {
                    hitCount++;
                    var synth = FindFirstObjectByType<DestructionAudioSynthesizer>();
                    synth?.PlayDebrisImpact(hitPoint, 65f, speed);
                    var vfx = FindFirstObjectByType<DestructionVfxController>();
                    vfx?.SpawnDebrisImpactDust(hitPoint, 0.85f);
                }
            }

            return hitCount;
        }

        public void ResolveReferences()
        {
            if (carController == null)
                carController = GetComponentInChildren<EzerealCarController>(true);

            if (vehiclePlayerInput == null)
                vehiclePlayerInput = GetComponentInChildren<PlayerInput>(true);

            if (overlayCanvas == null)
            {
                var canvasTr = transform.Find("Overlay Canvas");
                if (canvasTr != null)
                    overlayCanvas = canvasTr.gameObject;
            }

            if (camerasRoot == null)
            {
                var camsTr = transform.Find("Cameras");
                if (camsTr != null)
                    camerasRoot = camsTr.gameObject;
            }

            if (vehicleCameras == null || vehicleCameras.Length == 0)
            {
                if (camerasRoot != null)
                    vehicleCameras = camerasRoot.GetComponentsInChildren<CinemachineCamera>(true);
            }
        }

        public void SetUnoccupiedState()
        {
            _isBeingDriven = false;
            _driver = null;

            if (vehiclePlayerInput != null)
                vehiclePlayerInput.enabled = false;

            if (overlayCanvas != null)
                overlayCanvas.SetActive(false);

            if (camerasRoot != null)
                camerasRoot.SetActive(false);

            if (carController != null && carController.vehicleRB != null)
            {
                carController.vehicleRB.linearVelocity = Vector3.zero;
                carController.vehicleRB.angularVelocity = Vector3.zero;
            }
        }

        private void Update()
        {
            if (_isBeingDriven && Time.frameCount > _enterFrame)
            {
                if (_driver != null && _driver.HUD != null && _driver.HUD.IsSettingsOpen)
                    return;

                bool exitPressed = (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                    || Input.GetKeyDown(KeyCode.F);
                if (exitPressed)
                {
                    Exit();
                    return;
                }

                bool respawnPressed = (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                    || Input.GetKeyDown(KeyCode.R);
                if (respawnPressed)
                {
                    var driverRef = _driver;
                    Exit();
                    if (driverRef != null)
                        driverRef.RespawnAtParking();
                }
            }
        }

        public void Interact(GameObject interactor)
        {
            if (_isBeingDriven || interactor == null) return;

            var player = interactor.GetComponent<FirstPersonController>();
            if (player != null)
            {
                Enter(player);
            }
        }

        public void Enter(FirstPersonController player)
        {
            if (player == null || _isBeingDriven) return;

            ResolveReferences();
            _driver = player;
            _isBeingDriven = true;
            _enterFrame = Time.frameCount;

            // 1. Position and seat driver inside the vehicle Rigidbody frame
            var seatParent = carController != null && carController.vehicleRB != null ? carController.vehicleRB.transform : transform;
            player.SetInVehicle(true, seatParent, driverSeatLocalPos);

            // 2. Enable vehicle inputs
            if (vehiclePlayerInput != null)
                vehiclePlayerInput.enabled = true;

            // 3. Activate vehicle camera rig and configure active chase camera view
            if (camerasRoot != null)
                camerasRoot.SetActive(true);

            var camCtrl = GetComponentInChildren<EzerealCameraController>(true);
            if (camCtrl != null)
            {
                camCtrl.ResolveCameras();
                camCtrl.SetCameraView(CameraViews.close);
            }

            // 4. Show vehicle overlay dashboard
            if (overlayCanvas != null)
                overlayCanvas.SetActive(true);

            if (carController != null)
                carController.isStarted = true;
        }

        public void Exit()
        {
            if (!_isBeingDriven || _driver == null) return;

            ResolveReferences();

            var refTr = carController != null && carController.vehicleRB != null ? carController.vehicleRB.transform : transform;
            var driverRef = _driver;

            // 1. Detach driver and reset vehicle state first so player isn't parented during placement
            SetUnoccupiedState();
            driverRef.SetInVehicle(false, null);

            // 2. Calculate safe exit position (try driver side, fallback to passenger side if blocked)
            Vector3 exitPos = FindSafeExitPosition(refTr, driverRef.transform, exitOffsetLocal);
            if (!IsExitSpotClear(exitPos, driverRef.transform))
            {
                Vector3 rightOffset = new Vector3(-exitOffsetLocal.x, exitOffsetLocal.y, exitOffsetLocal.z);
                Vector3 rightPos = FindSafeExitPosition(refTr, driverRef.transform, rightOffset);
                if (IsExitSpotClear(rightPos, driverRef.transform))
                    exitPos = rightPos;
            }

            // 3. Place driver on ground facing away from the vehicle
            driverRef.TeleportTo(exitPos);
            driverRef.transform.rotation = Quaternion.Euler(0f, refTr.eulerAngles.y - 90f, 0f);
            if (driverRef.ViewController != null)
            {
                driverRef.ViewController.Yaw = driverRef.transform.eulerAngles.y;
                driverRef.ViewController.Pitch = 0f;
            }
        }

        private Vector3 FindSafeExitPosition(Transform refTr, Transform driverTr, Vector3 localOffset)
        {
            Vector3 candidate = refTr.TransformPoint(localOffset);
            RaycastHit[] hits = Physics.RaycastAll(candidate + Vector3.up * 2.5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            bool found = false;
            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.collider.transform.IsChildOf(transform) || hit.collider.transform.IsChildOf(driverTr)) continue;
                if (hit.point.y > bestY)
                {
                    bestY = hit.point.y;
                    found = true;
                }
            }
            if (found)
                candidate.y = bestY + 0.1f;
            return candidate;
        }

        private bool IsExitSpotClear(Vector3 pos, Transform driverTr)
        {
            Collider[] overlaps = Physics.OverlapSphere(pos + Vector3.up * 1.0f, 0.35f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var col in overlaps)
            {
                if (col == null) continue;
                if (col.transform.IsChildOf(transform) || col.transform.IsChildOf(driverTr)) continue;
                return false;
            }
            return true;
        }
    }
}
