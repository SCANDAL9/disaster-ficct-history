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
        [Header("Character Rig References")]
        [SerializeField] private GameObject characterBody;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;

        public static readonly Vector3 ParkingSpawnPosition = new Vector3(-19.5f, 0.2f, 15.0f);
        public static readonly Quaternion ParkingSpawnRotation = Quaternion.Euler(0f, 90f, 0f);

        private CharacterController _controller;
        private PlayerLocomotion _locomotion;
        private PlayerViewController _view;
        private PlayerInteraction _interaction;
        private PlayerHUD _hud;
        private PlayerInventory _inventory;
        private PlayerHealth _health;
        private EquippedToolController _equippedTools;
        private NPC.AlligatorCarryController _alligatorCarry;
        private Unity.Cinemachine.CinemachineImpulseSource _damageImpulse;
        private IPlayerInputProvider _inputProvider;
        private Camera _cam;
        private Light _flashlight;
        private bool _inVehicle;
        private float _crouchPoseBlend;
        private float _deathPoseBlend;

        public Camera PlayerCamera => _view != null ? _view.PlayerCamera : (_cam != null ? _cam : (_cam = GetComponentInChildren<Camera>(true)));
        public bool IsThirdPerson => _view != null && _view.IsThirdPerson;
        public bool IsInVehicle => _inVehicle;
        public string ActivePrompt => _interaction != null ? _interaction.ActivePrompt : "";
        public PlayerLocomotion Locomotion => _locomotion;
        public PlayerViewController ViewController => _view;
        public PlayerHUD HUD => _hud;
        public PlayerInventory Inventory => _inventory;
        public PlayerHealth Health => _health;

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
            _inVehicle = inVehicle;
            if (inVehicle && _interaction != null) _interaction.ClearPrompt();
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
            // Keep component enabled so LateUpdate handles continuous seated bone posing
            this.enabled = true;
        }

        private void ApplySeatedPose(bool seated)
        {
            if (characterBody != null)
            {
                characterBody.SetActive(seated || IsThirdPerson);
                var anim = characterBody.GetComponentInChildren<Animator>(true);
                bool isHumanoid = anim != null && anim.isHuman;
                characterBody.transform.localPosition = seated
                    ? (isHumanoid ? new Vector3(0f, 0.16f, -0.08f) : new Vector3(0f, -0.85f, 0f))
                    : Vector3.zero;
                characterBody.transform.localRotation = Quaternion.identity;

                if (anim != null)
                {
                    if (seated)
                    {
                        anim.SetFloat("Speed", 0f);
                        anim.enabled = true;
                        anim.speed = 0f;
                        anim.Update(0f);
                    }
                    else
                    {
                        anim.enabled = true;
                        anim.speed = 1f;
                    }
                }
            }

            if (seated)
            {
                ApplyVehicleSeatedBones();
            }
            else
            {
                if (characterBody != null)
                {
                    var anim = characterBody.GetComponentInChildren<Animator>(true);
                    if (anim != null && anim.isHuman)
                        anim.Rebind();
                }

                if (leftLeg != null) leftLeg.localRotation = Quaternion.identity;
                if (rightLeg != null) rightLeg.localRotation = Quaternion.identity;
                if (leftArm != null) leftArm.localRotation = Quaternion.identity;
                if (rightArm != null) rightArm.localRotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            if (_inVehicle)
            {
                ApplyVehicleSeatedBones();
                return;
            }

            if (characterBody == null || !characterBody.activeSelf) return;

            if (_health != null && _health.IsDead)
            {
                _deathPoseBlend = Mathf.MoveTowards(_deathPoseBlend, 1f, Time.deltaTime * 2.4f);
                ApplyDeathPose(_deathPoseBlend);
                return;
            }

            _deathPoseBlend = 0f;
            if (_locomotion == null) return;

            float k = _locomotion.KnockdownBlend;
            if (k > 0.01f)
            {
                // Lay the character body prone on the ground during hard-fall knockdown
                characterBody.transform.localRotation = Quaternion.Slerp(
                    Quaternion.identity,
                    Quaternion.Euler(82f, 0f, _locomotion.FallRollDegrees * 0.45f),
                    k);
                characterBody.transform.localPosition = Vector3.Lerp(
                    Vector3.zero,
                    new Vector3(0f, 0.14f, -0.35f),
                    k);
                return;
            }

            _crouchPoseBlend = Mathf.MoveTowards(_crouchPoseBlend, _locomotion.IsCrouching ? 1f : 0f, Time.deltaTime * 10f);
            if (_crouchPoseBlend > 0.01f)
            {
                characterBody.transform.localPosition = new Vector3(0f, -0.42f * _crouchPoseBlend, 0f);
                characterBody.transform.localRotation = Quaternion.identity;
                ApplyCrouchBones(_crouchPoseBlend);
            }
            else
            {
                characterBody.transform.localPosition = Vector3.zero;
                characterBody.transform.localRotation = Quaternion.identity;
            }
        }

        private void RotateBoneInBodySpace(Transform bone, Vector3 bodyEuler)
        {
            if (bone == null || characterBody == null) return;
            Quaternion delta = Quaternion.AngleAxis(bodyEuler.y, characterBody.transform.up)
                             * Quaternion.AngleAxis(bodyEuler.x, characterBody.transform.right)
                             * Quaternion.AngleAxis(bodyEuler.z, characterBody.transform.forward);
            bone.rotation = delta * bone.rotation;
        }

        private void ApplyDeathPose(float d)
        {
            if (characterBody == null) return;
            characterBody.transform.localPosition = Vector3.Lerp(Vector3.zero, new Vector3(0f, 0.16f, 0.35f), d);
            characterBody.transform.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-86f, 12f, 18f), d);

            var anim = characterBody.GetComponentInChildren<Animator>(true);
            if (anim == null || !anim.isHuman) return;

            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.Spine), new Vector3(8f, 6f, -8f) * d);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.Chest), new Vector3(6f, 4f, -4f) * d);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.Head), new Vector3(18f, -24f, 22f) * d);

            // Sprawled relaxed arms resting on the ground (not stiffly raised)
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftUpperArm), new Vector3(-18f, 0f, -52f) * d);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftLowerArm), new Vector3(-25f, 0f, -15f) * d);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightUpperArm), new Vector3(-12f, 0f, 44f) * d);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightLowerArm), new Vector3(-32f, 0f, 12f) * d);

            // Relaxed slightly bent knees
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg), new Vector3(-18f, -10f, -8f) * d);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg), new Vector3(28f, 0f, 0f) * d);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightUpperLeg), new Vector3(-8f, 12f, 10f) * d);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightLowerLeg), new Vector3(14f, 0f, 0f) * d);
        }

        private void ApplyCrouchBones(float c)
        {
            var anim = characterBody != null ? characterBody.GetComponentInChildren<Animator>(true) : null;
            if (anim == null || !anim.isHuman) return;

            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.Spine), new Vector3(22f, 0f, 0f) * c);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.Chest), new Vector3(14f, 0f, 0f) * c);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.Head), new Vector3(-24f, 0f, 0f) * c);

            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg), new Vector3(-62f, 0f, -6f) * c);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightUpperLeg), new Vector3(-62f, 0f, 6f) * c);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg), new Vector3(88f, 0f, 0f) * c);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightLowerLeg), new Vector3(88f, 0f, 0f) * c);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftFoot), new Vector3(-24f, 0f, 0f) * c);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightFoot), new Vector3(-24f, 0f, 0f) * c);

            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftUpperArm), new Vector3(-18f, 0f, -8f) * c);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightUpperArm), new Vector3(-18f, 0f, 8f) * c);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftLowerArm), new Vector3(-32f, 0f, 0f) * c);
            RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightLowerArm), new Vector3(-32f, 0f, 0f) * c);
        }

        private void ApplyVehicleSeatedBones()
        {
            if (characterBody == null) return;
            var anim = characterBody.GetComponentInChildren<Animator>(true);
            if (anim != null && anim.isHuman)
            {
                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.Spine), new Vector3(-8f, 0f, 0f));
                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.Chest), new Vector3(-4f, 0f, 0f));

                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg), new Vector3(-88f, 0f, -4f));
                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightUpperLeg), new Vector3(-88f, 0f, 4f));
                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg), new Vector3(108f, 0f, 0f));
                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightLowerLeg), new Vector3(108f, 0f, 0f));
                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftFoot), new Vector3(-10f, 0f, 0f));
                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightFoot), new Vector3(-10f, 0f, 0f));

                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftUpperArm), new Vector3(-52f, 18f, -6f));
                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightUpperArm), new Vector3(-52f, -18f, 6f));
                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.LeftLowerArm), new Vector3(-42f, 12f, 0f));
                RotateBoneInBodySpace(anim.GetBoneTransform(HumanBodyBones.RightLowerArm), new Vector3(-42f, -12f, 0f));
            }
            else
            {
                Quaternion legRot = Quaternion.Euler(-75f, 0f, 0f);
                Quaternion armRot = Quaternion.Euler(-55f, 0f, 0f);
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
            _inventory = GetComponent<PlayerInventory>() ?? gameObject.AddComponent<PlayerInventory>();
            Time.timeScale = 1f;
            _health = GetComponent<PlayerHealth>() ?? gameObject.AddComponent<PlayerHealth>();
            _equippedTools = GetComponent<EquippedToolController>() ?? gameObject.AddComponent<EquippedToolController>();
            _equippedTools.Initialize(this, _inventory);
            _alligatorCarry = GetComponent<NPC.AlligatorCarryController>() ?? gameObject.AddComponent<NPC.AlligatorCarryController>();
            _alligatorCarry.Initialize(this);
            _damageImpulse = GetComponent<Unity.Cinemachine.CinemachineImpulseSource>() ?? gameObject.AddComponent<Unity.Cinemachine.CinemachineImpulseSource>();
            _damageImpulse.ImpulseDefinition.ImpulseDuration = 0.22f;
            _damageImpulse.ImpulseDefinition.ImpulseShape = Unity.Cinemachine.CinemachineImpulseDefinition.ImpulseShapes.Bump;
            _health.OnDamaged += HandlePlayerDamaged;
            _health.OnDied += HandlePlayerDied;
            if (_locomotion != null)
                _locomotion.OnHardFallLanded += HandleHardFallLanded;
            if (_inputProvider == null)
                _inputProvider = GetComponent<IPlayerInputProvider>() ?? gameObject.AddComponent<UnifiedInputProvider>();

            _cam = GetComponentInChildren<Camera>();
            if (_cam != null)
            {
                _flashlight = _cam.GetComponentInChildren<Light>();
                if (_flashlight != null) _flashlight.enabled = false;
            }

            foreach (var cmCam in FindObjectsByType<Unity.Cinemachine.CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cmCam == null) continue;
                var listener = cmCam.GetComponent<Unity.Cinemachine.CinemachineImpulseListener>()
                    ?? cmCam.gameObject.AddComponent<Unity.Cinemachine.CinemachineImpulseListener>();
                if (listener.ChannelMask == 0) listener.ChannelMask = 1;
                if (listener.Gain <= 0.001f) listener.Gain = 1f;
            }

            _locomotion.Initialize(_controller, characterBody, leftArm, rightArm, leftLeg, rightLeg);
            _view.Initialize(_cam, characterBody);

            if (characterBody != null)
            {
                var anim = characterBody.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    anim.enabled = true;
                    if (!_inVehicle)
                    {
                        ApplySeatedPose(false);
                    }
                }
            }

            // Always start at the parking lot side when entering gameplay
            if (!_inVehicle)
            {
                RespawnAtParking();
            }

            var campus = GameObject.Find("Campus_Content") ?? GameObject.Find("Modulo236_FICCT_World");
            if (campus != null)
            {
                SceneGameplayBinder.EnsureBuildingVisibility(campus);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && _view != null && _view.CursorLocked)
                _view.SetCursorLock(true);
        }

        private void Update()
        {
            PlayerInputState input = _inputProvider != null ? _inputProvider.GetPlayerInput() : default;

            if (_health != null && _health.IsDead)
            {
                _view?.UpdateCamera(1.6f, 0f, true, _deathPoseBlend, 0f);
                if (input.Respawn)
                    RestartMatch();
                return;
            }

            if (_health != null && transform.position.y < -18f)
            {
                if (_inVehicle)
                {
                    var vehicle = GetComponentInParent<EzerealDriveableVehicle>();
                    if (vehicle != null) vehicle.Exit();
                    else SetInVehicle(false, null);
                }
                _health.TakeDamage(9999f, DamageType.Generic, transform.position, "Caída fuera del mapa");
                return;
            }

            if (_inVehicle) return;

            if (input.Respawn && (_hud == null || !_hud.IsSettingsOpen))
            {
                RestartMatch();
                return;
            }

            // 1. Settings Menu Toggle (ESC)
            if (input.ToggleCursorLock)
            {
                if (_hud != null && _hud.IsInventoryOpen)
                {
                    _hud.CloseInventory();
                }
                else if (_hud != null)
                {
                    _hud.ToggleSettingsMenu();
                }
                else if (_view != null)
                {
                    _view.ToggleCursorLock();
                }
            }

            // Suppress gameplay inputs when Settings / Pause Menu or Inventory is active
            if (_hud != null && (_hud.IsSettingsOpen || _hud.IsInventoryOpen))
            {
                return;
            }

            bool wasCursorLocked = _view == null || _view.CursorLocked;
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

            // 3. Camera Positioning & Head Bob (with hard-fall ground tilt)
            if (_view != null && _locomotion != null)
            {
                _view.UpdateCamera(
                    _locomotion.EyeHeight,
                    _locomotion.WalkCycle,
                    _locomotion.IsGrounded,
                    _locomotion.KnockdownBlend,
                    _locomotion.FallRollDegrees,
                    _crouchPoseBlend);
            }

            bool isKnockedDown = _locomotion != null && _locomotion.IsKnockedDown;

            // 4. Interaction (F for vehicles & item pickups, E for doors/elevators/NPCs/sedated creature)
            bool isVehicleTarget = _interaction != null && _interaction.CurrentTarget is EzerealDriveableVehicle;
            bool isPickupTarget = _interaction != null && _interaction.CurrentTarget is WorldItemPickup;
            if (_interaction != null && _view != null)
            {
                bool interactTrigger = !isKnockedDown && ((isVehicleTarget || isPickupTarget)
                    ? input.PickUpOrVehicle
                    : input.Interact);
                _interaction.UpdateInteraction(_view.PlayerCamera, _view.IsThirdPerson, _view.ThirdPersonDistance, interactTrigger);
            }

            // 5. Left Click to use/activate equipped objects & tools; Q to drop
            _alligatorCarry?.SyncPerspective(IsThirdPerson, _inVehicle);
            if (_equippedTools != null)
            {
                bool allowToolUse = !isKnockedDown && wasCursorLocked && (_alligatorCarry == null || !_alligatorCarry.IsCarrying);
                _equippedTools.Tick(allowToolUse && input.UseToolHeld, IsThirdPerson, _inVehicle);
            }

            if (!isKnockedDown && wasCursorLocked && input.UseSelectedItem && (_alligatorCarry == null || !_alligatorCarry.IsCarrying))
            {
                UseSelectedItem();
            }
            else if (!isKnockedDown && !isVehicleTarget && !isPickupTarget && input.ToggleFlashlight && (_inventory == null || _inventory.SelectedItem == null || _inventory.SelectedItem.ItemId != "linterna"))
            {
                ToggleFlashlight();
            }

            if (input.DropSelectedItem)
            {
                if (_alligatorCarry != null && _alligatorCarry.IsCarrying)
                {
                    if (_alligatorCarry.DropAt(GetAimGroundDropPosition()))
                        _inventory?.Notify("Caimán depositado en el suelo.", false);
                }
                else if (_inventory != null)
                {
                    DropSelectedItemAtAim();
                }
            }

            if (input.SelectSlotIndex >= 0 && _inventory != null)
            {
                _inventory.SelectIndex(input.SelectSlotIndex);
            }

            if (input.CycleInventoryDelta != 0 && _inventory != null)
            {
                _inventory.CycleSelection(input.CycleInventoryDelta);
            }

            HandleShortcuts(input);
        }

        private void DropSelectedItemAtAim()
        {
            if (_inventory == null) return;
            _inventory.DropSelectedItem(GetAimGroundDropPosition());
        }

        private Vector3 GetAimGroundDropPosition()
        {
            Camera cam = _view != null ? _view.PlayerCamera : _cam;
            Vector3 dropPos = transform.position + transform.forward * 1.6f;

            if (cam != null)
            {
                Ray ray = new Ray(cam.transform.position, cam.transform.forward);
                if (TryRaycastNonPlayer(ray, 6.0f, out RaycastHit hit))
                {
                    if (hit.normal.y > 0.55f)
                    {
                        dropPos = hit.point;
                    }
                    else
                    {
                        Vector3 backOff = hit.point - ray.direction * 0.45f;
                        if (TryRaycastNonPlayer(new Ray(backOff + Vector3.up * 0.5f, Vector3.down), 6.0f, out RaycastHit floorHit))
                            dropPos = floorHit.point;
                        else
                            dropPos = hit.point;
                    }
                }
                else
                {
                    Vector3 ahead = transform.position + transform.forward * 1.8f + Vector3.up * 1.5f;
                    if (TryRaycastNonPlayer(new Ray(ahead, Vector3.down), 6.0f, out RaycastHit floorHit))
                        dropPos = floorHit.point;
                }
            }

            return dropPos;
        }

        private bool TryRaycastNonPlayer(Ray ray, float maxDist, out RaycastHit bestHit)
        {
            bestHit = default;
            RaycastHit[] hits = Physics.RaycastAll(ray, maxDist, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bool found = false;
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    bestHit = h;
                    found = true;
                }
            }
            return found;
        }

        public void UseSelectedItem()
        {
            var selected = _inventory != null ? _inventory.SelectedItem : null;
            if (_interaction != null && _interaction.CurrentTarget is IItemUseTarget useTarget)
            {
                bool ok = useTarget.TryUseItem(gameObject, selected, out string feedback);
                _inventory?.Notify(feedback, !ok);
                return;
            }

            if (selected != null)
            {
                if (selected.ItemId == "linterna")
                {
                    ToggleFlashlight();
                    _inventory.Notify(IsFlashlightOn ? "Linterna encendida" : "Linterna apagada", false);
                }
                else if (selected.ItemId == "celular")
                {
                    _inventory.Notify($"Teléfono: {System.DateTime.Now:HH:mm} · Explorando Módulo 236", false);
                }
                else if (selected.ItemId == "extintor")
                {
                    // Handled continuously by FireExtinguisherTool via EquippedToolController
                }
                else if (selected.ItemId == "llaves_vehiculo")
                {
                    _inventory.Notify("Llaves de vehículo listas (integración futura)", false);
                }
                else if (selected.ItemId == "mando_destruccion")
                {
                    var ctrl = FicctModulo236.Destruction.BuildingDestructionController.Instance
                        ?? Object.FindFirstObjectByType<FicctModulo236.Destruction.BuildingDestructionController>();
                    if (ctrl == null)
                    {
                        var go = new GameObject("Modulo236_DestructionSystem");
                        ctrl = go.AddComponent<FicctModulo236.Destruction.BuildingDestructionController>();
                    }
                    if (ctrl.TriggerDestruction(new Vector3(0f, 8.5f, 16f), "MandoRemoto"))
                    {
                        _equippedTools?.RemoteTool?.NotifyActivated();
                        _inventory.Notify("¡Mando activado! Iniciando destrucción del Módulo 236...", false);
                    }
                    else
                    {
                        _inventory.Notify("El Módulo 236 ya está en destrucción o destruido.", true);
                    }
                }
                else
                {
                    _inventory.Notify($"Acércate a un objetivo compatible para usar {selected.DisplayName}.", true);
                }
                return;
            }
        }

        private void HandleShortcuts(PlayerInputState input)
        {
            if (input.TogglePerspective && _view != null)
            {
                _view.TogglePerspective();
            }

            if (input.ToggleHelp && _hud != null)
                _hud.ToggleHelp();

            if (input.Respawn)
                RespawnAtParking();

            if ((UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f8Key.wasPressedThisFrame)
                || Input.GetKeyDown(KeyCode.F8))
            {
                var ctrl = FicctModulo236.Destruction.BuildingDestructionController.Instance;
                if (ctrl != null && ctrl.IsDestroyedOrActive)
                {
                    ctrl.ResetBuilding();
                    _inventory?.Notify("Módulo 236 restaurado intacto [F8]", false);
                }
            }

            if ((UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f9Key.wasPressedThisFrame)
                || Input.GetKeyDown(KeyCode.F9))
            {
                var drill = FicctModulo236.Destruction.FireDrillManager.Instance
                    ?? Object.FindFirstObjectByType<FicctModulo236.Destruction.FireDrillManager>();
                if (drill == null)
                {
                    var go = new GameObject("Modulo236_FireDrillSystem");
                    drill = go.AddComponent<FicctModulo236.Destruction.FireDrillManager>();
                }

                if (drill.IsDrillActive)
                {
                    drill.ResetFireDrill();
                    _inventory?.Notify("Simulacro de incendio reiniciado [F9]", false);
                }
                else if (drill.StartFireDrill())
                {
                    _inventory?.Notify("¡SIMULACRO DE INCENDIO! Rescata al Decano en el 1er piso y apaga los focos.", true);
                }
            }

            // Floor debug teleportation shortcuts
            if (input.HasTeleportRequest)
            {
                if (input.TeleportFloor >= 0 && input.TeleportFloor <= 4)
                    TeleportTo(new Vector3(0f, BuildingSpec.FloorY(input.TeleportFloor) + 0.15f, 7.2f));
                else if (input.TeleportFloor == 5)
                    TeleportTo(new Vector3(0f, 0.2f, -9.5f));
            }
        }

        private void HandleHardFallLanded(float fallHeight, float impactSpeed)
        {
            if (_health == null || _health.IsDead) return;

            float damage;
            if (fallHeight <= 3.5f)
                damage = Mathf.Lerp(6f, 15f, (fallHeight - 2.0f) / 1.5f);
            else if (fallHeight <= 11.5f)
                damage = Mathf.Lerp(15f, 85f, (fallHeight - 3.5f) / 8.0f);
            else
                damage = 85f + (fallHeight - 11.5f) * 8f;

            _health.TakeDamage(damage, DamageType.Generic, transform.position, $"Caída desde {fallHeight:0.1f} m");
            _inventory?.Notify($"¡Caída fuerte ({fallHeight:0.1f} m)!", true);

            if (_damageImpulse != null)
            {
                float mag = Mathf.Clamp(fallHeight / 10f, 0.35f, 0.9f);
                _damageImpulse.GenerateImpulseWithVelocity(new Vector3(0.2f, -1f, 0.1f) * mag);
            }
        }

        private void HandlePlayerDamaged(DamageEventInfo info)
        {
            if (_damageImpulse != null && info.Amount >= 8f && info.Type != DamageType.Fire)
            {
                float mag = Mathf.Clamp(info.Amount / 55f, 0.18f, 0.65f);
                _damageImpulse.GenerateImpulseWithVelocity(UnityEngine.Random.insideUnitSphere * mag);
            }
        }

        private void HandlePlayerDied()
        {
            Time.timeScale = 1f;
            if (_alligatorCarry != null && _alligatorCarry.IsCarrying)
                _alligatorCarry.DropAt(transform.position + transform.forward * 1.0f);
            if (_inVehicle)
            {
                var vehicle = GetComponentInParent<EzerealDriveableVehicle>();
                if (vehicle != null) vehicle.Exit();
                else SetInVehicle(false, null);
            }
            if (_interaction != null) _interaction.ClearPrompt();

            _deathPoseBlend = 0f;
            if (_view != null)
            {
                if (!_view.IsThirdPerson)
                    _view.SetPerspective(true);
                _view.Pitch = 28f;
                _view.SetCursorLock(false);
            }
            if (characterBody != null)
            {
                characterBody.SetActive(true);
                var anim = characterBody.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    anim.SetFloat("Speed", 0f);
                    anim.enabled = true;
                    anim.speed = 0f;
                    anim.Update(0f);
                }
            }
        }

        public void RestartMatch()
        {
            Time.timeScale = 1f;
            _deathPoseBlend = 0f;
            _crouchPoseBlend = 0f;
            _alligatorCarry?.ClearCarriedForReset();
            if (_inVehicle)
            {
                var vehicle = GetComponentInParent<EzerealDriveableVehicle>();
                if (vehicle != null) vehicle.Exit();
                else SetInVehicle(false, null);
            }
            if (characterBody != null)
            {
                characterBody.transform.localPosition = Vector3.zero;
                characterBody.transform.localRotation = Quaternion.identity;
                var anim = characterBody.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    anim.enabled = true;
                    anim.speed = 1f;
                    anim.Rebind();
                }
                characterBody.SetActive(IsThirdPerson);
            }
            _health?.ResetHealth();
            var ctrl = FicctModulo236.Destruction.BuildingDestructionController.Instance;
            if (ctrl != null && ctrl.IsDestroyedOrActive)
                ctrl.ResetBuilding();
            var drill = FicctModulo236.Destruction.FireDrillManager.Instance;
            if (drill != null && drill.IsDrillActive)
                drill.ResetFireDrill();
            var godzilla = GodzillaFicctDirector.Instance ?? FindFirstObjectByType<GodzillaFicctDirector>();
            if (godzilla != null)
                godzilla.ResetEvent();
            _hud?.SetHorrorAlert(false);
            foreach (var npc in FindObjectsByType<NPC.HumanNpcController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                npc.ResetNpcState();
            foreach (var gator in FindObjectsByType<NPC.AlligatorController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                gator.ResetAlligator();
            RespawnAtParking();
            if (_view != null) _view.SetCursorLock(true);
            _inventory?.Notify("Partida reiniciada en el parqueo", false);
        }

        public void RespawnAtParking()
        {
            TeleportTo(ParkingSpawnPosition);
            transform.rotation = ParkingSpawnRotation;
            if (_view != null)
            {
                _view.Yaw = ParkingSpawnRotation.eulerAngles.y;
                _view.Pitch = 0f;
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
