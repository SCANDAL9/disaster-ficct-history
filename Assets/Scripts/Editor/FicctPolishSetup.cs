using System;
using System.Collections.Generic;
using System.IO;
using FicctModulo236.Destruction;
using FicctModulo236.Interaction;
using FicctModulo236.Interaction.NPC;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Applies visual polish across all 11 parking pickups, updates the campus alligator
    /// to the detailed procedural reptile model, persists generated meshes/materials/textures,
    /// saves Modulo236_FICCT.unity, and renders v18 inspection screenshots.
    /// </summary>
    public static class FicctPolishSetup
    {
        private const string ArtifactsDir = "/home/chayomi/.gemini/antigravity-cli/brain/5f64c508-0317-4f03-ba34-7cb99ef97d53";

        [MenuItem("FICCT/Aplicar Pulido Visual Objetos y Caimán")]
        public static void ApplyAll()
        {
            var scene = EditorSceneManager.OpenScene(FicctSceneGenerator.ScenePath, OpenSceneMode.Single);

            RebuildAllPickupsInBlueBay();
            RebuildAlligatorsInScene();

            bool saved = EditorSceneManager.SaveScene(scene, FicctSceneGenerator.ScenePath);
            if (!saved)
                throw new InvalidOperationException($"Failed to save scene at {FicctSceneGenerator.ScenePath}");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FICCT-POLISH] Scene, detailed pickups, and articulated alligator saved cleanly.");

            CaptureVerificationShots();
        }

        private static void RebuildAllPickupsInBlueBay()
        {
            GameObject bayGroup = GameObject.Find("Parqueo_Objetos_Inicio");
            if (bayGroup == null)
                throw new InvalidOperationException("Parqueo_Objetos_Inicio not found in Modulo236_FICCT.unity");

            var pickups = bayGroup.GetComponentsInChildren<WorldItemPickup>(true);
            int counter = 0;

            foreach (var pickup in pickups)
            {
                if (pickup == null) continue;
                GameObject go = pickup.gameObject;
                string id = pickup.ItemDefinition != null ? pickup.ItemDefinition.ItemId : go.name.ToLowerInvariant();
                Color accent = pickup.ItemDefinition != null ? pickup.ItemDefinition.AccentColor : new Color(0.25f, 0.75f, 0.95f);

                // Reset scale to real 1:1 world scale (fixes miniature 0.3x extinguisher)
                Vector3 pos = go.transform.position;
                go.transform.localScale = Vector3.one;

                // Strip raw root MeshFilter/MeshRenderer/Collider and old visual children
                StripRootMeshAndOldChildren(go);

                GameObject visualRoot = null;
                if (id == "extintor" || go.name == "Pickup_Extintor")
                {
                    visualRoot = FireExtinguisherVisual.CreateModel(go.transform, "ExtintorVisual", out _, false);
                }
                else if (id == "mando_destruccion" || go.name == "Pickup_MandoDestruccion")
                {
                    var tempRemote = RemoteDetonatorVisual.CreateWorldModel("RemoteVisualTemp");
                    while (tempRemote.transform.childCount > 0)
                        tempRemote.transform.GetChild(0).SetParent(go.transform, false);
                    UnityEngine.Object.DestroyImmediate(tempRemote);
                    visualRoot = go;
                }
                else if (id == "lanzallamas" || go.name == "Pickup_Lanzallamas")
                {
                    visualRoot = WeaponVisualBuilder.CreateFlamethrowerVisual(go.transform, "Visual", out _, false);
                }
                else if (id == "arma_destructora" || go.name == "Pickup_ArmaDestructora")
                {
                    visualRoot = WeaponVisualBuilder.CreateFractureBlasterVisual(go.transform, "Visual", out _, false);
                }
                else
                {
                    visualRoot = PickupVisualFactory.CreateVisualForItem(id, go.transform);
                }

                // Add subtle ground marker pad beneath item
                CreateGroundMarkerPad(go.transform, accent);

                // Persist generated assets cleanly
                PersistProceduralAssets(go, $"Props/Prop_{Sanitize(go.name)}_{counter++}");

                // Fit pickup BoxCollider and rest flush on parking surface
                FitPickupColliderAndGround(go, pos);
            }

            Debug.Log($"[FICCT-POLISH] Rebuilt {pickups.Length} detailed PBR pickups in Parqueo_Objetos_Inicio.");
        }

        private static void StripRootMeshAndOldChildren(GameObject go)
        {
            var rootMr = go.GetComponent<MeshRenderer>();
            if (rootMr != null) UnityEngine.Object.DestroyImmediate(rootMr);
            var rootMf = go.GetComponent<MeshFilter>();
            if (rootMf != null) UnityEngine.Object.DestroyImmediate(rootMf);
            foreach (var col in go.GetComponents<Collider>())
                UnityEngine.Object.DestroyImmediate(col);

            var oldRemote = go.GetComponent<RemoteDetonatorVisual>();
            if (oldRemote != null) UnityEngine.Object.DestroyImmediate(oldRemote);

            for (int i = go.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
        }

        private static void CreateGroundMarkerPad(Transform parent, Color accent)
        {
            var padMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.22f, 0.008f, 0.001f, 20, 1, "PickupPad");
            var padMat = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(0.14f, 0.16f, 0.20f), 0.35f, 0.6f, emission: accent * 0.28f);
            ProceduralPropMeshUtility.CreateMeshPart(parent, "MarkerPad", padMesh, new Vector3(0f, 0.002f, 0f), Quaternion.identity, padMat);
        }

        private static void FitPickupColliderAndGround(GameObject go, Vector3 approxPos)
        {
            Vector3 groundPt = RaycastGround(new Vector3(approxPos.x, 2f, approxPos.z), -0.25f);
            go.transform.position = groundPt;

            var renderers = go.GetComponentsInChildren<Renderer>(true);
            Bounds combined = new Bounds(groundPt, Vector3.zero);
            bool hasBounds = false;
            foreach (var r in renderers)
            {
                if (r.name == "MarkerPad") continue;
                if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                else combined.Encapsulate(r.bounds);
            }

            if (hasBounds)
            {
                float liftY = groundPt.y + 0.01f - combined.min.y;
                foreach (Transform child in go.transform)
                {
                    if (child.name != "MarkerPad")
                        child.position += Vector3.up * liftY;
                }
                combined.center += Vector3.up * liftY;
            }

            var bc = go.AddComponent<BoxCollider>();
            if (hasBounds)
            {
                bc.center = go.transform.InverseTransformPoint(combined.center);
                Vector3 sz = combined.size;
                bc.size = new Vector3(Mathf.Max(0.26f, sz.x + 0.06f), Mathf.Max(0.24f, sz.y + 0.06f), Mathf.Max(0.26f, sz.z + 0.06f));
            }
            else
            {
                bc.center = new Vector3(0f, 0.15f, 0f);
                bc.size = new Vector3(0.32f, 0.30f, 0.32f);
            }
        }

        private static void RebuildAlligatorsInScene()
        {
            var gators = UnityEngine.Object.FindObjectsByType<AlligatorController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int idx = 0;
            foreach (var gator in gators)
            {
                if (gator == null) continue;
                var oldVisual = gator.transform.Find("VisualRoot");
                if (oldVisual != null)
                    UnityEngine.Object.DestroyImmediate(oldVisual.gameObject);

                var rig = AlligatorVisual.CreateDetailedModel(gator.transform);
                PersistProceduralAssets(rig.VisualRoot, $"Alligator/Gator_{idx++}");
            }
            Debug.Log($"[FICCT-POLISH] Rebuilt {gators.Length} alligator visual rigs with scale textures & multi-jointed limbs.");
        }

        private static void PersistProceduralAssets(GameObject root, string folderSuffix)
        {
            string texDir = $"Assets/Generated/Textures/{folderSuffix}";
            string matDir = $"Assets/Generated/Materials/{folderSuffix}";
            string meshDir = $"Assets/Generated/Meshes/{folderSuffix}";
            EnsureFolder(texDir);
            EnsureFolder(matDir);
            EnsureFolder(meshDir);

            var texMap = new Dictionary<Texture, Texture>();
            var matMap = new Dictionary<Material, Material>();
            var meshMap = new Dictionary<Mesh, Mesh>();
            int texIdx = 0, matIdx = 0, meshIdx = 0;

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || AssetDatabase.Contains(m)) continue;

                    if (!matMap.TryGetValue(m, out Material savedMat))
                    {
                        PersistTextureProp(m, "_BaseMap", texDir, texMap, ref texIdx);
                        PersistTextureProp(m, "_MainTex", texDir, texMap, ref texIdx);
                        PersistTextureProp(m, "_BumpMap", texDir, texMap, ref texIdx);
                        PersistTextureProp(m, "_EmissionMap", texDir, texMap, ref texIdx);

                        string path = $"{matDir}/Mat_{matIdx++}.mat";
                        savedMat = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (savedMat != null)
                            EditorUtility.CopySerialized(m, savedMat);
                        else
                        {
                            savedMat = new Material(m);
                            AssetDatabase.CreateAsset(savedMat, path);
                        }
                        matMap[m] = savedMat;
                    }
                    mats[i] = savedMat;
                    dirty = true;
                }
                if (dirty) r.sharedMaterials = mats;
            }

            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = mf.sharedMesh;
                if (mesh == null || AssetDatabase.Contains(mesh)) continue;
                if (!meshMap.TryGetValue(mesh, out Mesh savedMesh))
                {
                    string safeName = Sanitize(string.IsNullOrEmpty(mesh.name) ? $"Mesh_{meshIdx}" : mesh.name);
                    string path = $"{meshDir}/{safeName}_{meshIdx++}.asset";
                    savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (savedMesh != null)
                        EditorUtility.CopySerialized(mesh, savedMesh);
                    else
                    {
                        savedMesh = UnityEngine.Object.Instantiate(mesh);
                        savedMesh.name = safeName;
                        AssetDatabase.CreateAsset(savedMesh, path);
                    }
                    meshMap[mesh] = savedMesh;
                }
                mf.sharedMesh = savedMesh;
            }
        }

        private static void PersistTextureProp(Material mat, string prop, string texDir, Dictionary<Texture, Texture> texMap, ref int idx)
        {
            if (!mat.HasProperty(prop)) return;
            Texture t = mat.GetTexture(prop);
            if (t == null || AssetDatabase.Contains(t)) return;

            if (!texMap.TryGetValue(t, out Texture savedTex))
            {
                string path = $"{texDir}/Tex_{idx++}.asset";
                savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (savedTex == null)
                {
                    var clone = UnityEngine.Object.Instantiate(t);
                    AssetDatabase.CreateAsset(clone, path);
                    savedTex = clone;
                }
                texMap[t] = savedTex;
            }
            mat.SetTexture(prop, savedTex);
        }

        public static void CaptureVerificationShots()
        {
            Directory.CreateDirectory(ArtifactsDir);

            var playerCam = GameObject.Find("MainCamera");
            if (playerCam != null) playerCam.SetActive(false);
            var playerObj = GameObject.Find("Player_FirstPerson");
            if (playerObj != null) playerObj.SetActive(false);

            var camObj = new GameObject("TempPolishInspectCam");
            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.55f, 0.74f, 0.92f);
            FicctUrpPipelineSetup.ConfigureCameraForUrp(cam);

            try
            {
                // 1. Overview of all 11 pickups on blue bay
                RenderShot(cam, "inspect_pickups_overview_v18.png",
                    new Vector3(-16.6f, 2.0f, 28.0f), new Vector3(-13.4f, 0.1f, 31.3f), 1280, 800);

                // 2. Low close-up across the front row & weapons/extinguisher
                RenderShot(cam, "inspect_pickups_closeup_v18.png",
                    new Vector3(-14.3f, 0.75f, 28.9f), new Vector3(-13.2f, 0.18f, 31.4f), 1280, 800);

                // 3. Detailed Alligator close-up (3/4 front view)
                var gator = GameObject.Find("NPC_Caiman_Campus");
                if (gator != null)
                {
                    Vector3 gp = gator.transform.position;
                    Vector3 fwd = gator.transform.forward;
                    Vector3 right = gator.transform.right;
                    RenderShot(cam, "inspect_alligator_polish_v18.png",
                        gp + fwd * 2.15f + right * 1.45f + Vector3.up * 0.95f,
                        gp + fwd * 0.35f + Vector3.up * 0.24f, 1280, 800);
                }

                // 4. Prone / knockdown preview of player body in 3rd person after >2m fall
                if (playerObj != null)
                {
                    playerObj.SetActive(true);
                    var fpc = playerObj.GetComponent<FirstPersonController>();
                    var body = playerObj.transform.Find("PlayerBody_ThirdPerson") ?? playerObj.transform.GetChild(0);
                    Vector3 oldPos = playerObj.transform.position;
                    Quaternion oldBodyRot = body != null ? body.localRotation : Quaternion.identity;
                    Vector3 oldBodyPos = body != null ? body.localPosition : Vector3.zero;
                    bool wasBodyActive = body != null && body.gameObject.activeSelf;

                    if (body != null)
                    {
                        body.gameObject.SetActive(true);
                        body.localRotation = Quaternion.Euler(82f, 0f, 12f);
                        body.localPosition = new Vector3(0f, 0.14f, -0.35f);
                    }
                    RenderShot(cam, "inspect_fall_prone_v18.png",
                        oldPos + new Vector3(2.2f, 1.35f, 2.0f),
                        oldPos + new Vector3(0f, 0.25f, 0f), 1280, 800);

                    if (body != null)
                    {
                        body.localRotation = oldBodyRot;
                        body.localPosition = oldBodyPos;
                        body.gameObject.SetActive(wasBodyActive);
                    }
                    playerObj.SetActive(false);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camObj);
                if (playerObj != null) playerObj.SetActive(true);
                if (playerCam != null) playerCam.SetActive(true);
            }

            Debug.Log($"[FICCT-POLISH] Saved v18 verification PNGs to {ArtifactsDir}");
        }

        private static Vector3 RaycastGround(Vector3 probeOrigin, float fallbackY)
        {
            if (Physics.Raycast(probeOrigin, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point;
            return new Vector3(probeOrigin.x, fallbackY, probeOrigin.z);
        }

        private static void RenderShot(Camera cam, string fileName, Vector3 pos, Vector3 lookAt, int width, int height)
        {
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);

            File.WriteAllBytes(Path.Combine(ArtifactsDir, fileName), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static string Sanitize(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Item";
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name.Replace('/', '_').Replace(' ', '_');
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
