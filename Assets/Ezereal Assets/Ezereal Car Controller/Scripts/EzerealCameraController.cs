using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

namespace Ezereal
{
    public class EzerealCameraController : MonoBehaviour
    {
        [SerializeField] private CameraViews currentCameraView = CameraViews.close;
        [SerializeField] private GameObject[] cameras; // In order: cockpit, close, far, locked, wheel

        [Header("GTA Style Orbit & Auto-Recenter")]
        [SerializeField] private float mouseSensitivity = 0.08f;
        [SerializeField] private float recenterDelay = 1.0f;
        [SerializeField] private float recenterSpeed = 3.0f;
        [SerializeField] private float minPitch = -15f;
        [SerializeField] private float maxPitch = 55f;

        private float _lastLookTime;
        private CinemachineOrbitalFollow _activeOrbital;
        private Rigidbody _vehicleRb;
        private bool _orbitedWhileMoving;

        public CameraViews CurrentCameraView => currentCameraView;

        private void Awake()
        {
            ResolveCameras();
            ConfigureCameraModes();
            SetCameraView(CameraViews.close);
        }

        private void OnEnable()
        {
            _vehicleRb = GetComponentInParent<Rigidbody>();
            if (_vehicleRb == null && transform.parent != null)
                _vehicleRb = transform.parent.GetComponentInChildren<Rigidbody>(true);
            _orbitedWhileMoving = false;
            ResolveCameras();
            ConfigureCameraModes();
            SetCameraView(currentCameraView);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void ResolveCameras()
        {
            if (cameras != null && cameras.Length > 0 && cameras[0] != null) return;

            var truck = transform.parent != null ? transform.parent : transform;
            var camsTr = truck.Find("Cameras");
            if (camsTr != null)
            {
                var cockpit = camsTr.Find("Cockpit Camera");
                var close = camsTr.Find("Close Free Camera");
                var far = camsTr.Find("Far Free Camera");
                var locked = camsTr.Find("Locked Camera");
                var wheel = camsTr.Find("Wheel Camera");

                cameras = new GameObject[]
                {
                    cockpit != null ? cockpit.gameObject : null,
                    close != null ? close.gameObject : null,
                    far != null ? far.gameObject : null,
                    locked != null ? locked.gameObject : null,
                    wheel != null ? wheel.gameObject : null
                };
            }
        }

        public void ConfigureCameraModes()
        {
            if (cameras == null) return;

            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] == null) continue;
                var axisCtrl = cameras[i].GetComponent<CinemachineInputAxisController>();
                if (axisCtrl != null) axisCtrl.enabled = false;
                var orbital = cameras[i].GetComponent<CinemachineOrbitalFollow>();
                if (orbital != null)
                {
                    var ts = orbital.TrackerSettings;
                    ts.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.LockToTargetWithWorldUp;
                    ts.PositionDamping = new Vector3(0.1f, 0.1f, 0.1f);
                    ts.RotationDamping = new Vector3(0.5f, 0.5f, 0.5f);
                    orbital.TrackerSettings = ts;
                }
            }
        }

        private void Update()
        {
            if (_activeOrbital == null) return;

            Vector2 lookInput = Vector2.zero;
            if (Mouse.current != null)
            {
                lookInput = Mouse.current.delta.ReadValue();
            }
            else
            {
                lookInput = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 15f;
            }

            if (_vehicleRb == null) _vehicleRb = GetComponentInParent<Rigidbody>();
            float speed = _vehicleRb != null ? _vehicleRb.linearVelocity.magnitude : 0f;
            if (speed < 0.4f)
                _orbitedWhileMoving = false;

            if (lookInput.sqrMagnitude > 0.005f)
            {
                _lastLookTime = Time.time;
                if (speed >= 0.6f)
                    _orbitedWhileMoving = true;
                _activeOrbital.HorizontalAxis.Value += lookInput.x * mouseSensitivity;
                _activeOrbital.VerticalAxis.Value = Mathf.Clamp(
                    _activeOrbital.VerticalAxis.Value - lookInput.y * mouseSensitivity,
                    minPitch,
                    maxPitch
                );
            }
            else if (speed >= 0.6f && !_orbitedWhileMoving && Time.time - _lastLookTime > recenterDelay)
            {
                // Smoothly recenter behind vehicle only when driving and user hasn't rotated camera while moving
                _activeOrbital.HorizontalAxis.Value = Mathf.Lerp(
                    _activeOrbital.HorizontalAxis.Value,
                    0f,
                    Time.deltaTime * recenterSpeed
                );
            }
        }

        void OnSwitchCamera()
        {
            if (cameras == null || cameras.Length == 0) return;
            currentCameraView = (CameraViews)(((int)currentCameraView + 1) % cameras.Length);
            SetCameraView(currentCameraView);
        }

        public void SetCameraView(CameraViews view)
        {
            currentCameraView = view;
            _activeOrbital = null;
            if (cameras == null) return;

            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null)
                {
                    bool isActive = (i == (int)view);
                    cameras[i].SetActive(isActive);
                    var vcam = cameras[i].GetComponent<CinemachineCamera>();
                    if (vcam != null)
                    {
                        vcam.Priority.Value = isActive ? 50 : 0;
                        vcam.Priority.Enabled = true;
                    }

                    if (isActive)
                    {
                        _activeOrbital = cameras[i].GetComponent<CinemachineOrbitalFollow>();
                        _lastLookTime = Time.time;
                    }
                }
            }
        }
    }
}
