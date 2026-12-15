using System;
using System.Collections.Generic;
using System.IO;
using FicctModulo236.Interaction.NPC;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Places the interactive steel alligator cage on FrontEastLawn (grass directly in front of the parking lot),
    /// moves NPC_Caiman_Campus inside the enclosure, re-bakes NavMesh with the gate doorway openable,
    /// persists generated assets, saves Modulo236_FICCT.unity, and renders v19 verification screenshots.
    /// </summary>
    public static class FicctAlligatorCageSetup
    {
        private const string ArtifactsDir = "/home/chayomi/.gemini/antigravity-cli/brain/5f64c508-0317-4f03-ba34-7cb99ef97d53";

        [MenuItem("FICCT/Colocar Jaula del Caimán en Pasto Frente al Parqueo")]
        public static void ApplyAll()
        {
            var scene = EditorSceneManager.OpenScene(FicctSceneGenerator.ScenePath, OpenSceneMode.Single);

            // Destroy any prior cage instance idempotently
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t != null && t.name == "AlligatorCage_Campus")
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            // FrontEastLawn sits around (-13.68, -0.3, 48.1) with size (16.15 x 8.6), directly in front (+Z) of the parking lot.
            Vector3 cagePos = RaycastGround(new Vector3(-14.0f, 3.0f, 47.8f), -0.23f);
            Quaternion cageRot = Quaternion.Euler(0f, 180f, 0f); // Gate faces -Z toward the parking lot

            Transform worldRoot = GameObject.Find("Modulo236_FICCT_World")?.transform;
            var cage = AlligatorCageVisualBuilder.CreateCage(worldRoot, cagePos, cageRot, "AlligatorCage_Campus");
            PersistCageAssets(cage.gameObject);

            // Move NPC_Caiman_Campus inside the enclosure on the grass
            var gator = GameObject.Find("NPC_Caiman_Campus")?.GetComponent<AlligatorController>();
            if (gator == null)
                throw new InvalidOperationException("NPC_Caiman_Campus not found in Modulo236_FICCT.unity");

            gator.SetHome(cagePos + Vector3.up * 0.02f, Quaternion.Euler(0f, 180f, 0f));
            gator.BindHomeCage(cage);
            EditorUtility.SetDirty(gator);
            EditorUtility.SetDirty(cage);

            // Bake NavMesh with the gate leaf collider & obstacle temporarily disabled so the doorway floor connects cleanly,
            // then re-enable them so NavMeshObstacle carving controls passage dynamically at runtime.
            var gateCol = cage.GetComponentInChildren<AlligatorCageGate>()?.GetComponent<Collider>();
            var gateObs = cage.GateNavObstacle;
            if (gateCol != null) gateCol.enabled = false;
            if (gateObs != null) gateObs.enabled = false;

            try
            {
                var navSetup = UnityEngine.Object.FindFirstObjectByType<CampusNavMeshSetup>(FindObjectsInactive.Include);
                if (navSetup != null)
                    navSetup.EnsureAndBake();
            }
            finally
            {
                if (gateCol != null) gateCol.enabled = true;
                if (gateObs != null) gateObs.enabled = !cage.IsGateOpen;
            }

            bool saved = EditorSceneManager.SaveScene(scene, FicctSceneGenerator.ScenePath);
            if (!saved)
                throw new InvalidOperationException($"Failed to save scene at {FicctSceneGenerator.ScenePath}");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FICCT-CAGE] AlligatorCage_Campus & NPC_Caiman_Campus placed on FrontEastLawn and NavMesh baked.");

            CaptureVerificationShots(cage);
        }

        private static void PersistCageAssets(GameObject cageRoot)
        {
            const string texDir = "Assets/Generated/Textures/Props/AlligatorCage";
            const string matDir = "Assets/Generated/Materials/Props/AlligatorCage";
            EnsureFolder(texDir);
            EnsureFolder(matDir);

            var texMap = new Dictionary<Texture, Texture>();
            var matMap = new Dictionary<Material, Material>();
            int texIdx = 0, matIdx = 0;

            foreach (var r in cageRoot.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || AssetDatabase.Contains(m)) continue;

                    if (!matMap.TryGetValue(m, out Material savedMat))
                    {
                        if (m.HasProperty("_BaseMap"))
                        {
                            Texture t = m.GetTexture("_BaseMap");
                            if (t != null && !AssetDatabase.Contains(t))
                            {
                                if (!texMap.TryGetValue(t, out Texture savedTex))
                                {
                                    string tPath = $"{texDir}/Tex_{texIdx++}.asset";
                                    savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(tPath);
                                    if (savedTex == null)
                                    {
                                        var clone = UnityEngine.Object.Instantiate(t);
                                        AssetDatabase.CreateAsset(clone, tPath);
                                        savedTex = clone;
                                    }
                                    texMap[t] = savedTex;
                                }
                                m.SetTexture("_BaseMap", savedTex);
                                m.mainTexture = savedTex;
                            }
                        }

                        string mPath = $"{matDir}/Mat_{matIdx++}.mat";
                        savedMat = AssetDatabase.LoadAssetAtPath<Material>(mPath);
                        if (savedMat != null) EditorUtility.CopySerialized(m, savedMat);
                        else
                        {
                            savedMat = new Material(m);
                            AssetDatabase.CreateAsset(savedMat, mPath);
                        }
                        matMap[m] = savedMat;
                    }
                    mats[i] = savedMat;
                    dirty = true;
                }
                if (dirty) r.sharedMaterials = mats;
            }
        }

        private static void CaptureVerificationShots(AlligatorCageController cage)
        {
            Directory.CreateDirectory(ArtifactsDir);

            var playerCam = GameObject.Find("MainCamera");
            if (playerCam != null) playerCam.SetActive(false);
            var playerObj = GameObject.Find("Player_FirstPerson");
            if (playerObj != null) playerObj.SetActive(false);

            var camObj = new GameObject("TempCageInspectCam");
            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            cam.fieldOfView = 54f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.55f, 0.74f, 0.92f);
            FicctUrpPipelineSetup.ConfigureCameraForUrp(cam);

            try
            {
                Vector3 gp = cage.transform.position;
                // 1. Closed cage on grass in front of parking lot
                cage.SetGateOpen(false);
                RenderShot(cam, "inspect_cage_closed_v19.png",
                    gp + new Vector3(-4.2f, 2.3f, -6.2f),
                    gp + new Vector3(0f, 0.8f, 0f), 1280, 800);

                // 2. Open gate preview (then restore closed without saving dirty state)
                cage.SetGateOpen(true);
                RenderShot(cam, "inspect_cage_open_v19.png",
                    gp + new Vector3(-2.6f, 2.0f, -5.8f),
                    gp + new Vector3(0.4f, 0.75f, 0f), 1280, 800);
                cage.SetGateOpen(false);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camObj);
                if (playerObj != null) playerObj.SetActive(true);
                if (playerCam != null) playerCam.SetActive(true);
            }

            Debug.Log($"[FICCT-CAGE] Saved v19 cage PNGs to {ArtifactsDir}");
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
