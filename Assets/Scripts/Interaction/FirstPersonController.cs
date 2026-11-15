using UnityEngine;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Playable character controller (1st-person & toggleable 3rd-person with [V])
    /// supporting walking, sprinting, jumping, crouching, flashlight, and interacting
    /// with Módulo 236 doors and both elevators.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5.2f;
        [SerializeField] private float sprintSpeed = 9.2f;
        [SerializeField] private float crouchSpeed = 2.8f;
        [SerializeField] private float jumpSpeed = 5.6f;
        [SerializeField] private float gravity = 18.0f;
        [SerializeField] private float mouseSensitivity = 2.2f;

        [Header("Camera & Body")]
        [SerializeField] private float standingHeight = 1.75f;
        [SerializeField] private float crouchHeight = 1.05f;
        [SerializeField] private float thirdPersonDistance = 3.2f;
        [SerializeField] private float thirdPersonHeight = 1.85f;
        [SerializeField] private float interactDistance = 3.4f;

        [SerializeField] private GameObject characterBody;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;

        private CharacterController _controller;
        private Camera _cam;
        private Light _flashlight;
        private float _pitch;
        private float _verticalVelocity;
        private bool _cursorLocked = true;
        private bool _thirdPerson;
        private bool _crouching;
        private float _walkCycle;
        private string _activePrompt = "";
        private bool _showHelp = true;

        private DoorController _targetDoor;
        private ElevatorButtonInteractable _targetElevatorBtn;

        public void BindCharacterRig(GameObject body, Transform lArm, Transform rArm, Transform lLeg, Transform rLeg)
        {
            characterBody = body;
            leftArm = lArm;
            rightArm = rArm;
            leftLeg = lLeg;
            rightLeg = rLeg;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _cam = GetComponentInChildren<Camera>();
            if (_cam != null)
            {
                _flashlight = _cam.GetComponentInChildren<Light>();
                if (_flashlight != null) _flashlight.enabled = false;
            }
            ApplyViewMode();
            SetCursorLock(true);
        }

        private void Update()
        {
            HandleCursorLockToggle();
            if (_cursorLocked) HandleLook();
            HandleMovement();
            UpdateCameraAndAnimation();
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
            _pitch = Mathf.Clamp(_pitch - my, -82f, 82f);
        }

        private void HandleMovement()
        {
            _crouching = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
            float targetHeight = _crouching ? crouchHeight : standingHeight;
            _controller.height = Mathf.Lerp(_controller.height, targetHeight, Time.deltaTime * 10f);
            _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);

            float moveX = Input.GetAxisRaw("Horizontal");
            float moveZ = Input.GetAxisRaw("Vertical");
            Vector3 move = (transform.right * moveX + transform.forward * moveZ).normalized;

            bool sprinting = !_crouching && Input.GetKey(KeyCode.LeftShift);
            float speed = _crouching ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed);

            if (_controller.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
                if (Input.GetButtonDown("Jump"))
                    _verticalVelocity = jumpSpeed;
            }
            _verticalVelocity -= gravity * Time.deltaTime;

            Vector3 velocity = move * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            float planarSpeed = new Vector3(move.x, 0f, move.z).magnitude * speed;
            if (_controller.isGrounded && planarSpeed > 0.2f)
                _walkCycle += Time.deltaTime * (sprinting ? 11f : 7.5f);
            else
                _walkCycle = Mathf.Lerp(_walkCycle, 0f, Time.deltaTime * 8f);
        }

        private void UpdateCameraAndAnimation()
        {
            if (_cam != null)
            {
                float eyeY = _controller.height - 0.14f;
                if (_thirdPerson)
                {
                    Vector3 pivot = transform.position + Vector3.up * thirdPersonHeight;
                    Quaternion lookRot = Quaternion.Euler(_pitch, transform.eulerAngles.y, 0f);
                    Vector3 desiredOffset = lookRot * new Vector3(0f, 0f, -thirdPersonDistance);
                    float dist = thirdPersonDistance;
                    if (Physics.Raycast(pivot, desiredOffset.normalized, out RaycastHit hit, thirdPersonDistance, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (!hit.transform.IsChildOf(transform))
                            dist = Mathf.Max(0.45f, hit.distance - 0.2f);
                    }
                    _cam.transform.position = pivot + desiredOffset.normalized * dist;
                    _cam.transform.rotation = lookRot;
                }
                else
                {
                    float bob = _controller.isGrounded ? Mathf.Sin(_walkCycle) * 0.035f : 0f;
                    _cam.transform.localPosition = new Vector3(0f, eyeY + bob, 0f);
                    _cam.transform.localEulerAngles = new Vector3(_pitch, 0f, 0f);
                }
            }

            if (characterBody != null && characterBody.activeSelf)
            {
                float swing = Mathf.Sin(_walkCycle) * 32f;
                if (leftArm != null) leftArm.localEulerAngles = new Vector3(swing, 0f, 0f);
                if (rightArm != null) rightArm.localEulerAngles = new Vector3(-swing, 0f, 0f);
                if (leftLeg != null) leftLeg.localEulerAngles = new Vector3(-swing, 0f, 0f);
                if (rightLeg != null) rightLeg.localEulerAngles = new Vector3(swing, 0f, 0f);

                float scaleY = _crouching ? 0.68f : 1.0f;
                characterBody.transform.localScale = Vector3.Lerp(
                    characterBody.transform.localScale, new Vector3(1f, scaleY, 1f), Time.deltaTime * 10f);
            }
        }

        private void HandleInteractionRaycast()
        {
            _targetDoor = null;
            _targetElevatorBtn = null;
            _activePrompt = "";

            if (_cam == null) return;
            float maxDist = _thirdPerson ? interactDistance + thirdPersonDistance : interactDistance;
            Ray ray = new Ray(_cam.transform.position, _cam.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, maxDist))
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
            if (Input.GetKeyDown(KeyCode.V))
            {
                _thirdPerson = !_thirdPerson;
                ApplyViewMode();
            }

            if (Input.GetKeyDown(KeyCode.F) && _flashlight != null)
                _flashlight.enabled = !_flashlight.enabled;

            if (Input.GetKeyDown(KeyCode.H))
                _showHelp = !_showHelp;

            for (int f = 0; f <= 4; f++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha0 + f))
                    TeleportTo(new Vector3(0f, BuildingSpec.FloorY(f) + 0.15f, 7.2f));
            }
            if (Input.GetKeyDown(KeyCode.Alpha5))
                TeleportTo(new Vector3(0f, 0.2f, -9.5f));
        }

        private void ApplyViewMode()
        {
            if (characterBody != null)
                characterBody.SetActive(_thirdPerson);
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

            string camMode = _thirdPerson ? "3ra Persona" : "1ra Persona";
            GUI.Box(new Rect(14, 14, 370, _showHelp ? 148 : 34), "");
            GUI.Label(new Rect(24, 20, 350, 24), $"<b>Módulo 236 - FICCT</b> | {floorLabel} | {camMode}");

            if (_showHelp)
            {
                GUI.Label(new Rect(24, 46, 350, 108),
                    "WASD: Caminar | Shift: Correr | Espacio: Saltar\n" +
                    "C / Ctrl: Agacharse | V: Cambiar 1ra / 3ra Persona\n" +
                    "E: Puertas / Ascensores | F: Linterna | H: Ocultar\n" +
                    "Teclas 0-4: Ir a Planta 0..4 | 5: Entrada Exterior\n" +
                    "Click: Capturar ratón | Esc: Liberar ratón");
            }

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.Box(new Rect(cx - 2f, cy - 2f, 4f, 4f), "");

            if (!string.IsNullOrEmpty(_activePrompt))
                GUI.Box(new Rect(cx - 170f, cy + 22f, 340f, 30f), _activePrompt);
        }
    }
}
