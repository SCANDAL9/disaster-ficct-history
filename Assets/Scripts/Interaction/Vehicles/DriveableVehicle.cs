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
        [SerializeField] private float maxSteerAngle = 34f;
        [SerializeField] private float steerSensitivity = 4.0f;
        [SerializeField] private float yawTurnRate = 78f;

        [Header("Suspension & Stability")]
        [SerializeField] private float suspensionRestLength = 0.22f;
        [SerializeField] private float springStrength = 15000f;
        [SerializeField] private float springDamping = 4000f;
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
        private IVehicleInputProvider _inputProvider;
        private VehicleInputState _currentInput;
        private Transform[] _suspensionWheels = new Transform[0];
        private readonly RaycastHit[] _suspensionHits = new RaycastHit[16];
        private int _groundedWheelCount;

        private float _currentSteerAngle;
        private float _engineRpm = 900f;
        private bool _isBeingDriven;
        private bool _hornActive;
        private float _hornTimer;

        public bool IsBeingDriven => _isBeingDriven;
        public string VehicleName => vehicleName;
        public float CurrentSpeedKmh => _rb != null ? Mathf.Abs(Vector3.Dot(_rb.linearVelocity, transform.forward) * 3.6f) : 0f;
        public int GroundedWheelCount => _groundedWheelCount;
        public float EngineRpm => _engineRpm;
        public bool HeadlightsOn => _visuals != null && _visuals.HeadlightsOn;
        public string CurrentGear
        {
            get
            {
                if (!_isBeingDriven || _currentInput.Handbrake) return "P";
                if (_rb != null && Vector3.Dot(_rb.linearVelocity, transform.forward) < -0.4f) return "R";
                return "D";
            }
        }

        public void SetInputProvider(IVehicleInputProvider provider) => _inputProvider = provider;
        public void SetBeingDrivenForTesting(bool beingDriven) => _isBeingDriven = beingDriven;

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
            _suspensionWheels = vType == VehicleType.Motorcycle
                ? new[] { wFL, wRL }
                : new[] { wFL, wFR, wRL, wRR };
            ConfigureSuspension();

            if (vehicleType == VehicleType.Motorcycle)
            {
                maxSpeedKmh = 92f;
                acceleration = 28f;
                reverseSpeedKmh = 12f;
                maxSteerAngle = 36f;
                steerSensitivity = 5.5f;
                yawTurnRate = 118f;
                tireGrip = 13.5f;
                _chaseCam.Configure(4.2f, 1.75f);
            }
            else if (vehicleType == VehicleType.SUV)
            {
                maxSpeedKmh = 68f;
                acceleration = 16.5f;
                reverseSpeedKmh = 22f;
                maxSteerAngle = 30f;
                steerSensitivity = 3.0f;
                yawTurnRate = 62f;
                tireGrip = 9.0f;
                _chaseCam.Configure(5.8f, 2.3f);
            }
            else
            {
                maxSpeedKmh = 78f;
                acceleration = 20f;
                reverseSpeedKmh = 26f;
                maxSteerAngle = 34f;
                steerSensitivity = 4.0f;
                yawTurnRate = 78f;
                tireGrip = 11.5f;
                _chaseCam.Configure(5.4f, 2.0f);
            }
        }

        private void Awake()
        {
            EnsureComponents();
            if (_suspensionWheels.Length == 0 && _visuals != null)
                _suspensionWheels = _visuals.GetWheelAnchors();
            ConfigureSuspension();
        }

        private void EnsureComponents()
        {
            if (_rb == null)
            {
                _rb = GetComponent<Rigidbody>();
                if (_rb != null)
                {
                    _rb.interpolation = RigidbodyInterpolation.Interpolate;
                    _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                }
            }
            if (_audioSynth == null) _audioSynth = GetComponent<VehicleAudioSynthesizer>();
            if (_visuals == null) _visuals = GetComponent<VehicleVisuals>();
            if (_chaseCam == null) _chaseCam = GetComponent<VehicleChaseCamera>();
            if (_inputProvider == null) _inputProvider = GetComponent<IVehicleInputProvider>() ?? gameObject.AddComponent<UnifiedInputProvider>();
        }

        private void Update()
        {
            EnsureComponents();
            if (_isBeingDriven)
            {
                _currentInput = _inputProvider != null ? _inputProvider.GetVehicleInput() : default;
                HandleDriverInput(_currentInput);
            }
            else
            {
                _currentInput = default;
            }

            float forwardSpeed = _rb != null ? Vector3.Dot(_rb.linearVelocity, transform.forward) : 0f;
            bool brakingOrReversing = _currentInput.Handbrake || _currentInput.BrakeReverse > 0.05f;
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

            ApplyArcadePhysics(_currentInput);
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

            // Notify player controller and seat visible character at driverSeatLocalPos
            player.SetInVehicle(true, transform, driverSeatLocalPos);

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
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }

        private void HandleDriverInput(VehicleInputState input)
        {
            // Exit vehicle with action
            if (input.ExitVehicle)
            {
                Exit();
                return;
            }

            // Toggle Headlights
            if (input.ToggleHeadlights)
            {
                _visuals.SetHeadlights(!_visuals.HeadlightsOn);
            }

            // Horn
            if (input.Horn)
            {
                _hornActive = true;
                _hornTimer = 0.15f;
            }
            else
            {
                _hornTimer -= Time.deltaTime;
                if (_hornTimer <= 0f) _hornActive = false;
            }

            // Smoothly auto-center camera behind vehicle if moving
            float forwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            if (Mathf.Abs(forwardSpeed) > 1.5f)
            {
                float targetYaw = transform.eulerAngles.y;
                _chaseCam.Yaw = Mathf.LerpAngle(_chaseCam.Yaw, targetYaw, Time.deltaTime * 2.5f);
            }
        }

        private void ApplyArcadePhysics(VehicleInputState input)
        {
            float steerInput = input.Steering;
            float accelInput = input.Throttle - input.BrakeReverse;
            bool handbrake = input.Handbrake;

            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;
            Vector3 up = transform.up;

            float forwardSpeed = Vector3.Dot(_rb.linearVelocity, fwd);
            float forwardSpeedKmh = forwardSpeed * 3.6f;

            // Speed-sensitive steering angle
            float speedFactor = Mathf.Clamp01(1f - (Mathf.Abs(forwardSpeedKmh) / (maxSpeedKmh * 1.2f)) * 0.55f);
            float targetSteer = steerInput * maxSteerAngle * speedFactor;
            _currentSteerAngle = Mathf.Lerp(_currentSteerAngle, targetSteer, Time.fixedDeltaTime * steerSensitivity * 3f);

            // 1. Suspension & Ground Contact: each wheel supports the chassis independently.
            bool isGrounded = ApplyWheelSuspension();

            // 2. Drive & Acceleration
            if (isGrounded)
            {
                if (handbrake)
                {
                    // Strong braking
                    Vector3 brake = -_rb.linearVelocity * brakeForce * 0.6f;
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
                Vector3 lateralVel = Vector3.Dot(_rb.linearVelocity, right) * right;
                float grip = handbrake ? tireGrip * 0.22f : tireGrip;
                _rb.AddForce(-lateralVel * grip, ForceMode.Acceleration);

                // 4. Realistic bicycle/Ackermann steering yaw & motorcycle banking
                float absSpeed = Mathf.Abs(forwardSpeed);
                float deltaYaw = 0f;
                if (absSpeed > 0.25f && Mathf.Abs(_currentSteerAngle) > 0.1f)
                {
                    float turnDir = forwardSpeed >= 0f ? 1f : -1f;
                    float lowSpeedRamp = Mathf.Clamp01(absSpeed / 3.5f);
                    float highSpeedDamp = Mathf.Lerp(1.0f, 0.58f, Mathf.Clamp01(Mathf.Abs(forwardSpeedKmh) / maxSpeedKmh));
                    float steerNorm = _currentSteerAngle / maxSteerAngle;
                    deltaYaw = steerNorm * yawTurnRate * lowSpeedRamp * highSpeedDamp * turnDir * Time.fixedDeltaTime;
                }

                Vector3 euler = transform.rotation.eulerAngles;
                float newYaw = euler.y + deltaYaw;
                float targetRoll = 0f;
                if (vehicleType == VehicleType.Motorcycle)
                {
                    targetRoll = -(_currentSteerAngle / maxSteerAngle) * Mathf.Clamp01(Mathf.Abs(forwardSpeedKmh) / 18f) * 26f;
                }
                float newRoll = Mathf.LerpAngle(euler.z, targetRoll, Time.fixedDeltaTime * 7f);
                float newPitch = Mathf.LerpAngle(euler.x, 0f, Time.fixedDeltaTime * 8f);
                _rb.angularVelocity = Vector3.zero;
                _rb.MoveRotation(Quaternion.Euler(newPitch, newYaw, newRoll));
            }
            else
            {
                // Airborne stabilization
                Vector3 euler = transform.rotation.eulerAngles;
                _rb.MoveRotation(Quaternion.Euler(Mathf.LerpAngle(euler.x, 0f, Time.fixedDeltaTime * 4f), euler.y, Mathf.LerpAngle(euler.z, 0f, Time.fixedDeltaTime * 4f)));
            }

            // Update Engine RPM for synthesized sound
            float targetRpm = 850f + (Mathf.Abs(forwardSpeedKmh) / maxSpeedKmh) * 3600f + (Mathf.Abs(accelInput) * 800f);
            _engineRpm = Mathf.Lerp(_engineRpm, targetRpm, Time.fixedDeltaTime * 7f);
        }

        private void ConfigureSuspension()
        {
            if (_rb == null || _suspensionWheels == null) return;

            int wheelCount = 0;
            foreach (Transform wheel in _suspensionWheels)
            {
                if (wheel != null) wheelCount++;
            }

            if (wheelCount == 0) return;

            float travel = Mathf.Max(0.05f, suspensionRestLength);
            float sprungMass = Mathf.Max(0.01f, _rb.mass) / wheelCount;
            springStrength = Mathf.Max(0.01f, _rb.mass) * Physics.gravity.magnitude / (wheelCount * travel);
            springDamping = 2f * Mathf.Sqrt(springStrength * sprungMass) * 0.8f;
        }

        private bool ApplyWheelSuspension()
        {
            _groundedWheelCount = 0;
            if (_suspensionWheels == null || _suspensionWheels.Length == 0) return false;

            float wheelRadius = vehicleType == VehicleType.Motorcycle ? 0.30f : 0.29f;
            float travel = Mathf.Max(0.05f, suspensionRestLength);
            float rayDistance = wheelRadius + travel;

            foreach (Transform wheel in _suspensionWheels)
            {
                if (wheel == null) continue;

                int hitCount = Physics.RaycastNonAlloc(
                    wheel.position,
                    Vector3.down,
                    _suspensionHits,
                    rayDistance,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);

                bool foundGround = false;
                RaycastHit groundHit = default;
                for (int i = 0; i < hitCount; i++)
                {
                    Collider hitCollider = _suspensionHits[i].collider;
                    if (hitCollider == null || hitCollider.attachedRigidbody == _rb) continue;
                    if (!foundGround || _suspensionHits[i].distance < groundHit.distance)
                    {
                        groundHit = _suspensionHits[i];
                        foundGround = true;
                    }
                }

                if (!foundGround) continue;

                float compression = travel + wheelRadius - groundHit.distance;
                if (compression <= 0f) continue;

                _groundedWheelCount++;
                float dampingForce = Vector3.Dot(_rb.GetPointVelocity(wheel.position), groundHit.normal) * springDamping;
                float springForce = Mathf.Max(0f, compression * springStrength - dampingForce);
                _rb.AddForceAtPosition(groundHit.normal * springForce, wheel.position, ForceMode.Force);
            }

            return _groundedWheelCount > 0;
        }
    }
}
