using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Simple interactive hinged door (press E when nearby to toggle open/closed).
    /// </summary>
    public sealed class DoorController : MonoBehaviour, IInteractable
    {
        [SerializeField] private float openAngle = 88f;
        [SerializeField] private float speed = 5f;

        private bool _isOpen;
        private Quaternion _closedRot;
        private Quaternion _openRot;

        public string PromptLabel => _isOpen ? "[E] Cerrar puerta" : "[E] Abrir puerta";

        private void Awake()
        {
            _closedRot = transform.localRotation;
            _openRot = _closedRot * Quaternion.Euler(0f, openAngle, 0f);
        }

        public void Configure(float angle)
        {
            openAngle = angle;
            _closedRot = transform.localRotation;
            _openRot = _closedRot * Quaternion.Euler(0f, openAngle, 0f);
        }

        public void Toggle()
        {
            _isOpen = !_isOpen;
        }

        public void Interact(FirstPersonController interactor)
        {
            Toggle();
        }

        private void Update()
        {
            Quaternion target = _isOpen ? _openRot : _closedRot;
            if (Quaternion.Angle(transform.localRotation, target) > 0.1f)
                transform.localRotation = Quaternion.Slerp(transform.localRotation, target, Time.deltaTime * speed);
        }
    }
}
