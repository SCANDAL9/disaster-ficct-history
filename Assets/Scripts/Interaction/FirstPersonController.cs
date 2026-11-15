using UnityEngine;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// First-person explorer for inspecting Módulo 236 (exterior, 5 interior floors,
    /// balconies, 2 elevators, classrooms, and 4th-floor computer labs).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5.2f;
        [SerializeField] private float sprintSpeed = 9.0f;
        [SerializeField] private float jumpSpeed = 5.0f;
        [SerializeField] private float gravity = 18.0f;
        [SerializeField] private float mouseSensitivity = 2.2f;

        [Header("Interaction")]
        [SerializeField] private float interactDistance = 3.2f;

        private CharacterController _controller;
        private Camera _cam;
        private Light _flashlight;
        private float _pitch;
        private float _verticalVelocity;
        private bool _cursorLocked = true;
        private string _activePrompt = "";
        private bool _showHelp = true;

        private DoorController _targetDoor;
        private ElevatorButtonInteractable _targetElevatorBtn;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _cam = GetComponentInChildren<Camera>();
            if (_cam != null)
            {
                _flashlight = _cam.GetComponentInChildren<Light>();
                if (_flashlight != null) _flashlight.enabled = false;
            }
            SetCursorLock(true);
        }

        private void Update()
        {
            HandleCursorLockToggle();
            if (_cursorLocked) HandleLook();
            HandleMovement();
            HandleInteractionRaycast();
            HandleShortcuts();
        }

        private void HandleCursorLockToggle()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                SetCursorLock(false);
            else if (!_cursorLocked && Input.GetMouseButtonDown(0))
                SetCursorLock(true);
        }

        private void SetCursorLock(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void HandleLook()
        {
            float mx = Input.GetAxis("Mouse X") * mouseSensitivity;
            float my = Input.GetAxis("Mouse Y") * mouseSensitivity;

            transform.Rotate(Vector3.up * mx);
            _pitch = Mathf.Clamp(_pitch - my, -85f, 85f);
            if (_cam != null)
                _cam.transform.localEulerAngles = new Vector3(_pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            float moveX = Input.GetAxisRaw("Horizontal");
            float moveZ = Input.GetAxisRaw("Vertical");
            Vector3 move = (transform.right * moveX + transform.forward * moveZ).normalized;
            float speed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : walkSpeed;

            if (_controller.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
                if (Input.GetButtonDown("Jump"))
                    _verticalVelocity = jumpSpeed;
            }
            _verticalVelocity -= gravity * Time.deltaTime;

            Vector3 velocity = move * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        private void HandleInteractionRaycast()
        {
            _targetDoor = null;
            _targetElevatorBtn = null;
            _activePrompt = "";

            if (_cam == null) return;
            Ray ray = new Ray(_cam.transform.position, _cam.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
            {
                _targetDoor = hit.collider.GetComponentInParent<DoorController>();
                if (_targetDoor != null)
                {
                    _activePrompt = _targetDoor.PromptLabel;
                }
                else
                {
                    _targetElevatorBtn = hit.collider.GetComponentInParent<ElevatorButtonInteractable>();
                    if (_targetElevatorBtn != null)
                        _activePrompt = _targetElevatorBtn.PromptLabel;
                }
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                if (_targetDoor != null) _targetDoor.Toggle();
                else if (_targetElevatorBtn != null) _targetElevatorBtn.Activate();
            }
        }

        private void HandleShortcuts()
        {
            if (Input.GetKeyDown(KeyCode.F) && _flashlight != null)
                _flashlight.enabled = !_flashlight.enabled;

            if (Input.GetKeyDown(KeyCode.H))
                _showHelp = !_showHelp;

            // Quick floor teleport for architectural inspection (0 = PB, 1..4 = Floors 1..4, 5 = Exterior)
            for (int f = 0; f <= 4; f++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha0 + f))
                    TeleportTo(new Vector3(0f, BuildingSpec.FloorY(f) + 1.1f, 7.2f));
            }
            if (Input.GetKeyDown(KeyCode.Alpha5))
                TeleportTo(new Vector3(14.5f, 1.2f, -13.5f));
        }

        private void TeleportTo(Vector3 pos)
        {
            _controller.enabled = false;
            transform.position = pos;
            _verticalVelocity = 0f;
            _controller.enabled = true;
        }

        private void OnGUI()
        {
            int currentFloor = Mathf.Clamp(Mathf.FloorToInt((transform.position.y + 0.5f) / BuildingSpec.FloorHeight), 0, 4);
            string floorLabel = currentFloor == 0 ? "Planta Baja (0)" : $"Piso {currentFloor}";
            if (transform.position.z < 0f || Mathf.Abs(transform.position.x) > BuildingSpec.HalfWidth)
                floorLabel = "Exterior (Campus / Parqueo / Plaza)";

            GUI.Box(new Rect(14, 14, 340, _showHelp ? 132 : 34), "");
            GUI.Label(new Rect(24, 20, 320, 24), $"<b>Módulo 236 - FICCT (UAGRM)</b> | {floorLabel}");

            if (_showHelp)
            {
                GUI.Label(new Rect(24, 46, 320, 92),
                    "WASD: Mover | Shift: Correr | Espacio: Saltar\n" +
                    "E: Puertas / Ascensores | F: Linterna | H: Ocultar\n" +
                    "Teclas 0-4: Ir directo a Planta 0..4 | 5: Vista Exterior\n" +
                    "Click: Capturar ratón | Esc: Liberar ratón");
            }

            // Center crosshair
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.Box(new Rect(cx - 2f, cy - 2f, 4f, 4f), "");

            if (!string.IsNullOrEmpty(_activePrompt))
            {
                GUI.Box(new Rect(cx - 160f, cy + 22f, 320f, 30f), _activePrompt);
            }
        }
    }
}
