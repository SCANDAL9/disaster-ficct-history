using System.Collections;
using System.Collections.Generic;
using FractureTool;
using FractureTool.EzySlice;
using UnityEngine;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Controlled, amortized EzySlice fracture bridge using Fracture Tool Free.
    /// Slices cloned structural meshes from Módulo 236 (preserving original intact meshes for ResetBuilding)
    /// and registers real fractured shards into DestructionDebrisManager for impact damage and static stabilization.
    /// </summary>
    public sealed class EzySliceFractureBridge : MonoBehaviour
    {
        public IEnumerator FracturePartSubsetCoroutine(
            Transform buildingContentRoot,
            string partName,
            Vector3 blastOrigin,
            float blastForce,
            DestructionDebrisManager debrisManager,
            Material interiorMaterial,
            int maxTargets = 5,
            int planeCutsPerTarget = 4)
        {
            if (buildingContentRoot == null || debrisManager == null) yield break;

            var candidates = new List<MeshFilter>();
            foreach (Transform t in buildingContentRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != partName) continue;
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf == null || mf.sharedMesh == null || mf.sharedMesh.triangles.Length > 4500) continue;
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || !mr.enabled) continue;
                    if (mr.bounds.size.magnitude < 0.75f) continue;
                    candidates.Add(mf);
                }
            }

            // Prefer largest structural walls/slabs/pillars first
            candidates.Sort((a, b) =>
            {
                var ra = a.GetComponent<Renderer>();
                var rb = b.GetComponent<Renderer>();
                float sa = ra != null ? ra.bounds.size.sqrMagnitude : 0f;
                float sb = rb != null ? rb.bounds.size.sqrMagnitude : 0f;
                return sb.CompareTo(sa);
            });

            int count = Mathf.Min(maxTargets, candidates.Count);
            for (int i = 0; i < count; i++)
            {
                var mf = candidates[i];
                if (mf == null) continue;
                FractureClone(mf.gameObject, blastOrigin, blastForce, planeCutsPerTarget, debrisManager, interiorMaterial, seed: 3000 + i * 97);
                yield return null;
            }
        }

        public int FractureSingleTargetSync(
            GameObject source,
            Vector3 blastOrigin,
            float blastForce,
            int planeCuts,
            DestructionDebrisManager debrisManager,
            Material interiorMaterial,
            int seed = 4242)
        {
            if (source == null || debrisManager == null) return 0;
            return FractureClone(source, blastOrigin, blastForce, planeCuts, debrisManager, interiorMaterial, seed);
        }

        private int FractureClone(
            GameObject original,
            Vector3 blastOrigin,
            float blastForce,
            int planeCuts,
            DestructionDebrisManager debrisManager,
            Material interiorMaterial,
            int seed)
        {
            var srcMf = original.GetComponent<MeshFilter>();
            var srcMr = original.GetComponent<MeshRenderer>();
            if (srcMf == null || srcMf.sharedMesh == null || srcMr == null) return 0;

            Material cutMat = interiorMaterial != null ? interiorMaterial : srcMr.sharedMaterial;

            // Temporary working clone so original building geometry stays intact for ResetBuilding()
            var workGo = new GameObject($"SliceSeed_{original.name}");
            workGo.transform.SetParent(debrisManager.transform, false);
            workGo.transform.position = original.transform.position;
            workGo.transform.rotation = original.transform.rotation;
            workGo.transform.localScale = original.transform.lossyScale;
            workGo.AddComponent<MeshFilter>().sharedMesh = srcMf.sharedMesh;
            workGo.AddComponent<MeshRenderer>().sharedMaterials = srcMr.sharedMaterials;

            Bounds worldBounds = workGo.GetComponent<Renderer>().bounds;
            var pieces = new List<GameObject> { workGo };
            var rng = new System.Random(seed);

            int cuts = Mathf.Clamp(planeCuts, 2, 5);
            for (int c = 0; c < cuts; c++)
            {
                Vector3 cutPoint = worldBounds.center + new Vector3(
                    Mathf.Lerp(-worldBounds.extents.x * 0.45f, worldBounds.extents.x * 0.45f, (float)rng.NextDouble()),
                    Mathf.Lerp(-worldBounds.extents.y * 0.45f, worldBounds.extents.y * 0.45f, (float)rng.NextDouble()),
                    Mathf.Lerp(-worldBounds.extents.z * 0.45f, worldBounds.extents.z * 0.45f, (float)rng.NextDouble()));

                Vector3 cutNormal = new Vector3(
                    (float)rng.NextDouble() * 2f - 1f,
                    (float)rng.NextDouble() * 1.4f - 0.5f,
                    (float)rng.NextDouble() * 2f - 1f).normalized;
                if (cutNormal.sqrMagnitude < 0.01f) cutNormal = Vector3.up;

                pieces = FractureUtility.SliceAll(
                    pieces,
                    cutPoint,
                    cutNormal,
                    cutMat,
                    workGo,
                    frag => FractureUtility.HasGeometry(frag, 0.18f, 6));

                if (pieces.Count >= 14) break;
            }

            if (pieces.Contains(workGo))
                pieces.Remove(workGo);
            DestroyImmediateSafe(workGo);

            int registered = 0;
            for (int i = 0; i < pieces.Count; i++)
            {
                var frag = pieces[i];
                if (frag == null) continue;
                frag.name = $"Fractured_{original.name}_{i}";
                frag.transform.SetParent(debrisManager.transform, true);

                FractureUtility.AddFragmentCollider(frag);
                var rb = frag.AddComponent<Rigidbody>();
                float vol = frag.GetComponent<Renderer>() != null ? frag.GetComponent<Renderer>().bounds.size.magnitude : 1f;
                rb.mass = Mathf.Clamp(vol * 28f, 28f, 120f);
                rb.linearDamping = 0.25f;
                rb.angularDamping = 0.35f;

                debrisManager.RegisterExternalChunk(frag, rb, blastOrigin, blastForce, keepColliderWhenStatic: true);
                registered++;
            }

            return registered;
        }

        private static void DestroyImmediateSafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
