using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Spawns fractured architectural chunks, wall/slab sections, broken glass, and furniture debris
    /// preserving Módulo 236's real materials, and automatically stabilizes resting pieces for performance.
    /// </summary>
    public sealed class DestructionDebrisManager : MonoBehaviour
    {
        private readonly List<GameObject> _debrisObjects = new List<GameObject>();
        private readonly List<Rigidbody> _activeBodies = new List<Rigidbody>();
        private readonly Dictionary<string, Material> _buildingMaterials = new Dictionary<string, Material>();
        private Mesh[] _variedChunkMeshes;
        private Material _fallbackConcrete;
        private Material _fallbackGlass;
        private Material _fallbackWood;
        private Coroutine _stabilizeRoutine;
        private DestructionVfxController _vfx;
        private DestructionAudioSynthesizer _audio;

        public void BindServices(DestructionVfxController vfx, DestructionAudioSynthesizer audio)
        {
            _vfx = vfx;
            _audio = audio;
        }

        public void CacheBuildingMaterials(Transform buildingRoot)
        {
            if (buildingRoot == null) return;
            foreach (var r in buildingRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial != null && !_buildingMaterials.ContainsKey(r.sharedMaterial.name))
                    _buildingMaterials[r.sharedMaterial.name] = r.sharedMaterial;
            }

            if (_fallbackConcrete == null)
            {
                _fallbackConcrete = FindMat("WhiteConcrete") ?? FindMat("LightGreyConcrete") ?? FindMat("PorticoGray");
                if (_fallbackConcrete == null)
                {
                    _fallbackConcrete = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    _fallbackConcrete.color = new Color(0.84f, 0.85f, 0.86f);
                }
            }
            if (_fallbackGlass == null)
                _fallbackGlass = FindMat("ClearGlass") ?? _fallbackConcrete;
            if (_fallbackWood == null)
                _fallbackWood = FindMat("WoodBrown") ?? FindMat("CharcoalGray") ?? _fallbackConcrete;

            EnsureVariedMeshes();
        }

        private Material FindMat(string key)
        {
            if (_buildingMaterials.TryGetValue(key, out var m)) return m;
            foreach (var kv in _buildingMaterials)
            {
                if (kv.Key.Contains(key)) return kv.Value;
            }
            return null;
        }

        private void EnsureVariedMeshes()
        {
            if (_variedChunkMeshes != null) return;
            _variedChunkMeshes = new Mesh[3];
            for (int v = 0; v < 3; v++)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Mesh src = tmp.GetComponent<MeshFilter>().sharedMesh;
                Mesh m = Instantiate(src);
                m.name = $"FracturedChunk_{v}";
                var verts = m.vertices;
                var rng = new System.Random(700 + v * 37);
                for (int i = 0; i < verts.Length; i++)
                {
                    verts[i].x *= 1f + (float)(rng.NextDouble() * 0.35 - 0.15);
                    verts[i].y *= 1f + (float)(rng.NextDouble() * 0.30 - 0.15);
                    verts[i].z *= 1f + (float)(rng.NextDouble() * 0.35 - 0.15);
                }
                m.vertices = verts;
                m.RecalculateNormals();
                m.RecalculateBounds();
                _variedChunkMeshes[v] = m;
                DestroyImmediate(tmp);
            }
        }

        public void SpawnFloorCollapseDebris(int floorIndex, Vector3 floorCenter, Vector3 halfExtents, Vector3 blastOrigin, float blastForce)
        {
            EnsureVariedMeshes();
            var rng = new System.Random(1000 + floorIndex * 131);

            Material wallMat = FindMat("WhiteConcrete") ?? _fallbackConcrete;
            Material facadeMat = FindMat("PorticoGray") ?? FindMat("AluminumMetal") ?? _fallbackConcrete;
            Material accentMat = (floorIndex % 3 == 0 ? FindMat("BolivianRed") : (floorIndex % 3 == 1 ? FindMat("BolivianYellow") : FindMat("BolivianGreen"))) ?? wallMat;
            Material slabMat = FindMat("LightGreyConcrete") ?? _fallbackConcrete;
            Material roofMat = FindMat("CorrugatedRoof") ?? facadeMat;

            // 1. Heroic large architectural sections (slabs, beams, facade segments)
            int largeCount = floorIndex == 4 ? 18 : 14;
            for (int i = 0; i < largeCount; i++)
            {
                Vector3 pos = floorCenter + new Vector3(
                    Mathf.Lerp(-halfExtents.x, halfExtents.x, (float)rng.NextDouble()),
                    Mathf.Lerp(-0.6f, 1.4f, (float)rng.NextDouble()),
                    Mathf.Lerp(-halfExtents.z, halfExtents.z, (float)rng.NextDouble()));

                bool isSlab = i % 3 == 0;
                Vector3 scale = isSlab
                    ? new Vector3(RandomRange(rng, 2.4f, 4.8f), RandomRange(rng, 0.32f, 0.55f), RandomRange(rng, 2.4f, 4.8f))
                    : new Vector3(RandomRange(rng, 1.4f, 3.2f), RandomRange(rng, 1.2f, 2.6f), RandomRange(rng, 0.28f, 0.55f));

                Material mat = (floorIndex == 4 && i % 4 == 0) ? roofMat : (isSlab ? slabMat : (i % 5 == 0 ? accentMat : wallMat));
                SpawnChunk($"HeroChunk_F{floorIndex}_{i}", pos, scale, mat, mass: 120f, blastOrigin, blastForce, keepColliderWhenStatic: true, rng);
            }

            // 2. Medium wall fragments, shattered glass panels, and affected furniture
            int medCount = 26;
            for (int i = 0; i < medCount; i++)
            {
                Vector3 pos = floorCenter + new Vector3(
                    Mathf.Lerp(-halfExtents.x, halfExtents.x, (float)rng.NextDouble()),
                    Mathf.Lerp(-0.8f, 1.2f, (float)rng.NextDouble()),
                    Mathf.Lerp(-halfExtents.z, halfExtents.z, (float)rng.NextDouble()));

                int kind = i % 4;
                Vector3 scale;
                Material mat;
                if (kind == 0) // Shattered glass pane
                {
                    scale = new Vector3(RandomRange(rng, 0.7f, 1.5f), RandomRange(rng, 0.7f, 1.4f), 0.06f);
                    mat = _fallbackGlass;
                }
                else if (kind == 1) // Furniture / desk chunk
                {
                    scale = new Vector3(RandomRange(rng, 0.65f, 1.2f), RandomRange(rng, 0.45f, 0.75f), RandomRange(rng, 0.5f, 0.9f));
                    mat = _fallbackWood;
                }
                else // Concrete / facade fragment
                {
                    scale = new Vector3(RandomRange(rng, 0.6f, 1.4f), RandomRange(rng, 0.4f, 1.1f), RandomRange(rng, 0.3f, 0.7f));
                    mat = (i % 6 == 0) ? facadeMat : wallMat;
                }

                SpawnChunk($"Debris_F{floorIndex}_{i}", pos, scale, mat, mass: 25f, blastOrigin, blastForce * 1.25f, keepColliderWhenStatic: kind != 0, rng);
            }

            if (_stabilizeRoutine == null)
                _stabilizeRoutine = StartCoroutine(StabilizeRestingDebrisRoutine());
        }

        public void SpawnRuinsCore(Vector3 buildingCenter)
        {
            EnsureVariedMeshes();
            var rng = new System.Random(999);
            Material concrete = FindMat("LightGreyConcrete") ?? _fallbackConcrete;
            Material wall = FindMat("WhiteConcrete") ?? _fallbackConcrete;
            Material roof = FindMat("CorrugatedRoof") ?? concrete;

            // Persistent collapsed ruin slabs & tilted structural beams across the footprint
            for (int i = 0; i < 24; i++)
            {
                float rx = Mathf.Lerp(-9.0f, 9.0f, (float)rng.NextDouble());
                float rz = Mathf.Lerp(1.0f, 33.0f, (float)rng.NextDouble());
                float ry = RandomRange(rng, 0.25f, 2.2f);
                Vector3 pos = new Vector3(buildingCenter.x + rx, ry, buildingCenter.z + rz);
                Vector3 scale = (i % 3 == 0)
                    ? new Vector3(RandomRange(rng, 3.5f, 6.2f), RandomRange(rng, 0.35f, 0.6f), RandomRange(rng, 3.0f, 5.2f))
                    : new Vector3(RandomRange(rng, 1.8f, 3.8f), RandomRange(rng, 0.9f, 1.8f), RandomRange(rng, 0.5f, 1.2f));
                Quaternion rot = Quaternion.Euler(RandomRange(rng, -28f, 28f), RandomRange(rng, 0f, 360f), RandomRange(rng, -24f, 24f));

                var go = new GameObject($"Ruins_Slab_{i}");
                go.transform.SetParent(transform, false);
                go.transform.position = pos;
                go.transform.rotation = rot;
                go.transform.localScale = scale;
                go.AddComponent<MeshFilter>().sharedMesh = _variedChunkMeshes[i % _variedChunkMeshes.Length];
                go.AddComponent<MeshRenderer>().sharedMaterial = i % 5 == 0 ? roof : (i % 2 == 0 ? concrete : wall);
                go.AddComponent<BoxCollider>();
                _debrisObjects.Add(go);
            }
        }

        public void ClearAll()
        {
            if (_stabilizeRoutine != null)
            {
                StopCoroutine(_stabilizeRoutine);
                _stabilizeRoutine = null;
            }
            _activeBodies.Clear();
            for (int i = 0; i < _debrisObjects.Count; i++)
            {
                if (_debrisObjects[i] != null) Destroy(_debrisObjects[i]);
            }
            _debrisObjects.Clear();
        }

        public Material ConcreteCutMaterial => _fallbackConcrete;

        public void RegisterExternalChunk(GameObject go, Rigidbody rb, Vector3 blastOrigin, float blastForce, bool keepColliderWhenStatic)
        {
            if (go == null) return;
            if (!keepColliderWhenStatic)
                go.name += "_NoStaticCol";

            if (rb != null)
            {
                var impactDmg = go.GetComponent<DebrisImpactDamage>() ?? go.AddComponent<DebrisImpactDamage>();
                impactDmg.Initialize(rb, _vfx, _audio);

                Vector3 dir = (go.transform.position - blastOrigin);
                dir.y = Mathf.Abs(dir.y) * 0.35f + Random.Range(0.25f, 0.8f);
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.up;
                rb.AddForce(dir.normalized * blastForce * Random.Range(0.65f, 1.35f), ForceMode.VelocityChange);
                rb.AddTorque(new Vector3(Random.Range(-5f, 5f), Random.Range(-5f, 5f), Random.Range(-5f, 5f)), ForceMode.VelocityChange);
                _activeBodies.Add(rb);
                if (_stabilizeRoutine == null)
                    _stabilizeRoutine = StartCoroutine(StabilizeRestingDebrisRoutine());
            }

            _debrisObjects.Add(go);
        }

        private void SpawnChunk(
            string objName, Vector3 pos, Vector3 scale, Material mat, float mass,
            Vector3 blastOrigin, float blastForce, bool keepColliderWhenStatic, System.Random rng)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(RandomRange(rng, 0f, 360f), RandomRange(rng, 0f, 360f), RandomRange(rng, 0f, 360f));
            go.transform.localScale = scale;

            go.AddComponent<MeshFilter>().sharedMesh = _variedChunkMeshes[rng.Next(_variedChunkMeshes.Length)];
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var col = go.AddComponent<BoxCollider>();
            if (!keepColliderWhenStatic)
                go.name += "_NoStaticCol";

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.25f;
            rb.angularDamping = 0.35f;

            var impactDmg = go.AddComponent<DebrisImpactDamage>();
            impactDmg.Initialize(rb, _vfx, _audio);

            Vector3 dir = (pos - blastOrigin);
            dir.y = Mathf.Abs(dir.y) * 0.4f + RandomRange(rng, 0.25f, 0.85f);
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.up;
            rb.AddForce(dir.normalized * blastForce * RandomRange(rng, 0.7f, 1.4f), ForceMode.VelocityChange);
            rb.AddTorque(new Vector3(RandomRange(rng, -6f, 6f), RandomRange(rng, -6f, 6f), RandomRange(rng, -6f, 6f)), ForceMode.VelocityChange);

            _debrisObjects.Add(go);
            _activeBodies.Add(rb);
        }

        private IEnumerator StabilizeRestingDebrisRoutine()
        {
            var age = new Dictionary<Rigidbody, float>();
            var pushedDown = new HashSet<Rigidbody>();
            while (true)
            {
                yield return new WaitForSeconds(0.75f);
                for (int i = _activeBodies.Count - 1; i >= 0; i--)
                {
                    var rb = _activeBodies[i];
                    if (rb == null)
                    {
                        _activeBodies.RemoveAt(i);
                        continue;
                    }

                    if (!age.ContainsKey(rb)) age[rb] = 0f;
                    age[rb] += 0.75f;

                    var col = rb.GetComponent<Collider>();
                    float yPos = rb.transform.position.y;
                    bool nearGroundLevel = yPos < 3.8f;
                    bool grounded = nearGroundLevel && IsGroundedChunk(rb, col);
                    bool lowVel = rb.linearVelocity.sqrMagnitude < 0.03f && rb.angularVelocity.sqrMagnitude < 0.03f;

                    // If stuck mid-air after 6.5s, unjam by pushing downward before giving up
                    if (!grounded && age[rb] >= 6.5f && lowVel && !pushedDown.Contains(rb))
                    {
                        pushedDown.Add(rb);
                        rb.AddForce(Vector3.down * 10f, ForceMode.VelocityChange);
                        continue;
                    }

                    // Only freeze into static rubble once genuinely resting near the ground
                    bool settledOnGround = grounded && age[rb] > 2.2f && lowVel;
                    bool expiredLow = nearGroundLevel && age[rb] > 11.0f;

                    if (settledOnGround || expiredLow)
                    {
                        bool keepCol = !rb.gameObject.name.EndsWith("_NoStaticCol");
                        var dmg = rb.GetComponent<DebrisImpactDamage>();
                        if (dmg != null)
                        {
                            dmg.DisableHazard();
                            Destroy(dmg);
                        }
                        Destroy(rb);
                        if (!keepCol && col != null)
                        {
                            Destroy(col);
                        }
                        else if (keepCol && col != null)
                        {
                            var obs = col.gameObject.GetComponent<UnityEngine.AI.NavMeshObstacle>() ?? col.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
                            obs.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
                            obs.carving = true;
                        }
                        age.Remove(rb);
                        pushedDown.Remove(rb);
                        _activeBodies.RemoveAt(i);
                    }
                    else if (!nearGroundLevel && age[rb] > 13.0f)
                    {
                        // Never freeze jammed airborne debris in the sky: clean it up instead
                        age.Remove(rb);
                        pushedDown.Remove(rb);
                        _activeBodies.RemoveAt(i);
                        _debrisObjects.Remove(rb.gameObject);
                        Destroy(rb.gameObject);
                    }
                }
                if (_activeBodies.Count == 0)
                {
                    _stabilizeRoutine = null;
                    yield break;
                }
            }
        }

        private static bool IsGroundedChunk(Rigidbody rb, Collider col)
        {
            Vector3 origin = col != null ? col.bounds.center : rb.transform.position;
            float rayDist = (col != null ? col.bounds.extents.y : 0.4f) + 0.65f;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, rayDist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider != null && hits[i].collider != col)
                    return true;
            }
            return origin.y <= 1.25f;
        }

        private static float RandomRange(System.Random rng, float min, float max) =>
            Mathf.Lerp(min, max, (float)rng.NextDouble());
    }
}
