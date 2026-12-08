using UnityEngine;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Playable character facade and coordinator.
    /// Orchestrates decoupled locomotion physics (PlayerLocomotion), camera view (PlayerViewController),
    /// interaction detection (PlayerInteraction), UI presentation (PlayerHUD), and abstract input (IPlayerInputProvider).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerLocomotion))]
    [RequireComponent(typeof(PlayerViewController))]
    [RequireComponent(typeof(PlayerInteraction))]
    [RequireComponent(typeof(PlayerHUD))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        private const float SeatedBodyOffsetY = -0.85f;

        [Header("Character Rig References")]
        [SerializeField] private GameObject characterBody;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;

        private CharacterController _controller;
        private PlayerLocomotion _locomotion;
        private PlayerViewController _view;
        private PlayerInteraction _interaction;
        private PlayerHUD _hud;
        private IPlayerInputProvider _inputProvider;
        private Camera _cam;
        private Light _flashlight;

        public Camera PlayerCamera => _view != null ? _view.PlayerCamera : (_cam != null ? _cam : (_cam = GetComponentInChildren<Camera>(true)));
        public bool IsThirdPerson => _view != null && _view.IsThirdPerson;
        public string ActivePrompt => _interaction != null ? _interaction.ActivePrompt : "";
        public PlayerLocomotion Locomotion => _locomotion;
        public PlayerViewController ViewController => _view;
        public PlayerHUD HUD => _hud;

        public bool IsFlashlightOn => _flashlight != null && _flashlight.enabled;

        public void ToggleFlashlight()
        {
            if (_flashlight != null)
                _flashlight.enabled = !_flashlight.enabled;
        }

        public void SetFlashlight(bool on)
        {
            if (_flashlight != null)
                _flashlight.enabled = on;
        }

        public void SetInputProvider(IPlayerInputProvider provider) => _inputProvider = provider;

        public void SetInVehicle(bool inVehicle, Transform vehicleRoot, Vector3 seatLocalPos = default)
        {
            if (_controller != null) _controller.enabled = !inVehicle;
            if (_locomotion != null) _locomotion.enabled = !inVehicle;
            if (_view != null)
            {
                _view.SetInVehicle(inVehicle);
                _view.enabled = !inVehicle;
            }

            if (inVehicle && vehicleRoot != null)
            {
                transform.SetParent(vehicleRoot, false);
                transform.localPosition = seatLocalPos;
                transform.localRotation = Quaternion.identity;
                ApplySeatedPose(true);
            }
            else
            {
                ApplySeatedPose(false);
                transform.SetParent(null, true);
                transform.localScale = Vector3.one;
                if (characterBody != null)
                    characterBody.SetActive(IsThirdPerson);
            }
            this.enabled = !inVehicle;
        }

        private void ApplySeatedPose(bool seated)
        {
            if (characterBody != null)
            {
                characterBody.SetActive(seated || IsThirdPerson);
                characterBody.transform.localPosition = seated ? new Vector3(0f, SeatedBodyOffsetY, 0f) : Vector3.zero;
                characterBody.transform.localRotation = Quaternion.identity;

                var anim = characterBody.GetComponentInChildren<Animator>();
                if (anim != null)
                {
                    // For humanoid skinned mesh rigs with an Animator, keep animator enabled
                    // to avoid horrific bone bindpose mutations
                    anim.enabled = true;
                    if (seated)
                        anim.SetFloat("Speed", 0f);
                }
            }

            // Only apply crude bone euler rotations to procedural box rigs without an Animator
            var hasHumanoidAnim = characterBody != null && characterBody.GetComponentInChildren<Animator>() != null;
            if (!hasHumanoidAnim)
            {
                Quaternion legRot = seated ? Quaternion.Euler(-75f, 0f, 0f) : Quaternion.identity;
                Quaternion armRot = seated ? Quaternion.Euler(-55f, 0f, 0f) : Quaternion.identity;
                if (leftLeg != null) leftLeg.localRotation = legRot;
                if (rightLeg != null) rightLeg.localRotation = legRot;
                if (leftArm != null) leftArm.localRotation = armRot;
                if (rightArm != null) rightArm.localRotation = armRot;
            }
        }

        public void BindCharacterRig(GameObject body, Transform lArm, Transform rArm, Transform lLeg, Transform rLeg)
        {
            characterBody = body;
            leftArm = lArm;
            rightArm = rArm;
            leftLeg = lLeg;
            rightLeg = rLeg;

            if (_locomotion != null)
                _locomotion.BindCharacterRig(body, lArm, rArm, lLeg, rLeg);
            if (_view != null)
                _view.Initialize(PlayerCamera, body);
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _locomotion = GetComponent<PlayerLocomotion>();
            _view = GetComponent<PlayerViewController>();
            _interaction = GetComponent<PlayerInteraction>();
            _hud = GetComponent<PlayerHUD>();
            if (_inputProvider == null)
                _inputProvider = GetComponent<IPlayerInputProvider>() ?? gameObject.AddComponent<UnifiedInputProvider>();

            _cam = GetComponentInChildren<Camera>();
            if (_cam != null)
            {
                _flashlight = _cam.GetComponentInChildren<Light>();
                if (_flashlight != null) _flashlight.enabled = false;
            }

            _locomotion.Initialize(_controller, characterBody, leftArm, rightArm, leftLeg, rightLeg);
            _view.Initialize(_cam, characterBody);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && _view != null && _view.CursorLocked)
                _view.SetCursorLock(true);
        }

        private void Update()
        {
            PlayerInputState input = _inputProvider != null ? _inputProvider.GetPlayerInput() : default;

            // 1. Pause & Settings Menu Toggle (ESC / Gamepad Start)
            if (input.ToggleCursorLock)
            {
                if (_hud != null)
                {
                    _hud.ToggleSettingsMenu();
                }
                else if (_view != null)
                {
                    _view.ToggleCursorLock();
                }
            }

            // Suppress gameplay inputs when Settings / Pause Menu is active
            if (_hud != null && _hud.IsSettingsOpen)
            {
                return;
            }

            if (_view != null && !_view.CursorLocked && input.CaptureCursor)
            {
                _view.SetCursorLock(true);
            }

            if (_view != null)
            {
                _view.ProcessLook(input.Look);
            }

            // 2. Locomotion
            if (_locomotion != null)
            {
                Camera activeCam = _view != null ? _view.PlayerCamera : _cam;
                bool is3rd = _view != null && _view.IsThirdPerson;
                _locomotion.ProcessMovement(input.Move, input.Sprint, input.Crouch, input.Jump, activeCam, is3rd);
            }

            // 3. Camera Positioning & Head Bob
            if (_view != null && _locomotion != null)
            {
                _view.UpdateCamera(_locomotion.EyeHeight, _locomotion.WalkCycle, _locomotion.IsGrounded);
            }

            // 4. Interaction
            if (_interaction != null && _view != null)
            {
                _interaction.UpdateInteraction(_view.PlayerCamera, _view.IsThirdPerson, _view.ThirdPersonDistance, input.Interact);
            }

            // 5. Shortcuts
            HandleShortcuts(input);
        }

        private void HandleShortcuts(PlayerInputState input)
        {
            if (input.TogglePerspective && _view != null)
            {
                _view.TogglePerspective();
            }

            if (input.ToggleFlashlight)
                ToggleFlashlight();

            if (input.ToggleHelp && _hud != null)
                _hud.ToggleHelp();

            // Floor debug teleportation shortcuts
            if (input.HasTeleportRequest)
            {
                if (input.TeleportFloor >= 0 && input.TeleportFloor <= 4)
                    TeleportTo(new Vector3(0f, BuildingSpec.FloorY(input.TeleportFloor) + 0.15f, 7.2f));
                else if (input.TeleportFloor == 5)
                    TeleportTo(new Vector3(0f, 0.2f, -9.5f));
            }
        }

        public void TeleportTo(Vector3 pos)
        {
            if (_locomotion != null)
                _locomotion.Teleport(pos);
            else if (_controller != null)
            {
                _controller.enabled = false;
                transform.position = pos;
                _controller.enabled = true;
            }
        }
    }
}
