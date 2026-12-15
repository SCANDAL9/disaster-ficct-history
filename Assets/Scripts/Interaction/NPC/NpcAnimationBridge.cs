using UnityEngine;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Bridges NPC movement and state changes to Mecanim Animator parameters
    /// (compatible with QuaterniusCharacterBase & StarterAssetsThirdPerson)
    /// while providing clean hooks for future Codex animations and provisional fallbacks.
    /// </summary>
    public sealed class NpcAnimationBridge : MonoBehaviour
    {
        private Animator _animator;
        private Transform _visualRoot;
        private Vector3 _baseVisualLocalPos;
        private Quaternion _baseVisualLocalRot;
        private bool _hasSpeedParam;
        private bool _hasGroundedParam;
        private bool _hasMotionSpeedParam;
        private bool _hasDeadParam;
        private bool _hasSedatedParam;
        private bool _hasFleeingParam;
        private bool _isCrouched;
        private bool _isDead;
        private bool _isTrapped;

        public bool IsCrouched => _isCrouched;
        public bool IsTrapped => _isTrapped;

        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashGrounded = Animator.StringToHash("Grounded");
        private static readonly int HashMotionSpeed = Animator.StringToHash("MotionSpeed");
        private static readonly int HashDead = Animator.StringToHash("IsDead");
        private static readonly int HashSedated = Animator.StringToHash("IsSedated");
        private static readonly int HashFleeing = Animator.StringToHash("IsFleeing");
        private static readonly int HashAttack = Animator.StringToHash("Attack");
        private static readonly int HashInteract = Animator.StringToHash("Interact");

        public void BindVisual(Transform visualRoot, Animator animator)
        {
            _visualRoot = visualRoot;
            _animator = animator;
            if (_visualRoot != null)
            {
                _baseVisualLocalPos = _visualRoot.localPosition;
                _baseVisualLocalRot = _visualRoot.localRotation;
            }
            CacheAnimatorParameters();
        }

        private void CacheAnimatorParameters()
        {
            _hasSpeedParam = _hasGroundedParam = _hasMotionSpeedParam = false;
            _hasDeadParam = _hasSedatedParam = _hasFleeingParam = false;
            if (_animator == null) return;

            foreach (var p in _animator.parameters)
            {
                if (p.nameHash == HashSpeed) _hasSpeedParam = true;
                else if (p.nameHash == HashGrounded) _hasGroundedParam = true;
                else if (p.nameHash == HashMotionSpeed) _hasMotionSpeedParam = true;
                else if (p.nameHash == HashDead) _hasDeadParam = true;
                else if (p.nameHash == HashSedated) _hasSedatedParam = true;
                else if (p.nameHash == HashFleeing) _hasFleeingParam = true;
            }
        }

        public void SetLocomotionSpeed(float speed)
        {
            if (_animator == null) return;
            if (_hasSpeedParam) _animator.SetFloat(HashSpeed, speed);
            if (_hasGroundedParam) _animator.SetBool(HashGrounded, true);
            if (_hasMotionSpeedParam) _animator.SetFloat(HashMotionSpeed, speed > 0.05f ? 1f : 0f);
        }

        public void SetFleeing(bool fleeing)
        {
            if (_animator != null && _hasFleeingParam)
                _animator.SetBool(HashFleeing, fleeing);
        }

        public void SetCrouched(bool crouched)
        {
            _isCrouched = crouched;
            if (!crouched && !_isTrapped && !_isDead && _visualRoot != null)
            {
                _visualRoot.localPosition = _baseVisualLocalPos;
                _visualRoot.localRotation = _baseVisualLocalRot;
            }
        }

        public void SetTrappedUnderRubble(bool trapped)
        {
            _isTrapped = trapped;
            _isCrouched = trapped;
            if (!trapped && !_isDead && _visualRoot != null)
            {
                _visualRoot.localPosition = _baseVisualLocalPos;
                _visualRoot.localRotation = _baseVisualLocalRot;
            }
        }

        private void LateUpdate()
        {
            if (_isDead || _visualRoot == null) return;
            if (!_isCrouched && !_isTrapped) return;

            // Visually crouch / shelter down while keeping PlayerArmature skeleton intact
            float dropY = _isTrapped ? -0.48f : -0.34f;
            _visualRoot.localPosition = Vector3.Lerp(_visualRoot.localPosition, _baseVisualLocalPos + new Vector3(0f, dropY, 0f), Time.deltaTime * 10f);

            if (_animator != null && _animator.isHuman)
            {
                var spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
                var lUL = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                var rUL = _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                var lLL = _animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                var rLL = _animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                var lUA = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                var rUA = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);

                if (spine != null) spine.localRotation *= Quaternion.Euler(_isTrapped ? 36f : 28f, 0f, 0f);
                if (lUL != null) lUL.localRotation *= Quaternion.Euler(-58f, 0f, 0f);
                if (rUL != null) rUL.localRotation *= Quaternion.Euler(-58f, 0f, 0f);
                if (lLL != null) lLL.localRotation *= Quaternion.Euler(95f, 0f, 0f);
                if (rLL != null) rLL.localRotation *= Quaternion.Euler(95f, 0f, 0f);
                if (lUA != null) lUA.localRotation *= Quaternion.Euler(-45f, 0f, 20f);
                if (rUA != null) rUA.localRotation *= Quaternion.Euler(-45f, 0f, -20f);
            }
        }

        public void SetDead(bool dead)
        {
            _isDead = dead;
            if (dead) { _isCrouched = false; _isTrapped = false; }
            if (_animator != null && _hasDeadParam)
                _animator.SetBool(HashDead, dead);

            if (_visualRoot != null)
            {
                if (dead)
                {
                    if (_animator != null && !_hasDeadParam) _animator.enabled = false;
                    _visualRoot.localPosition = _baseVisualLocalPos + new Vector3(0f, 0.16f, 0f);
                    _visualRoot.localRotation = _baseVisualLocalRot * Quaternion.Euler(90f, 0f, 0f);
                }
                else
                {
                    if (_animator != null) _animator.enabled = true;
                    _visualRoot.localPosition = _baseVisualLocalPos;
                    _visualRoot.localRotation = _baseVisualLocalRot;
                }
            }
        }

        public void SetSedated(bool sedated)
        {
            if (_animator != null && _hasSedatedParam)
                _animator.SetBool(HashSedated, sedated);

            if (_visualRoot != null)
            {
                if (sedated)
                {
                    _visualRoot.localPosition = _baseVisualLocalPos + new Vector3(0f, -0.06f, 0f);
                    _visualRoot.localRotation = _baseVisualLocalRot * Quaternion.Euler(0f, 0f, 82f);
                }
                else
                {
                    _visualRoot.localPosition = _baseVisualLocalPos;
                    _visualRoot.localRotation = _baseVisualLocalRot;
                }
            }
        }

        public void TriggerAttack()
        {
            if (_animator != null)
                _animator.SetTrigger(HashAttack);
        }

        public void TriggerInteract()
        {
            if (_animator != null)
                _animator.SetTrigger(HashInteract);
        }

        /// <summary>
        /// Hook for future Codex custom activity states (e.g. "Exam", "LabExperiment", "DoorKnock").
        /// </summary>
        public void SetCustomActivity(string triggerName)
        {
            if (_animator != null && !string.IsNullOrEmpty(triggerName))
                _animator.SetTrigger(triggerName);
        }
    }
}
