using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Controls the interactive alligator enclosure cage:
    /// tracks gate open/closed state, smoothly swings the gate pivot,
    /// toggles NavMeshObstacle carving so the alligator stays inside when closed
    /// and can exit freely when opened, and provides interior containment checks.
    /// </summary>
    public sealed class AlligatorCageController : MonoBehaviour
    {
        [Header("Enclosure Bounds (Local Space)")]
        [SerializeField] private Vector2 interiorHalfSize = new Vector2(2.65f, 2.15f);
        [SerializeField] private float openAngle = -96f;
        [SerializeField] private float swingSpeed = 6f;

        [Header("Gate References")]
        [SerializeField] private Transform gatePivot;
        [SerializeField] private NavMeshObstacle gateNavObstacle;

        private bool _isGateOpen;
        private Quaternion _closedRot;
        private Quaternion _openRot;
        private AudioSource _audio;
        private AudioClip _gateClip;

        public bool IsGateOpen => _isGateOpen;
        public Transform GatePivot => gatePivot;
        public NavMeshObstacle GateNavObstacle => gateNavObstacle;

        private void Awake()
        {
            InitializeGateState();
        }

        public void BindGate(Transform pivot, NavMeshObstacle navObstacle, Vector2 halfSize, float gateOpenAngle = -96f)
        {
            gatePivot = pivot;
            gateNavObstacle = navObstacle;
            interiorHalfSize = halfSize;
            openAngle = gateOpenAngle;
            InitializeGateState();
        }

        private void InitializeGateState()
        {
            if (gatePivot != null)
            {
                _closedRot = Quaternion.identity;
                _openRot = Quaternion.Euler(0f, openAngle, 0f);
            }
            if (gateNavObstacle != null)
            {
                gateNavObstacle.carving = true;
                gateNavObstacle.carveOnlyStationary = false;
                gateNavObstacle.enabled = !_isGateOpen;
            }
            if (_audio == null)
            {
                _audio = GetComponent<AudioSource>();
                if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0.85f;
                _audio.minDistance = 2f;
                _audio.maxDistance = 22f;
                _gateClip = BuildGateClangClip();
            }
        }

        private void Update()
        {
            if (gatePivot == null) return;
            Quaternion target = _isGateOpen ? _openRot : _closedRot;
            gatePivot.localRotation = Quaternion.Slerp(gatePivot.localRotation, target, Time.deltaTime * swingSpeed);
        }

        public void ToggleGate()
        {
            SetGateOpen(!_isGateOpen);
        }

        public void SetGateOpen(bool open)
        {
            _isGateOpen = open;
            if (gateNavObstacle != null)
                gateNavObstacle.enabled = !open;

            if (!Application.isPlaying && gatePivot != null)
                gatePivot.localRotation = open ? _openRot : _closedRot;

            if (Application.isPlaying && _audio != null && _gateClip != null)
                _audio.PlayOneShot(_gateClip, 0.7f);
        }

        public bool ContainsPoint(Vector3 worldPos, float margin = 0f)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            float hx = Mathf.Max(0.2f, interiorHalfSize.x - margin);
            float hz = Mathf.Max(0.2f, interiorHalfSize.y - margin);
            return Mathf.Abs(local.x) <= hx && Mathf.Abs(local.z) <= hz;
        }

        public Vector3 GetRandomInteriorPoint(float margin = 0.85f)
        {
            float hx = Mathf.Max(0.35f, interiorHalfSize.x - margin);
            float hz = Mathf.Max(0.35f, interiorHalfSize.y - margin);
            Vector3 local = new Vector3(Random.Range(-hx, hx), 0f, Random.Range(-hz, hz));
            return transform.TransformPoint(local);
        }

        public Vector3 ClampPointToInterior(Vector3 worldPos, float margin = 0.85f)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            float hx = Mathf.Max(0.35f, interiorHalfSize.x - margin);
            float hz = Mathf.Max(0.35f, interiorHalfSize.y - margin);
            local.x = Mathf.Clamp(local.x, -hx, hx);
            local.z = Mathf.Clamp(local.z, -hz, hz);
            return transform.TransformPoint(local);
        }

        private static AudioClip BuildGateClangClip()
        {
            int sr = 22050;
            int samples = Mathf.RoundToInt(sr * 0.25f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float env = Mathf.Exp(-t * 14f);
                float tone = Mathf.Sin(2f * Mathf.PI * 340f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.35f;
                data[i] = tone * env * 0.5f;
            }
            var clip = AudioClip.Create("CageGateClang", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
