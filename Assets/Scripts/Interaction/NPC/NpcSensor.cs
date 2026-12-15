using UnityEngine;
using FicctModulo236.Destruction;

namespace FicctModulo236.Interaction.NPC
{
    public enum NpcSimulationLod
    {
        Full,
        Simplified,
        Sleeping
    }

    /// <summary>
    /// Staggered perception & distance-LOD helper so NPCs avoid per-frame Physics scans
    /// and never detect targets through solid walls or floors.
    /// </summary>
    public sealed class NpcSensor : MonoBehaviour
    {
        [SerializeField] private float fullDetailDistance = 38f;
        [SerializeField] private float sleepDistance = 90f;

        private float _nextScanTime;
        private NpcSimulationLod _lod = NpcSimulationLod.Full;

        public NpcSimulationLod CurrentLod => _lod;

        private void Awake()
        {
            _nextScanTime = Time.time + Random.Range(0.02f, 0.25f);
        }

        public bool ShouldTickNow(Transform playerTransform, bool forceActive = false)
        {
            if (forceActive)
            {
                _lod = NpcSimulationLod.Full;
            }
            else if (playerTransform != null)
            {
                float d = Vector3.Distance(transform.position, playerTransform.position);
                _lod = d <= fullDetailDistance
                    ? NpcSimulationLod.Full
                    : (d <= sleepDistance ? NpcSimulationLod.Simplified : NpcSimulationLod.Sleeping);
            }

            if (_lod == NpcSimulationLod.Sleeping) return false;
            if (Time.time < _nextScanTime) return false;

            _nextScanTime = Time.time + (_lod == NpcSimulationLod.Full ? 0.25f : 0.65f);
            return true;
        }

        public bool TryFindNearestFire(float radius, out Vector3 firePos)
        {
            firePos = Vector3.zero;
            float bestSq = radius * radius;
            bool found = false;
            var list = InteractiveFireHazard.ActiveHazards;
            for (int i = 0; i < list.Count; i++)
            {
                var f = list[i];
                if (f == null || !f.IsBurning) continue;
                float sq = (f.transform.position - transform.position).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    firePos = f.transform.position;
                    found = true;
                }
            }
            return found;
        }

        public bool TryFindNearestAlligator(float radius, out AlligatorController threat)
        {
            threat = null;
            float bestSq = radius * radius;
            var list = AlligatorController.ActiveAlligators;
            for (int i = 0; i < list.Count; i++)
            {
                var g = list[i];
                if (g == null || !g.IsThreatening) continue;
                float sq = (g.transform.position - transform.position).sqrMagnitude;
                if (sq < bestSq && HasLineOfSight(g.transform.position + Vector3.up * 0.5f, g.transform))
                {
                    bestSq = sq;
                    threat = g;
                }
            }
            return threat != null;
        }

        public bool HasLineOfSight(Vector3 targetEyePos, Transform targetRoot)
        {
            Vector3 origin = transform.position + Vector3.up * 1.15f;
            Vector3 dir = targetEyePos - origin;
            float dist = dir.magnitude;
            if (dist < 0.4f) return true;

            if (Physics.Raycast(origin, dir / dist, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == null) return true;
                if (hit.collider.transform.IsChildOf(transform)) return true;
                if (targetRoot != null && hit.collider.transform.IsChildOf(targetRoot)) return true;
                return false;
            }
            return true;
        }
    }
}
