using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Manages player locomotion physics, jumping, crouching, gravity,
    /// CharacterController movement, walk cycle accumulation, and procedural limb animation.
    /// Completely separated from camera orientation and input polling.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerLocomotion : MonoBehaviour
    {
        [Header("Locomotion Speeds")]
        [SerializeField] private float walkSpeed = 5.0f;
        [SerializeField] private float sprintSpeed = 8.8f;
        [SerializeField] private float crouchSpeed = 2.6f;
        [SerializeField] private float jumpSpeed = 5.6f;
        [SerializeField] private float gravity = 18.0f;

        [Header("Character Dimensions")]
        [SerializeField] private float standingHeight = 1.75f;
        [SerializeField] private float crouchHeight = 1.05f;

        private CharacterController _controller;
        private GameObject _characterBody;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;

        private float _verticalVelocity;
        private float _walkCycle;
        private bool _crouching;
        private bool _isMoving;
        private Vector3 _velocity;

        public float Height => _controller != null ? _controller.height : standingHeight;
        public float EyeHeight => (_controller != null ? _controller.height : standingHeight) - 0.14f;
        public float WalkCycle => _walkCycle;
        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public bool IsCrouching => _crouching;
        public bool IsMoving => _isMoving;
        public Vector3 Velocity => _velocity;

        public void Initialize(
            CharacterController controller,
            GameObject characterBody = null,
            Transform lArm = null,
            Transform rArm = null,
            Transform lLeg = null,
            Transform rLeg = null)
        {
            _controller = controller != null ? controller : GetComponent<CharacterController>();
            if (_controller != null)
            {
                _controller.height = standingHeight;
                _controller.center = new Vector3(0f, standingHeight * 0.5f, 0f);
            }
            _characterBody = characterBody;
            _leftArm = lArm;
            _rightArm = rArm;
            _leftLeg = lLeg;
            _rightLeg = rLeg;
        }

        public void BindCharacterRig(GameObject body, Transform lArm, Transform rArm, Transform lLeg, Transform rLeg)
        {
            _characterBody = body;
            _leftArm = lArm;
            _rightArm = rArm;
            _leftLeg = lLeg;
            _rightLeg = rLeg;
        }

        public void ProcessMovement(
            Vector2 moveInput,
            bool sprint,
            bool crouch,
            bool jump,
            Camera cam,
            bool isThirdPerson)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();

            _crouching = crouch;
            float targetHeight = _crouching ? crouchHeight : standingHeight;
            _controller.height = Mathf.Lerp(_controller.height, targetHeight, Time.deltaTime * 10f);
            _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);

            float moveX = moveInput.x;
            float moveZ = moveInput.y;

            Vector3 moveDir = Vector3.zero;
            if (isThirdPerson && cam != null)
            {
                Vector3 camFwd = cam.transform.forward;
                camFwd.y = 0f;
                camFwd.Normalize();
                Vector3 camRight = cam.transform.right;
                camRight.y = 0f;
                camRight.Normalize();
                moveDir = (camRight * moveX + camFwd * moveZ).normalized;
            }
            else
            {
                moveDir = (transform.right * moveX + transform.forward * moveZ).normalized;
            }

            bool sprinting = !_crouching && sprint;
            float speed = _crouching ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed);

            if (_controller.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
                if (jump)
                    _verticalVelocity = jumpSpeed;
            }
            _verticalVelocity -= gravity * Time.deltaTime;

            _velocity = moveDir * speed + Vector3.up * _verticalVelocity;
            _controller.Move(_velocity * Time.deltaTime);

            _isMoving = moveDir.sqrMagnitude > 0.001f;

            // Rotate character body in third-person view
            if (isThirdPerson && _characterBody != null && _isMoving)
            {
                Quaternion targetBodyRot = Quaternion.LookRotation(moveDir);
                _characterBody.transform.rotation = Quaternion.Slerp(
                    _characterBody.transform.rotation, targetBodyRot, Time.deltaTime * 14f);
            }

            // Accumulate walk cycle
            if (_controller.isGrounded && _isMoving)
                _walkCycle += Time.deltaTime * (sprinting ? 11f : 7.5f);
            else
                _walkCycle = 0f;

            // Procedural limb animation
            AnimateProceduralRig();
        }

        public void Teleport(Vector3 targetPosition)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            _controller.enabled = false;
            transform.position = targetPosition;
            _verticalVelocity = 0f;
            _controller.enabled = true;
        }

        private void AnimateProceduralRig()
        {
            if (_characterBody == null || !_characterBody.activeSelf) return;

            bool isWalking = _walkCycle > 0f;
            float swing = isWalking ? Mathf.Sin(_walkCycle) * 32f : 0f;

            if (_leftArm != null)
                _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation, Quaternion.Euler(swing, 0f, 0f), Time.deltaTime * 15f);
            if (_rightArm != null)
                _rightArm.localRotation = Quaternion.Slerp(_rightArm.localRotation, Quaternion.Euler(-swing, 0f, 0f), Time.deltaTime * 15f);
            if (_leftLeg != null)
                _leftLeg.localRotation = Quaternion.Slerp(_leftLeg.localRotation, Quaternion.Euler(-swing, 0f, 0f), Time.deltaTime * 15f);
            if (_rightLeg != null)
                _rightLeg.localRotation = Quaternion.Slerp(_rightLeg.localRotation, Quaternion.Euler(swing, 0f, 0f), Time.deltaTime * 15f);

            float scaleY = _crouching ? 0.68f : 1.0f;
            _characterBody.transform.localScale = Vector3.Lerp(
                _characterBody.transform.localScale, new Vector3(1f, scaleY, 1f), Time.deltaTime * 10f);
        }
    }
}
