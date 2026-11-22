using UnityEngine;

namespace FicctModulo236.Interaction
{
    public enum VehicleType
    {
        Car,
        SUV,
        Motorcycle
    }

    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(VehicleHUD))]
    [RequireComponent(typeof(VehicleAudioSynthesizer))]
    [RequireComponent(typeof(VehicleVisuals))]
    [RequireComponent(typeof(VehicleChaseCamera))]
    public class DriveableVehicle : MonoBehaviour, IInteractable
    {
        [Header("Vehicle Specifications")]
        [SerializeField] private VehicleType vehicleType = VehicleType.Car;
        [SerializeField] private string vehicleName = "Vehículo";
        [SerializeField] private float maxSpeedKmh = 72f;
        [SerializeField] private float acceleration = 18f;
        [SerializeField] private float reverseSpeedKmh = 24f;
        [SerializeField] private float brakeForce = 28f;
        [SerializeField] private float maxSteerAngle = 32f;
        [SerializeField] private float steerSensitivity = 3.2f;

        [Header("Suspension & Stability")]
        [SerializeField] private float suspensionRestLength = 0.55f;
        [SerializeField] private float springStrength = 42000f;
        [SerializeField] private float springDamping = 3800f;
        [SerializeField] private float tireGrip = 9.5f;

        [Header("Driver Seat & Exit")]
        [SerializeField] private Vector3 driverSeatLocalPos = new Vector3(-0.38f, 0.60f, -0.10f);
        [SerializeField] private Vector3 exitOffsetLocal = new Vector3(-1.45f, 0.10f, 0f);

        private Rigidbody _rb;
        private VehicleAudioSynthesizer _audioSynth;
        private VehicleVisuals _visuals;
        private VehicleChaseCamera _chaseCam;
        private FirstPersonController _activeDriver;
        private Camera _driverCamera;

        private float _currentSteerAngle;
        private float _engineRpm = 900f;
        private bool _isBeingDriven;
        private bool _hornActive;
        private float _hornTimer;

        public bool IsBeingDriven => _isBeingDriven;
        public string VehicleName => vehicleName;
        public float CurrentSpeedKmh => _rb != null ? Mathf.Abs(Vector3.Dot(_rb.velocity, transform.forward) * 3.6f) : 0f;
        public float EngineRpm => _engineRpm;
        public bool HeadlightsOn => _visuals != null && _visuals.HeadlightsOn;
        public string CurrentGear
        {
            get
            {
                if (Input.GetKey(KeyCode.Space)) return "P";
                if (_rb != null && Vector3.Dot(_rb.velocity, transform.forward) < -0.4f) return "R";
                return "D";
            }
        }

        public string PromptLabel => _isBeingDriven
            ? string.Empty
            : (vehicleType == VehicleType.Motorcycle
                ? $"<b>[E] Montar {vehicleName}</b>"
                : $"<b>[E] Conducir {vehicleName}</b>");

        public void InitializeVehicle(
            VehicleType vType,
            string vName,
            Transform wFL, Transform wFR, Transform wRL, Transform wRR,
            Transform steerMech,
            Light[] lights,
            Renderer[] tails,
            Vector3 seatPos,
            Vector3 exitPos)
        {
            EnsureComponents();
            vehicleType = vType;
            vehicleName = vName;
            driverSeatLocalPos = seatPos;
            exitOffsetLocal = exitPos;

            _visuals.Initialize(vType, wFL, wFR, wRL, wRR, steerMech, lights, tails);

            if (vehicleType == VehicleType.Motorcycle)
            {
                maxSpeedKmh = 85f;
                acceleration = 24f;
                maxSteerAngle = 28f;
                _chaseCam.Configure(4.2f, 1.75f);
            }
            else if (vehicleType == VehicleType.SUV)
            {
                maxSpeedKmh = 68f;
                acceleration = 16f;
                _chaseCam.Configure(5.8f, 2.3f);
            }
            else
            {
                maxSpeedKmh = 75f;
                acceleration = 19f;
                _chaseCam.Configure(5.4f, 2.0f);
            }
        }

        private void Awake()
        {
            EnsureComponents();
        }

        private void EnsureComponents()
        {
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_audioSynth == null) _audioSynth = GetComponent<VehicleAudioSynthesizer>();
            if (_visuals == null) _visuals = GetComponent<VehicleVisuals>();
            if (_chaseCam == null) _chaseCam = GetComponent<VehicleChaseCamera>();
        }

        private void Update()
        {
            if (!_isBeingDriven) return;

            HandleDriverInput();

            float forwardSpeed = _rb != null ? Vector3.Dot(_rb.velocity, transform.forward) : 0f;
            bool brakingOrReversing = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.S);
            _visuals.UpdateVisuals(forwardSpeed, _currentSteerAngle, brakingOrReversing, Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (_isBeingDriven && _driverCamera != null)
            {
                _chaseCam.UpdateCamera(_driverCamera, transform, Time.deltaTime);
            }
        }

        private void FixedUpdate()
        {
            if (!_isBeingDriven)
            {
                // Idle stabilization
                _rb.angularVelocity *= 0.92f;
                return;
            }

            ApplyArcadePhysics();
            _audioSynth.SetAudioState(_engineRpm, _hornActive);
        }

        public void Interact(GameObject interactor)
        {
            if (!IsBeingDriven && interactor != null)
            {
                var player = interactor.GetComponent<FirstPersonController>();
                if (player != null)
                    Enter(player);
            }
        }

        public void Enter(FirstPersonController player)
        {
            EnsureComponents();
            _activeDriver = player;
            _driverCamera = player.PlayerCamera;
            _isBeingDriven = true;

            // Notify player controller
            player.SetInVehicle(true, transform);

            // Initialize chase camera
            _chaseCam.ResetPosition(transform, _driverCamera);

            // Start synthesized audio & turn on headlights
            _audioSynth.StartAudio();
            _visuals.SetHeadlights(true);
        }

        public void Exit()
        {
            EnsureComponents();
            if (!_isBeingDriven || _activeDriver == null) return;

            // Calculate safe exit position on driver's side
            Vector3 exitPos = transform.TransformPoint(exitOffsetLocal);

            // Raycast down to place driver on firm ground
            if (Physics.Raycast(exitPos + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 4f))
            {
                exitPos = hit.point + Vector3.up * 0.1f;
            }

            _activeDriver.transform.position = exitPos;
            _activeDriver.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y - 90f, 0f);
            _activeDriver.SetInVehicle(false, null);

            _isBeingDriven = false;
            _activeDriver = null;
            _driverCamera = null;

            // Stop audio & headlights
            _audioSynth.StopAudio();
            _visuals.SetHeadlights(false);

            // Apply handbrake to leave vehicle stationary
            if (_rb != null)
            {
                _rb.velocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }

        private void HandleDriverInput()
        {
            // Exit vehicle with [E] or [Escape]
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
            {
                Exit();
                return;
            }

            // Toggle Headlights with [F] or [L]
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.L))
            {
                _visuals.SetHeadlights(!_visuals.HeadlightsOn);
            }

            // Horn with [H]
            if (Input.GetKey(KeyCode.H))
            {
                _hornActive = true;
                _hornTimer = 0.15f;
            }
            else
            {
                _hornTimer -= Time.deltaTime;
                if (_hornTimer <= 0f) _hornActive = false;
            }

            // Camera orbit with Mouse or Keyboard Arrow keys
            float mx = Input.GetAxisRaw("Mouse X") * 2.2f;
            float my = Input.GetAxisRaw("Mouse Y") * 1.8f;

            float keyTurn = 0f;
            if (Input.GetKey(KeyCode.RightArrow)) keyTurn += 85f * Time.deltaTime;
            if (Input.GetKey(KeyCode.LeftArrow)) keyTurn -= 85f * Time.deltaTime;

            _chaseCam.Yaw += mx + keyTurn;
            _chaseCam.Pitch = Mathf.Clamp(_chaseCam.Pitch - my, -10f, 65f);

            // Smoothly auto-center camera behind vehicle if no camera input
            bool hasCamInput = Mathf.Abs(mx) > 0.05f || Mathf.Abs(my) > 0.05f || Mathf.Abs(keyTurn) > 0.01f;
            float forwardSpeed = Vector3.Dot(_rb.velocity, transform.forward);
            if (!hasCamInput && Mathf.Abs(forwardSpeed) > 1.5f)
            {
                float targetYaw = transform.eulerAngles.y;
                _chaseCam.Yaw = Mathf.LerpAngle(_chaseCam.Yaw, targetYaw, Time.deltaTime * 2.5f);
            }
        }

        private void ApplyArcadePhysics()
        {
            // Inputs: Locomotion strictly WASD
            float steerInput = 0f;
            if (Input.GetKey(KeyCode.D)) steerInput += 1f;
            if (Input.GetKey(KeyCode.A)) steerInput -= 1f;

            float accelInput = 0f;
            if (Input.GetKey(KeyCode.W)) accelInput += 1f;
            if (Input.GetKey(KeyCode.S)) accelInput -= 1f;

            bool handbrake = Input.GetKey(KeyCode.Space);

            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;
            Vector3 up = transform.up;

            float forwardSpeed = Vector3.Dot(_rb.velocity, fwd);
            float forwardSpeedKmh = forwardSpeed * 3.6f;

            // Speed-sensitive steering angle
            float speedFactor = Mathf.Clamp01(1f - (Mathf.Abs(forwardSpeedKmh) / (maxSpeedKmh * 1.2f)) * 0.55f);
            float targetSteer = steerInput * maxSteerAngle * speedFactor;
            _currentSteerAngle = Mathf.Lerp(_currentSteerAngle, targetSteer, Time.fixedDeltaTime * steerSensitivity * 3f);

            // 1. Suspension & Ground Contact
            bool isGrounded = false;
            float rayDist = suspensionRestLength + 0.25f;

            // Quick Raycast check at vehicle center/sides for ground contact
            if (Physics.Raycast(transform.position + up * 0.5f, -up, out RaycastHit centerHit, rayDist + 0.5f))
            {
                isGrounded = true;
                float compression = (rayDist + 0.5f) - centerHit.distance;
                float springForce = compression * springStrength;
                float damperForce = Vector3.Dot(_rb.velocity, centerHit.normal) * springDamping;
                float totalSuspension = Mathf.Max(0f, springForce - damperForce);
                _rb.AddForce(centerHit.normal * totalSuspension, ForceMode.Force);
            }

            // 2. Drive & Acceleration
            if (isGrounded)
            {
                if (handbrake)
                {
                    // Strong braking
                    Vector3 brake = -_rb.velocity * brakeForce * 0.6f;
                    _rb.AddForce(brake, ForceMode.Acceleration);
                }
                else if (accelInput > 0.05f)
                {
                    // Accelerate Forward
                    if (forwardSpeedKmh < maxSpeedKmh)
                    {
                        float power = acceleration * accelInput;
                        _rb.AddForce(fwd * power, ForceMode.Acceleration);
                    }
                }
                else if (accelInput < -0.05f)
                {
                    // Braking or Reversing
                    if (forwardSpeed > 0.8f)
                    {
                        // Brake while moving forward
                        _rb.AddForce(-fwd * brakeForce, ForceMode.Acceleration);
                    }
                    else if (forwardSpeedKmh > -reverseSpeedKmh)
                    {
                        // Reverse
                        _rb.AddForce(fwd * (acceleration * 0.65f * accelInput), ForceMode.Acceleration);
                    }
                }
                else
                {
                    // Rolling resistance / coasting drag
                    _rb.AddForce(-fwd * forwardSpeed * 0.45f, ForceMode.Acceleration);
                }

                // 3. Lateral Friction (eliminates excessive sliding while allowing controlled drift)
                Vector3 lateralVel = Vector3.Dot(_rb.velocity, right) * right;
                float grip = handbrake ? tireGrip * 0.22f : tireGrip;
                _rb.AddForce(-lateralVel * grip, ForceMode.Acceleration);

                // 4. Steering Yaw Torque
                if (Mathf.Abs(_currentSteerAngle) > 0.1f)
                {
                    float turnDir = Mathf.Sign(forwardSpeed >= -0.2f ? 1f : -1f);
                    float turnFactor = Mathf.Clamp(Mathf.Abs(forwardSpeed) * 0.35f, 0.25f, 1.35f);
                    float turnTorque = (_currentSteerAngle / maxSteerAngle) * 3.4f * turnDir * turnFactor;
                    _rb.AddTorque(up * turnTorque, ForceMode.Acceleration);
                }
            }

            // 5. Upright Self-Righting Stabilization (prevents glitchy rollovers)
            Vector3 predictedUp = Quaternion.AngleAxis(
                _rb.angularVelocity.magnitude * Mathf.Rad2Deg * 0.1f / 10f,
                _rb.angularVelocity
            ) * transform.up;

            Vector3 torqueVector = Vector3.Cross(predictedUp, Vector3.up);
            _rb.AddTorque(torqueVector * 45f, ForceMode.Acceleration);

            // 6. Motorcycle Banking / Lean into turns
            if (vehicleType == VehicleType.Motorcycle)
            {
                float targetRoll = -(_currentSteerAngle / maxSteerAngle) * Mathf.Clamp01(Mathf.Abs(forwardSpeedKmh) / 20f) * 22f;
                Quaternion currentRot = transform.rotation;
                Vector3 euler = currentRot.eulerAngles;
                euler.z = Mathf.LerpAngle(euler.z, targetRoll, Time.fixedDeltaTime * 6f);
                _rb.MoveRotation(Quaternion.Euler(euler.x, euler.y, euler.z));
            }

            // Update Engine RPM for synthesized sound
            float targetRpm = 850f + (Mathf.Abs(forwardSpeedKmh) / maxSpeedKmh) * 3600f + (Mathf.Abs(accelInput) * 800f);
            _engineRpm = Mathf.Lerp(_engineRpm, targetRpm, Time.fixedDeltaTime * 7f);
        }
    }
}
