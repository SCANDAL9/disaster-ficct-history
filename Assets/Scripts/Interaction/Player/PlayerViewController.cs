using UnityEngine;
using Unity.Cinemachine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Manages player camera view, yaw/pitch rotation, cursor locking,
    /// and Cinemachine 3.x dual-mode (1st-person / 3rd-person) camera positioning
    /// with obstacle collision avoidance and legacy math fallback.
    /// Completely decoupled from locomotion physics and character controller movement.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerViewController : MonoBehaviour
    {
        [Header("Camera & View Settings")]
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float thirdPersonDistance = 3.5f;
        [SerializeField] private float thirdPersonHeight = 1.65f;
        [SerializeField] private float minPitch1st = -80f;
        [SerializeField] private float maxPitch1st = 80f;
        [SerializeField] private float minPitch3rd = -35f;
        [SerializeField] private float maxPitch3rd = 65f;

        [Header("Cinemachine References")]
        [SerializeField] private GameObject cinemachineCameraTarget;
        [SerializeField] private CinemachineCamera firstPersonVcam;
        [SerializeField] private CinemachineCamera thirdPersonVcam;

        private Camera _cam;
        private CinemachineBrain _brain;
        private GameObject _characterBody;
        private float _yaw;
        private float _pitch;
        private float _currentCamDist;
        private float _knockdownBlend;
        private float _crouchCamBlend;
        private float _fallRollDegrees;
        private bool _cursorLocked = true;
        private bool _thirdPerson;
        private bool _hasCinemachine;

        public Camera PlayerCamera => _cam != null ? _cam : (_cam = GetComponentInChildren<Camera>(true));
        public bool IsThirdPerson => _thirdPerson;
        public bool CursorLocked => _cursorLocked;
        public float Yaw { get => _yaw; set => _yaw = value; }
        public float Pitch { get => _pitch; set => _pitch = value; }
        public float ThirdPersonDistance => thirdPersonDistance;
        public GameObject CameraTarget => cinemachineCameraTarget;

        public void Initialize(Camera cam, GameObject characterBody = null)
        {
            _cam = cam;
            _characterBody = characterBody;
            _yaw = transform.eulerAngles.y;
            _pitch = 0f;
            _currentCamDist = thirdPersonDistance;

            SetupCinemachineRig();
            SetCursorLock(true);
            ApplyViewMode();
        }

        private void SetupCinemachineRig()
        {
            if (_cam == null) return;

            // Ensure CinemachineBrain is present on the Camera with instant/cut transition
            _brain = _cam.GetComponent<CinemachineBrain>();
            if (_brain == null)
            {
                _brain = _cam.gameObject.AddComponent<CinemachineBrain>();
            }
            if (_brain != null)
            {
                _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            }

            // Tag player hierarchy as "Player" so Cinemachine obstacle avoidance ignores character colliders
            if (!gameObject.CompareTag("Player"))
            {
                gameObject.tag = "Player";
            }

            // Ensure CinemachineCameraTarget exists on player
            if (cinemachineCameraTarget == null)
            {
                var existingTarget = transform.Find("CinemachineCameraTarget");
                if (existingTarget != null)
                {
                    cinemachineCameraTarget = existingTarget.gameObject;
                }
                else
                {
                    cinemachineCameraTarget = new GameObject("CinemachineCameraTarget");
                    cinemachineCameraTarget.transform.SetParent(transform, false);
                    cinemachineCameraTarget.transform.localPosition = new Vector3(0f, thirdPersonHeight, 0f);
                }
            }

            // Ensure First Person CinemachineCamera exists and is directly parented to eye target
            if (firstPersonVcam == null)
            {
                var fpObj = cinemachineCameraTarget.transform.Find("Vcam_FirstPerson") ?? transform.Find("Vcam_FirstPerson");
                if (fpObj != null)
                {
                    firstPersonVcam = fpObj.GetComponent<CinemachineCamera>();
                }
                else
                {
                    var newFp = new GameObject("Vcam_FirstPerson");
                    newFp.transform.SetParent(cinemachineCameraTarget.transform, false);
                    firstPersonVcam = newFp.AddComponent<CinemachineCamera>();
                }
            }

            if (firstPersonVcam != null)
            {
                if (firstPersonVcam.transform.parent != cinemachineCameraTarget.transform)
                {
                    firstPersonVcam.transform.SetParent(cinemachineCameraTarget.transform, false);
                }
                firstPersonVcam.transform.localPosition = Vector3.zero;
                firstPersonVcam.transform.localRotation = Quaternion.identity;
                firstPersonVcam.Target.TrackingTarget = cinemachineCameraTarget.transform;
                firstPersonVcam.Target.LookAtTarget = cinemachineCameraTarget.transform;
                EnsureImpulseListener(firstPersonVcam);
            }

            // Ensure Third Person CinemachineCamera exists with proper obstacle avoidance
            if (thirdPersonVcam == null)
            {
                var tpObj = transform.Find("Vcam_ThirdPerson");
                if (tpObj != null)
                {
                    thirdPersonVcam = tpObj.GetComponent<CinemachineCamera>();
                }
                else
                {
                    var newTp = new GameObject("Vcam_ThirdPerson");
                    newTp.transform.SetParent(transform, false);
                    thirdPersonVcam = newTp.AddComponent<CinemachineCamera>();
                    var follow = newTp.AddComponent<CinemachineThirdPersonFollow>();
                    follow.CameraDistance = thirdPersonDistance;
                    follow.ShoulderOffset = Vector3.zero;
                    follow.Damping = Vector3.zero;
                    var ao = follow.AvoidObstacles;
                    ao.Enabled = true;
                    ao.IgnoreTag = "Player";
                    follow.AvoidObstacles = ao;
                }
            }

            if (thirdPersonVcam != null)
            {
                thirdPersonVcam.Target.TrackingTarget = cinemachineCameraTarget.transform;
                thirdPersonVcam.Target.LookAtTarget = cinemachineCameraTarget.transform;
                var follow = thirdPersonVcam.GetComponent<CinemachineThirdPersonFollow>();
                if (follow != null)
                {
                    follow.ShoulderOffset = Vector3.zero;
                    follow.Damping = Vector3.zero;
                    var ao = follow.AvoidObstacles;
                    ao.Enabled = true;
                    ao.IgnoreTag = "Player";
                    follow.AvoidObstacles = ao;
                }
                EnsureImpulseListener(thirdPersonVcam);
            }

            _hasCinemachine = _brain != null && firstPersonVcam != null && thirdPersonVcam != null;
        }

        private static void EnsureImpulseListener(CinemachineCamera vcam)
        {
            if (vcam == null) return;
            var listener = vcam.GetComponent<CinemachineImpulseListener>() ?? vcam.gameObject.AddComponent<CinemachineImpulseListener>();
            if (listener.ChannelMask == 0) listener.ChannelMask = 1;
            if (listener.Gain <= 0.001f) listener.Gain = 1f;
        }

        public void SetCursorLock(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void ToggleCursorLock()
        {
            SetCursorLock(!_cursorLocked);
        }

        public void TogglePerspective()
        {
            SetPerspective(!_thirdPerson);
        }

        public void SetPerspective(bool thirdPerson)
        {
            _thirdPerson = thirdPerson;
            if (!_thirdPerson)
            {
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }
            ApplyViewMode();
        }

        public void ProcessLook(Vector2 lookDelta)
        {
            if (!_cursorLocked) return;

            _yaw += lookDelta.x;
            float minP = _thirdPerson ? minPitch3rd : minPitch1st;
            float maxP = _thirdPerson ? maxPitch3rd : maxPitch1st;
            _pitch = Mathf.Clamp(_pitch + lookDelta.y, minP, maxP);

            if (_yaw > 360f) _yaw -= 360f;
            else if (_yaw < -360f) _yaw += 360f;

            if (!_thirdPerson)
            {
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }

            if (cinemachineCameraTarget != null)
            {
                if (_thirdPerson)
                {
                    cinemachineCameraTarget.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
                }
                else
                {
                    float pitchEffect = Mathf.Lerp(_pitch, Mathf.Clamp(_pitch + 18f, minPitch1st, maxPitch1st), _knockdownBlend);
                    cinemachineCameraTarget.transform.localRotation = Quaternion.Euler(pitchEffect, 0f, _fallRollDegrees * _knockdownBlend);
                }
            }
        }

        public void UpdateCamera(float eyeHeight, float walkCycle, bool isGrounded, float knockdownBlend = 0f, float fallRollDegrees = 0f, float crouchBlend = 0f)
        {
            _knockdownBlend = Mathf.Clamp01(knockdownBlend);
            _crouchCamBlend = Mathf.MoveTowards(_crouchCamBlend, Mathf.Clamp01(crouchBlend), Time.deltaTime * 10f);
            _fallRollDegrees = fallRollDegrees;
            float bob = (isGrounded && walkCycle > 0f && _knockdownBlend <= 0.01f) ? Mathf.Sin(walkCycle) * 0.035f : 0f;
            float crouchedThirdHeight = thirdPersonHeight - 0.45f * _crouchCamBlend;

            if (cinemachineCameraTarget != null)
            {
                float fpY = Mathf.Lerp(eyeHeight + bob, 0.30f, _knockdownBlend);
                float tpY = Mathf.Lerp(crouchedThirdHeight, 0.45f, _knockdownBlend);
                float targetY = _thirdPerson ? tpY : fpY;
                cinemachineCameraTarget.transform.localPosition = new Vector3(0f, targetY, 0f);
                if (_thirdPerson)
                {
                    cinemachineCameraTarget.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
                }
                else
                {
                    float pitchEffect = Mathf.Lerp(_pitch, Mathf.Clamp(_pitch + 18f, minPitch1st, maxPitch1st), _knockdownBlend);
                    cinemachineCameraTarget.transform.localRotation = Quaternion.Euler(pitchEffect, 0f, _fallRollDegrees * _knockdownBlend);
                }
            }

            // Fallback for mock/test cameras without CinemachineBrain
            if (_cam != null && (!_hasCinemachine || _brain == null || !_brain.enabled))
            {
                if (_thirdPerson)
                {
                    float tpY = Mathf.Lerp(crouchedThirdHeight, 0.45f, _knockdownBlend);
                    float maxDist = Mathf.Lerp(thirdPersonDistance, 4.0f, _knockdownBlend);
                    Vector3 pivot = transform.position + Vector3.up * tpY;
                    Quaternion camRot = Quaternion.Euler(_pitch, _yaw, 0f);
                    Vector3 desiredOffset = camRot * new Vector3(0f, 0f, -maxDist);

                    float targetDist = maxDist;
                    if (Physics.SphereCast(pivot, 0.22f, desiredOffset.normalized, out RaycastHit hit, maxDist, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (!hit.transform.IsChildOf(transform))
                            targetDist = Mathf.Clamp(hit.distance - 0.15f, 0.70f, maxDist);
                    }

                    _currentCamDist = Mathf.Lerp(_currentCamDist, targetDist, Time.deltaTime * 15f);
                    _cam.transform.position = pivot + desiredOffset.normalized * _currentCamDist;
                    _cam.transform.rotation = camRot;
                }
                else
                {
                    float fpY = Mathf.Lerp(eyeHeight + bob, 0.30f, _knockdownBlend);
                    float pitchEffect = Mathf.Lerp(_pitch, Mathf.Clamp(_pitch + 18f, minPitch1st, maxPitch1st), _knockdownBlend);
                    _cam.transform.localPosition = new Vector3(0f, fpY, 0f);
                    _cam.transform.localRotation = Quaternion.Euler(pitchEffect, 0f, _fallRollDegrees * _knockdownBlend);
                }
            }
        }

        private void LateUpdate()
        {
            if (_thirdPerson && cinemachineCameraTarget != null)
            {
                cinemachineCameraTarget.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }
        }

        public void SetInVehicle(bool inVehicle)
        {
            if (inVehicle)
            {
                if (firstPersonVcam != null)
                    firstPersonVcam.gameObject.SetActive(false);
                if (thirdPersonVcam != null)
                    thirdPersonVcam.gameObject.SetActive(false);
            }
            else
            {
                ApplyViewMode();
            }
        }

        private void ApplyViewMode()
        {
            if (_characterBody != null)
            {
                _characterBody.SetActive(_thirdPerson);
                if (_thirdPerson)
                {
                    _characterBody.transform.localRotation = Quaternion.identity;
                }
            }

            if (_hasCinemachine)
            {
                if (firstPersonVcam != null)
                {
                    firstPersonVcam.Priority.Value = _thirdPerson ? 10 : 20;
                    firstPersonVcam.Priority.Enabled = true;
                    firstPersonVcam.gameObject.SetActive(!_thirdPerson);
                }

                if (thirdPersonVcam != null)
                {
                    thirdPersonVcam.Priority.Value = _thirdPerson ? 20 : 10;
                    thirdPersonVcam.Priority.Enabled = true;
                    thirdPersonVcam.gameObject.SetActive(_thirdPerson);
                }
            }
        }
    }
}
