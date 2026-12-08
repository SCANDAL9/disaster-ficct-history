using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

namespace Ezereal
{
    public class EzerealCameraController : MonoBehaviour
    {
        [SerializeField] private CameraViews currentCameraView = CameraViews.close;
        [SerializeField] private GameObject[] cameras; // In order: cockpit, close, far, locked, wheel

        public CameraViews CurrentCameraView => currentCameraView;

        private void Awake()
        {
            ResolveCameras();
            SetCameraView(CameraViews.close);
        }

        private void OnEnable()
        {
            ResolveCameras();
            SetCameraView(currentCameraView);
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

        void OnSwitchCamera()
        {
            if (cameras == null || cameras.Length == 0) return;
            currentCameraView = (CameraViews)(((int)currentCameraView + 1) % cameras.Length);
            SetCameraView(currentCameraView);
        }

        public void SetCameraView(CameraViews view)
        {
            currentCameraView = view;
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
                }
            }
        }
    }
}
