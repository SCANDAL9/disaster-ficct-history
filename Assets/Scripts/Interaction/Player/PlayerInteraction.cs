using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Scans for interactables via raycast and proximity, presents interaction prompts,
    /// and dispatches interaction events when the interaction key is pressed.
    /// Completely separated from locomotion physics and input handling.
    /// </summary>
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private float interactDistance = 2.8f;
        [SerializeField] private float proximityRadius = 2.6f;

        private IInteractable _currentTarget;
        private string _activePrompt = "";

        public string ActivePrompt => _activePrompt;
        public IInteractable CurrentTarget => _currentTarget;

        public void ClearPrompt()
        {
            _currentTarget = null;
            _activePrompt = "";
        }

        public void UpdateInteraction(Camera playerCamera, bool isThirdPerson, float thirdPersonDistance, bool interactTriggered = false)
        {
            bool handled = false;
            if (interactTriggered && _currentTarget != null && !string.IsNullOrEmpty(_currentTarget.PromptLabel))
            {
                _currentTarget.Interact(gameObject);
                handled = true;
            }

            _currentTarget = null;
            _activePrompt = "";

            if (playerCamera == null) return;

            float rayStartOffset = isThirdPerson ? Mathf.Max(0f, thirdPersonDistance - 0.55f) : 0f;
            float maxDist = interactDistance + (isThirdPerson ? 0.85f : 0f);
            Vector3 rayOrigin = playerCamera.transform.position + playerCamera.transform.forward * rayStartOffset;
            Ray ray = new Ray(rayOrigin, playerCamera.transform.forward);

            // 1. Raycast direct line of sight check (starts near player in 3rd person so behind-player objects cannot intercept)
            if (Physics.Raycast(ray, out RaycastHit hit, maxDist, ~0, QueryTriggerInteraction.Collide))
            {
                if (!hit.collider.transform.IsChildOf(transform))
                {
                    var candidate = hit.collider.GetComponentInParent<IInteractable>();
                    if (candidate != null && !string.IsNullOrEmpty(candidate.PromptLabel))
                    {
                        _currentTarget = candidate;
                        _activePrompt = candidate.PromptLabel;
                    }
                }
            }

            // 2. Proximity fallback: pick the closest & best-aligned visible interactable instead of first PhysX hit
            if (_currentTarget == null && string.IsNullOrEmpty(_activePrompt))
            {
                Collider[] nearby = Physics.OverlapSphere(transform.position, proximityRadius, ~0, QueryTriggerInteraction.Collide);
                float bestScore = float.NegativeInfinity;
                Vector3 eyePos = playerCamera.transform.position;
                Vector3 camFwd = playerCamera.transform.forward;

                foreach (Collider col in nearby)
                {
                    if (col == null || col.transform.IsChildOf(transform)) continue;
                    var interactable = col.GetComponentInParent<IInteractable>();
                    if (interactable == null || string.IsNullOrEmpty(interactable.PromptLabel)) continue;

                    Vector3 targetPos = col.ClosestPoint(transform.position);
                    Vector3 toTarget = targetPos - eyePos;
                    float distToPlayer = Vector3.Distance(transform.position, targetPos);
                    float dot = toTarget.sqrMagnitude < 0.001f ? 1f : Vector3.Dot(camFwd, toTarget.normalized);

                    if (dot > 0.05f)
                    {
                        if (!Physics.Linecast(eyePos, targetPos, out RaycastHit wallHit, ~0, QueryTriggerInteraction.Ignore) ||
                            wallHit.collider.transform.IsChildOf(transform) ||
                            wallHit.collider.GetComponentInParent<IInteractable>() == interactable)
                        {
                            float score = dot * 2.5f - distToPlayer * 0.6f;
                            if (score > bestScore)
                            {
                                bestScore = score;
                                _currentTarget = interactable;
                                _activePrompt = interactable.PromptLabel;
                            }
                        }
                    }
                }
            }

            // 3. Fallback dispatch if no prior target was active on the trigger frame
            if (interactTriggered && !handled && _currentTarget != null)
            {
                _currentTarget.Interact(gameObject);
            }
        }
    }
}
