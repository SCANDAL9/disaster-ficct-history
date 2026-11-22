using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Smooth chase camera controller for vehicles with obstacle avoidance spherecast.
    /// Manages camera orientation, pivot tracking, and smoothing.
    /// </summary>
    public sealed class VehicleChaseCamera : MonoBehaviour
    {
        [SerializeField] private float defaultDistance = 5.6f;
        [SerializeField] private float defaultHeight = 2.1f;

        private float _camDistance;
        private float _camHeight;
        private float _camYaw;
        private float _camPitch = 14f;
        private Vector3 _currentCamPos;

        public float Distance => _camDistance;
        public float Height => _camHeight;
        public float Pitch { get => _camPitch; set => _camPitch = value; }
        public float Yaw { get => _camYaw; set => _camYaw = value; }

        public void Configure(float distance, float height)
        {
            _camDistance = distance;
            _camHeight = height;
        }

        public void ResetPosition(Transform target, Camera cam)
        {
            if (target == null) return;
            if (_camDistance <= 0f) _camDistance = defaultDistance;
            if (_camHeight <= 0f) _camHeight = defaultHeight;

            _camYaw = target.eulerAngles.y;
            _camPitch = 14f;
            _currentCamPos = target.position - target.forward * _camDistance + Vector3.up * _camHeight;

            if (cam != null)
            {
                cam.transform.position = _currentCamPos;
                Vector3 targetPivot = target.position + Vector3.up * _camHeight;
                cam.transform.rotation = Quaternion.LookRotation((targetPivot - _currentCamPos).normalized);
            }
        }

        public void UpdateCamera(Camera cam, Transform target, float dt)
        {
            if (cam == null || target == null) return;

            Quaternion camRot = Quaternion.Euler(_camPitch, _camYaw, 0f);
            Vector3 desiredOffset = camRot * new Vector3(0f, 0f, -_camDistance);
            Vector3 targetPivot = target.position + Vector3.up * _camHeight;

            // Smooth camera position with collision avoidance
            Vector3 desiredPos = targetPivot + desiredOffset;
            if (Physics.SphereCast(targetPivot, 0.25f, desiredOffset.normalized, out RaycastHit hit, _camDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(target))
                {
                    desiredPos = targetPivot + desiredOffset.normalized * Mathf.Max(1.0f, hit.distance - 0.2f);
                }
            }

            _currentCamPos = Vector3.Lerp(_currentCamPos, desiredPos, dt * 14f);
            cam.transform.position = _currentCamPos;
            cam.transform.rotation = Quaternion.LookRotation((targetPivot - _currentCamPos).normalized);
        }
    }
}
