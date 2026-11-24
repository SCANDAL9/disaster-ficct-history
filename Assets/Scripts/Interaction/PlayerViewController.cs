using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Manages player camera view, yaw/pitch rotation, cursor locking,
    /// and 1st-person / 3rd-person camera positioning with collision avoidance.
    /// Completely separated from locomotion physics and character controller movement.
    /// </summary>
    public sealed class PlayerViewController : MonoBehaviour
    {
        [Header("Camera & View Settings")]
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float thirdPersonDistance = 3.2f;
        [SerializeField] private float thirdPersonHeight = 1.75f;
        [SerializeField] private float minPitch1st = -80f;
        [SerializeField] private float maxPitch1st = 80f;
        [SerializeField] private float minPitch3rd = -35f;
        [SerializeField] private float maxPitch3rd = 65f;

        private Camera _cam;
        private GameObject _characterBody;
        private float _yaw;
        private float _pitch;
        private float _currentCamDist;
        private bool _cursorLocked = true;
        private bool _thirdPerson;

        public Camera PlayerCamera => _cam != null ? _cam : (_cam = GetComponentInChildren<Camera>(true));
        public bool IsThirdPerson => _thirdPerson;
        public bool CursorLocked => _cursorLocked;
        public float Yaw { get => _yaw; set => _yaw = value; }
        public float Pitch { get => _pitch; set => _pitch = value; }
        public float ThirdPersonDistance => thirdPersonDistance;

        public void Initialize(Camera cam, GameObject characterBody = null)
        {
            _cam = cam;
            _characterBody = characterBody;
            _yaw = transform.eulerAngles.y;
            _pitch = 0f;
            _currentCamDist = thirdPersonDistance;
            SetCursorLock(true);
            ApplyViewMode();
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
            _thirdPerson = !_thirdPerson;
            if (!_thirdPerson)
            {
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }
            ApplyViewMode();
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
        }

        public void UpdateCamera(float eyeHeight, float walkCycle, bool isGrounded)
        {
            if (_cam == null) return;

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
                float bob = (isGrounded && walkCycle > 0f) ? Mathf.Sin(walkCycle) * 0.035f : 0f;
                _cam.transform.localPosition = new Vector3(0f, eyeHeight + bob, 0f);
                _cam.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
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
        }
    }
}
