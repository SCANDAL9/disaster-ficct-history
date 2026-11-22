using System;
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

        [Header("Visual & Functional Bindings")]
        [SerializeField] private Transform wheelFL;
        [SerializeField] private Transform wheelFR;
        [SerializeField] private Transform wheelRL;
        [SerializeField] private Transform wheelRR;
        [SerializeField] private Transform steeringMechanism; // Steering wheel (car) or SteeringFork (moto)
        [SerializeField] private Light[] headlights;
        [SerializeField] private Renderer[] taillights;
        [SerializeField] private Vector3 driverSeatLocalPos = new Vector3(-0.38f, 0.60f, -0.10f);
        [SerializeField] private Vector3 exitOffsetLocal = new Vector3(-1.45f, 0.10f, 0f);

        private Rigidbody _rb;
        private AudioSource _audioSource;
        private FirstPersonController _activeDriver;
        private Camera _driverCamera;

        private float _currentSteerAngle;
        private float _wheelSpinAngle;
        private float _engineRpm = 900f;
        private bool _isBeingDriven;
        private bool _headlightsOn;
        private bool _hornActive;
        private float _hornTimer;

        // Camera Orbit Controls
        private float _camYaw;
        private float _camPitch = 12f;
        private float _camDistance = 5.6f;
        private float _camHeight = 2.1f;
        private Vector3 _currentCamPos;

        // Audio synthesizer variables
        private double _phaseEngine;
        private double _phaseHorn;
        private int _sampleRate = 44100;

        public bool IsBeingDriven => _isBeingDriven;
        public string PromptLabel => vehicleType == VehicleType.Motorcycle
            ? $"<b>[E] Montar {vehicleName}</b>"
            : $"<b>[E] Conducir {vehicleName}</b>";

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
            vehicleType = vType;
            vehicleName = vName;
            wheelFL = wFL;
            wheelFR = wFR;
            wheelRL = wRL;
            wheelRR = wRR;
            steeringMechanism = steerMech;
            headlights = lights;
            taillights = tails;
            driverSeatLocalPos = seatPos;
            exitOffsetLocal = exitPos;

            if (vehicleType == VehicleType.Motorcycle)
            {
                maxSpeedKmh = 85f;
                acceleration = 24f;
                maxSteerAngle = 28f;
                _camDistance = 4.2f;
                _camHeight = 1.75f;
            }
            else if (vehicleType == VehicleType.SUV)
            {
                maxSpeedKmh = 68f;
                acceleration = 16f;
                _camDistance = 5.8f;
                _camHeight = 2.3f;
            }
            else
            {
                maxSpeedKmh = 75f;
                acceleration = 19f;
                _camDistance = 5.4f;
                _camHeight = 2.0f;
            }
        }

        private void Awake()
        {
            EnsureComponents();
            SetHeadlights(false);
        }

        private void EnsureComponents()
        {
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_audioSource == null)
            {
                _audioSource = GetComponent<AudioSource>();
                if (_audioSource == null)
                    _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 0.75f;
                _audioSource.minDistance = 3f;
                _audioSource.maxDistance = 45f;
                _audioSource.playOnAwake = false;
                _audioSource.loop = true;
            }
            if (_sampleRate <= 0)
                _sampleRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 44100;
        }

        private void Update()
        {
            if (!_isBeingDriven) return;

            HandleDriverInput();
            UpdateVisualSteeringAndWheels();
            UpdateHeadlightsAndTaillights();
        }

        private void LateUpdate()
        {
            if (_isBeingDriven && _driverCamera != null)
            {
                UpdateChaseCamera();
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
        }

        public void Interact(FirstPersonController interactor)
        {
            if (!IsBeingDriven)
                Enter(interactor);
        }

        public void Enter(FirstPersonController player)
        {
            EnsureComponents();
            _activeDriver = player;
            _driverCamera = player.PlayerCamera;
            _isBeingDriven = true;

            // Notify player controller
            player.SetInVehicle(true, transform);

            // Setup camera starting orientation behind car
            _camYaw = transform.eulerAngles.y;
            _camPitch = 14f;
            _currentCamPos = transform.position - transform.forward * _camDistance + Vector3.up * _camHeight;

            // Start synthesized audio
            if (_audioSource != null && !_audioSource.isPlaying)
                _audioSource.Play();

            SetHeadlights(true);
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
            if (_audioSource != null && _audioSource.isPlaying)
                _audioSource.Stop();
            SetHeadlights(false);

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
                SetHeadlights(!_headlightsOn);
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

            _camYaw += mx + keyTurn;
            _camPitch = Mathf.Clamp(_camPitch - my, -10f, 65f);

            // Smoothly auto-center camera behind vehicle if no camera input
            bool hasCamInput = Mathf.Abs(mx) > 0.05f || Mathf.Abs(my) > 0.05f || Mathf.Abs(keyTurn) > 0.01f;
            float forwardSpeed = Vector3.Dot(_rb.velocity, transform.forward);
            if (!hasCamInput && Mathf.Abs(forwardSpeed) > 1.5f)
            {
                float targetYaw = transform.eulerAngles.y;
                _camYaw = Mathf.LerpAngle(_camYaw, targetYaw, Time.deltaTime * 2.5f);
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
            Vector3 groundNormal = Vector3.up;

            Transform[] wheels = vehicleType == VehicleType.Motorcycle
                ? new Transform[] { wheelFL, wheelRL }
                : new Transform[] { wheelFL, wheelFR, wheelRL, wheelRR };

            int groundedCount = 0;
            foreach (Transform w in wheels)
            {
                if (w == null) continue;
                Vector3 rayOrigin = w.position + up * 0.25f;
                if (Physics.Raycast(rayOrigin, -up, out RaycastHit hit, suspensionRestLength + 0.25f))
                {
                    groundedCount++;
                    float compression = (suspensionRestLength + 0.25f) - hit.distance;
                    float springForce = compression * (springStrength / wheels.Length);
                    float damperForce = Vector3.Dot(_rb.GetPointVelocity(w.position), hit.normal) * (springDamping / wheels.Length);
                    float totalSuspension = Mathf.Max(0f, springForce - damperForce);

                    _rb.AddForceAtPosition(hit.normal * totalSuspension, w.position);
                    groundNormal = hit.normal;
                }
            }

            isGrounded = groundedCount > 0;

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

        private void UpdateVisualSteeringAndWheels()
        {
            float forwardSpeed = Vector3.Dot(_rb.velocity, transform.forward);
            float dt = Time.deltaTime;

            // Accumulate wheel spin angle
            float wheelRadius = vehicleType == VehicleType.Motorcycle ? 0.30f : 0.29f;
            _wheelSpinAngle += (forwardSpeed / wheelRadius) * Mathf.Rad2Deg * dt;

            // Spin rear wheels
            if (wheelRL != null) wheelRL.localRotation = Quaternion.Euler(_wheelSpinAngle, 0f, 0f);
            if (wheelRR != null) wheelRR.localRotation = Quaternion.Euler(_wheelSpinAngle, 0f, 0f);

            // Front wheels: steer yaw + spin pitch
            if (vehicleType == VehicleType.Motorcycle)
            {
                // In motorcycle, the whole steeringMechanism (fork + handlebars + front wheel) turns
                if (steeringMechanism != null)
                {
                    steeringMechanism.localRotation = Quaternion.Euler(0f, _currentSteerAngle, 0f);
                }
                if (wheelFL != null)
                {
                    wheelFL.localRotation = Quaternion.Euler(_wheelSpinAngle, 0f, 0f);
                }
            }
            else
            {
                // Car: Front wheels steer and spin
                if (wheelFL != null) wheelFL.localRotation = Quaternion.Euler(_wheelSpinAngle, _currentSteerAngle, 0f);
                if (wheelFR != null) wheelFR.localRotation = Quaternion.Euler(_wheelSpinAngle, _currentSteerAngle, 0f);

                // Car: Steering wheel rotates
                if (steeringMechanism != null)
                {
                    steeringMechanism.localRotation = Quaternion.Euler(65f, 0f, -_currentSteerAngle * 3.5f);
                }
            }
        }

        private void UpdateHeadlightsAndTaillights()
        {
            // Taillights brighten when braking or reversing
            bool brakingOrReversing = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.S);
            Color tailColor = brakingOrReversing ? new Color(1.0f, 0.08f, 0.08f) : new Color(0.45f, 0.04f, 0.04f);

            if (taillights != null)
            {
                foreach (var r in taillights)
                {
                    if (r != null && r.material != null)
                    {
                        if (r.material.HasProperty("_Color")) r.material.SetColor("_Color", tailColor);
                        if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", tailColor);
                    }
                }
            }
        }

        private void SetHeadlights(bool on)
        {
            _headlightsOn = on;
            if (headlights != null)
            {
                foreach (Light l in headlights)
                {
                    if (l != null) l.enabled = on;
                }
            }
        }

        private void UpdateChaseCamera()
        {
            Quaternion camRot = Quaternion.Euler(_camPitch, _camYaw, 0f);
            Vector3 desiredOffset = camRot * new Vector3(0f, 0f, -_camDistance);
            Vector3 targetPivot = transform.position + Vector3.up * _camHeight;

            // Smooth camera position with collision avoidance
            Vector3 desiredPos = targetPivot + desiredOffset;
            if (Physics.SphereCast(targetPivot, 0.25f, desiredOffset.normalized, out RaycastHit hit, _camDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(transform))
                {
                    desiredPos = targetPivot + desiredOffset.normalized * Mathf.Max(1.0f, hit.distance - 0.2f);
                }
            }

            _currentCamPos = Vector3.Lerp(_currentCamPos, desiredPos, Time.deltaTime * 14f);
            _driverCamera.transform.position = _currentCamPos;
            _driverCamera.transform.rotation = Quaternion.LookRotation((targetPivot - _currentCamPos).normalized);
        }

        // Procedural Audio Synthesizer (Engine hum & Horn)
        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (!_isBeingDriven) return;

            double engineFreq = _engineRpm / 60.0 * 2.8; // Harmonic engine frequency
            double hornFreq = 440.0;                     // Concert A horn tone

            double engineIncrement = engineFreq * 2.0 * Math.PI / _sampleRate;
            double hornIncrement = hornFreq * 2.0 * Math.PI / _sampleRate;

            for (int i = 0; i < data.Length; i += channels)
            {
                _phaseEngine += engineIncrement;
                if (_phaseEngine > 2.0 * Math.PI) _phaseEngine -= 2.0 * Math.PI;

                // Rich engine wave (sine + triangle harmonics)
                float engineSample = (float)(Math.Sin(_phaseEngine) * 0.16 + Math.Sin(_phaseEngine * 2.0) * 0.08);

                float hornSample = 0f;
                if (_hornActive)
                {
                    _phaseHorn += hornIncrement;
                    if (_phaseHorn > 2.0 * Math.PI) _phaseHorn -= 2.0 * Math.PI;
                    hornSample = (float)(Math.Sin(_phaseHorn) * 0.28 + Math.Sin(_phaseHorn * 1.25) * 0.22);
                }

                float finalSample = engineSample + hornSample;
                for (int c = 0; c < channels; c++)
                {
                    data[i + c] = finalSample;
                }
            }
        }

        private void OnGUI()
        {
            if (!_isBeingDriven) return;

            float speedKmh = Mathf.Abs(Vector3.Dot(_rb.velocity, transform.forward) * 3.6f);
            string gear = "D";
            float fwd = Vector3.Dot(_rb.velocity, transform.forward);
            if (Input.GetKey(KeyCode.Space)) gear = "P";
            else if (fwd < -0.4f) gear = "R";

            string lightsText = _headlightsOn ? "<color=#88FF88>ON</color>" : "<color=#888888>OFF</color>";

            // Dashboard HUD Box
            GUI.Box(new Rect(Screen.width * 0.5f - 210, Screen.height - 110, 420, 95), "");

            GUI.Label(new Rect(Screen.width * 0.5f - 195, Screen.height - 105, 390, 26),
                $"<b>{vehicleName.ToUpper()}</b>  |  Marcha: <b>[{gear}]</b>  |  Luces: {lightsText}");

            GUI.Label(new Rect(Screen.width * 0.5f - 195, Screen.height - 78, 390, 32),
                $"<size=22><b>{speedKmh:0}</b></size> <size=13>KM/H</size>    |  RPM: {_engineRpm:0}");

            GUI.Label(new Rect(Screen.width * 0.5f - 195, Screen.height - 46, 390, 26),
                "<size=11>WASD: Conducir | Espacio: Freno de mano | F: Luces | H: Bocina | <b>[E] Salir</b></size>");
        }
    }
}
