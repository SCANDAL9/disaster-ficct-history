using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using Ezereal;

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

        public bool IsBeingDriven => _isBeingDriven;
        public string VehicleDisplayName => vehicleDisplayName;
        public EzerealCarController CarController => carController;
        public FirstPersonController Driver => _driver;
        public GameObject CamerasRoot => camerasRoot;

        public string PromptLabel => _isBeingDriven
            ? string.Empty
            : $"<b>[F] Conducir {vehicleDisplayName}</b>";

        private void Awake()
        {
            ResolveReferences();
            SetUnoccupiedState();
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
                if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                {
                    Exit();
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

            // 1. Calculate safe exit position on driver's side relative to active vehicle position
            var refTr = carController != null && carController.vehicleRB != null ? carController.vehicleRB.transform : transform;
            Vector3 exitPos = refTr.TransformPoint(exitOffsetLocal);
            if (Physics.Raycast(exitPos + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f))
            {
                exitPos = hit.point + Vector3.up * 0.1f;
            }

            // 2. Return driver to ground and reactivate player locomotion
            var driverRef = _driver;
            driverRef.transform.position = exitPos;
            driverRef.transform.rotation = Quaternion.Euler(0f, refTr.eulerAngles.y - 90f, 0f);
            driverRef.SetInVehicle(false, null);

            // 3. Reset vehicle inputs and cameras
            SetUnoccupiedState();
        }
    }
}
