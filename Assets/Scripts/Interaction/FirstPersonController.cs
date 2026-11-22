using UnityEngine;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Playable character controller (1st-person & toggleable 3rd-person with [V])
    /// supporting walking, sprinting, jumping, crouching, flashlight, and interacting
    /// with Módulo 236 doors and both elevators.
    /// Eliminates Dutch roll, snapping, and stiff turning with smooth orbit and direction slerp.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5.0f;
        [SerializeField] private float sprintSpeed = 8.8f;
        [SerializeField] private float crouchSpeed = 2.6f;
        [SerializeField] private float jumpSpeed = 5.6f;
        [SerializeField] private float gravity = 18.0f;

        [Header("Look Controls")]
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float keyboardTurnSpeed = 110.0f;

        [Header("Camera & Body")]
        [SerializeField] private float standingHeight = 1.75f;
        [SerializeField] private float crouchHeight = 1.05f;
        [SerializeField] private float thirdPersonDistance = 3.2f;
        [SerializeField] private float thirdPersonHeight = 1.75f;
        [SerializeField] private float interactDistance = 3.4f;

        [SerializeField] private GameObject characterBody;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;

        private CharacterController _controller;
        private Camera _cam;
        private Light _flashlight;

        private float _yaw;
        private float _pitch;
        private float _currentCamDist;
        private float _verticalVelocity;
        private bool _cursorLocked = true;
        private bool _thirdPerson;
        private bool _crouching;
        private float _walkCycle;
        private string _activePrompt = "";
        private bool _showHelp = true;

        private DoorController _targetDoor;
        private ElevatorButtonInteractable _targetElevatorBtn;
        private DriveableVehicle _targetVehicle;

        public Camera PlayerCamera => _cam != null ? _cam : (_cam = GetComponentInChildren<Camera>(true));

        public void SetInVehicle(bool inVehicle, Transform vehicleRoot)
        {
            if (_controller != null) _controller.enabled = !inVehicle;
            if (characterBody != null) characterBody.SetActive(!inVehicle);
            if (inVehicle && vehicleRoot != null)
            {
                transform.SetParent(vehicleRoot, true);
            }
            else
            {
                transform.SetParent(null, true);
            }
            this.enabled = !inVehicle;
        }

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

            _yaw = transform.eulerAngles.y;
            _pitch = 0f;
            _currentCamDist = thirdPersonDistance;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            ApplyViewMode();
            SetCursorLock(true);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && _cursorLocked)
                SetCursorLock(true);
        }

        private void Update()
        {
            HandleCursorLockToggle();
            HandleLook();
            HandleMovement();
            UpdateCameraAndAnimation();
            HandleInteractionRaycast();
            HandleShortcuts();
        }

        private void HandleCursorLockToggle()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SetCursorLock(false);
            }
            else if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                SetCursorLock(true);
            }
        }

        private void SetCursorLock(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void HandleLook()
        {
            float mx = 0f;
            float my = 0f;
            if (_cursorLocked)
            {
                mx = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
                my = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;
            }

            // Dedicated keyboard camera rotation (Arrow keys)
            // Essential for laptop touchpads where OS libinput disables touchpad while holding WASD keys
            float keyYaw = 0f;
            if (Input.GetKey(KeyCode.RightArrow)) keyYaw += 1f;
            if (Input.GetKey(KeyCode.LeftArrow)) keyYaw -= 1f;

            float keyPitch = 0f;
            if (Input.GetKey(KeyCode.DownArrow)) keyPitch += 1f;
            if (Input.GetKey(KeyCode.UpArrow)) keyPitch -= 1f;

            _yaw += mx + (keyYaw * keyboardTurnSpeed * Time.deltaTime);
            _pitch = Mathf.Clamp(_pitch - my - (keyPitch * keyboardTurnSpeed * Time.deltaTime),
                _thirdPerson ? -35f : -80f,
                _thirdPerson ? 65f : 80f);

            if (_yaw > 360f) _yaw -= 360f;
            else if (_yaw < -360f) _yaw += 360f;

            if (!_thirdPerson)
            {
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }
        }

        private void HandleMovement()
        {
            _crouching = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
            float targetHeight = _crouching ? crouchHeight : standingHeight;
            _controller.height = Mathf.Lerp(_controller.height, targetHeight, Time.deltaTime * 10f);
            _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);

            // WASD keys dedicated strictly to character locomotion
            // Decoupled from Arrow keys so Arrow keys can smoothly steer the camera while walking
            float moveX = 0f;
            if (Input.GetKey(KeyCode.D)) moveX += 1f;
            if (Input.GetKey(KeyCode.A)) moveX -= 1f;

            float moveZ = 0f;
            if (Input.GetKey(KeyCode.W)) moveZ += 1f;
            if (Input.GetKey(KeyCode.S)) moveZ -= 1f;

            // Optional Gamepad / Joystick fallback if no WASD keys are pressed
            if (Mathf.Approximately(moveX, 0f) && Mathf.Approximately(moveZ, 0f))
            {
                if (!Input.GetKey(KeyCode.LeftArrow) && !Input.GetKey(KeyCode.RightArrow) &&
                    !Input.GetKey(KeyCode.UpArrow) && !Input.GetKey(KeyCode.DownArrow))
                {
                    moveX = Input.GetAxisRaw("Horizontal");
                    moveZ = Input.GetAxisRaw("Vertical");
                }
            }

            Vector3 moveDir = Vector3.zero;
            if (_thirdPerson && _cam != null)
            {
                Vector3 camFwd = _cam.transform.forward;
                camFwd.y = 0f;
                camFwd.Normalize();
                Vector3 camRight = _cam.transform.right;
                camRight.y = 0f;
                camRight.Normalize();
                moveDir = (camRight * moveX + camFwd * moveZ).normalized;
            }
            else
            {
                moveDir = (transform.right * moveX + transform.forward * moveZ).normalized;
            }

            bool sprinting = !_crouching && Input.GetKey(KeyCode.LeftShift);
            float speed = _crouching ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed);

            if (_controller.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
                if (Input.GetButtonDown("Jump"))
                    _verticalVelocity = jumpSpeed;
            }
            _verticalVelocity -= gravity * Time.deltaTime;

            Vector3 velocity = moveDir * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            bool isMoving = moveDir.sqrMagnitude > 0.001f;
            if (_thirdPerson && characterBody != null && isMoving)
            {
                Quaternion targetBodyRot = Quaternion.LookRotation(moveDir);
                characterBody.transform.rotation = Quaternion.Slerp(
                    characterBody.transform.rotation, targetBodyRot, Time.deltaTime * 14f);
            }

            if (_controller.isGrounded && isMoving)
                _walkCycle += Time.deltaTime * (sprinting ? 11f : 7.5f);
            else
                _walkCycle = 0f;
        }

        private void UpdateCameraAndAnimation()
        {
            if (_cam != null)
            {
                float eyeY = _controller.height - 0.14f;
                if (_thirdPerson)
                {
                    Vector3 pivot = transform.position + Vector3.up * thirdPersonHeight;
                    Quaternion camRot = Quaternion.Euler(_pitch, _yaw, 0f);
                    Vector3 desiredOffset = camRot * new Vector3(0f, 0f, -thirdPersonDistance);

                    float targetDist = thirdPersonDistance;
                    if (Physics.SphereCast(pivot, 0.22f, desiredOffset.normalized, out RaycastHit hit, thirdPersonDistance, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (!hit.transform.IsChildOf(transform))
                            targetDist = Mathf.Clamp(hit.distance - 0.15f, 0.70f, thirdPersonDistance);
                    }

                    _currentCamDist = Mathf.Lerp(_currentCamDist, targetDist, Time.deltaTime * 15f);
                    _cam.transform.position = pivot + desiredOffset.normalized * _currentCamDist;
                    _cam.transform.rotation = camRot;
                }
                else
                {
                    float bob = (_controller.isGrounded && _walkCycle > 0f) ? Mathf.Sin(_walkCycle) * 0.035f : 0f;
                    _cam.transform.localPosition = new Vector3(0f, eyeY + bob, 0f);
                    _cam.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
                }
            }

            if (characterBody != null && characterBody.activeSelf)
            {
                bool isWalking = _walkCycle > 0f;
                float swing = isWalking ? Mathf.Sin(_walkCycle) * 32f : 0f;

                if (leftArm != null)
                    leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(swing, 0f, 0f), Time.deltaTime * 15f);
                if (rightArm != null)
                    rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-swing, 0f, 0f), Time.deltaTime * 15f);
                if (leftLeg != null)
                    leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.Euler(-swing, 0f, 0f), Time.deltaTime * 15f);
                if (rightLeg != null)
                    rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.Euler(swing, 0f, 0f), Time.deltaTime * 15f);

                float scaleY = _crouching ? 0.68f : 1.0f;
                characterBody.transform.localScale = Vector3.Lerp(
                    characterBody.transform.localScale, new Vector3(1f, scaleY, 1f), Time.deltaTime * 10f);
            }
        }

        private void HandleInteractionRaycast()
        {
            _targetDoor = null;
            _targetElevatorBtn = null;
            _targetVehicle = null;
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
                    {
                        _activePrompt = _targetElevatorBtn.PromptLabel;
                    }
                    else
                    {
                        _targetVehicle = hit.collider.GetComponentInParent<DriveableVehicle>();
                        if (_targetVehicle != null && !_targetVehicle.IsBeingDriven)
                        {
                            _activePrompt = _targetVehicle.PromptLabel;
                        }
                    }
                }
            }

            // Proximity fallback for vehicles (if player stands near a car/moto)
            if (_targetVehicle == null && string.IsNullOrEmpty(_activePrompt))
            {
                Collider[] nearby = Physics.OverlapSphere(transform.position, 2.6f);
                foreach (Collider col in nearby)
                {
                    var v = col.GetComponentInParent<DriveableVehicle>();
                    if (v != null && !v.IsBeingDriven)
                    {
                        _targetVehicle = v;
                        _activePrompt = v.PromptLabel;
                        break;
                    }
                }
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                if (_targetVehicle != null) _targetVehicle.Enter(this);
                else if (_targetDoor != null) _targetDoor.Toggle();
                else if (_targetElevatorBtn != null) _targetElevatorBtn.Activate();
            }
        }

        private void HandleShortcuts()
        {
            if (Input.GetKeyDown(KeyCode.V))
            {
                _thirdPerson = !_thirdPerson;
                if (!_thirdPerson)
                {
                    transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                }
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
            {
                characterBody.SetActive(_thirdPerson);
                if (_thirdPerson)
                {
                    characterBody.transform.localRotation = Quaternion.identity;
                }
            }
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
            GUI.Box(new Rect(14, 14, 380, _showHelp ? 162 : 34), "");
            GUI.Label(new Rect(24, 20, 360, 24), $"<b>Módulo 236 - FICCT</b> | {floorLabel} | {camMode}");

            if (_showHelp)
            {
                GUI.Label(new Rect(24, 46, 360, 120),
                    "WASD: Caminar | Shift: Correr | Espacio: Saltar\n" +
                    "Ratón / Flechas [← ↑ ↓ →]: Girar cámara libremente\n" +
                    "C / Ctrl: Agacharse | V: Cambiar 1ra / 3ra Persona\n" +
                    "E: Puertas / Ascensores | F: Linterna | H: Ocultar\n" +
                    "Teclas 0-4: Ir a Piso 0..4 | 5: Entrada Exterior\n" +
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
