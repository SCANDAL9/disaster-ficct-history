using System;
using System.Collections.Generic;
using System.IO;
using FicctModulo236.Architecture;
using FicctModulo236.Destruction;
using FicctModulo236.Interaction;
using FicctModulo236.Interaction.NPC;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Applies the verified fixes across scene geometry, URP VFX catalog, inventory weapons,
    /// NavMesh, inspection captures, and StandaloneLinux64 player build:
    /// 1. Replaces pitched tinglado roof on Modulo 236 with flat concrete FICCT roof deck + towers.
    /// 2. Rebuilds PyroEffectsCatalog including Flamethrower_URP (playOnAwake = false).
    /// 3. Adds lanzallamas and arma_destructora items to Parqueo_Objetos_Inicio + FractureTool test targets.
    /// </summary>
    public static class FicctPhaseFixSetup
    {
        private const string ArtifactsDir = "/home/chayomi/.gemini/antigravity-cli/brain/5f64c508-0317-4f03-ba34-7cb99ef97d53";

        [MenuItem("FICCT/Aplicar Fix Techo, Destrucción, Controles y Armas")]
        public static void ApplyAll()
        {
            // 1. Rebuild PyroParticles URP catalog including Flamethrower_URP
            string pyroSummary = PyroUrpMaterialConverter.ConvertAndBuildCatalog();
            Debug.Log($"[FICCT-FIX] {pyroSummary}");

            // 2. Open Modulo 236 scene and rebuild only ExteriorShell (flat rectangular FICCT roof)
            var scene = EditorSceneManager.OpenScene(FicctSceneGenerator.ScenePath, OpenSceneMode.Single);
            RebuildExteriorShellFlatRoof();

            // 3. Re-bake campus NavMesh to match rebuilt ExteriorShell
            var navSetup = UnityEngine.Object.FindFirstObjectByType<CampusNavMeshSetup>(FindObjectsInactive.Include);
            if (navSetup != null)
            {
                navSetup.EnsureAndBake();
                Debug.Log("[FICCT-FIX] Campus NavMesh re-baked successfully.");
            }

            // 4. Create/update weapon InventoryItemDefinitions & world pickups on blue parking bay
            var flameDef = EnsureItemDefinitionAsset(
                "Assets/Generated/Inventory/lanzallamas.asset",
                "lanzallamas",
                "Lanzallamas Portátil",
                "Proyector de llamas PyroParticles. Mantén Clic Izquierdo para proyectar fuego continuo sobre obstáculos o enemigos.",
                InventoryItemCategory.Reusable,
                "[Mantener Clic Izq] Disparar lanzallamas",
                new Color(0.98f, 0.45f, 0.10f, 1f));

            var blasterDef = EnsureItemDefinitionAsset(
                "Assets/Generated/Inventory/arma_destructora.asset",
                "arma_destructora",
                "Arma Destructora",
                "Proyector cinético FractureTool. Dispara con Clic Izquierdo para fracturar objetivos y muros del Módulo 236.",
                InventoryItemCategory.Reusable,
                "[Clic Izq] Disparar proyectil destructor",
                new Color(0.22f, 0.85f, 0.98f, 1f));

            PopulateWeaponsAndFractureTargets(flameDef, blasterDef);

            // 5. Restore full building 3D view & ensure BuildingDestructionController exists
            FicctSceneGenerator.RestoreFullBuilding3D();

            bool saved = EditorSceneManager.SaveScene(scene, FicctSceneGenerator.ScenePath);
            if (!saved)
                throw new InvalidOperationException($"Failed to save scene at {FicctSceneGenerator.ScenePath}");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FICCT-FIX] Scene and assets updated cleanly.");

            // 6. Capture visual inspection renders
            CaptureVerificationShots();
        }

        [MenuItem("FICCT/Fix: Run Tests and Build Linux")]
        public static void ApplyTestsAndBuildAll()
        {
            ApplyAll();
            FicctSanityTest.RunAllSanityTests();
            BuildLinuxPlayerOnly();
        }

        public static void BuildLinuxPlayerOnly()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { FicctSceneGenerator.ScenePath },
                locationPathName = "Builds/FICCT_Modulo236.x86_64",
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException($"Linux build failed: {report.summary.result}");

            Debug.Log($"[FICCT-FIX] Linux build succeeded: Builds/FICCT_Modulo236.x86_64 ({report.summary.totalSize / (1024f * 1024f):0.1f} MB)");
        }

        private static void RebuildExteriorShellFlatRoof()
        {
            GameObject campusContent = GameObject.Find("Modulo236_CampusContent");
            if (campusContent == null)
                throw new InvalidOperationException("Modulo236_CampusContent not found in Modulo236_FICCT.unity");

            Transform oldExterior = campusContent.transform.Find("ExteriorShell");
            int siblingIndex = oldExterior != null ? oldExterior.GetSiblingIndex() : 0;
            if (oldExterior != null)
                UnityEngine.Object.DestroyImmediate(oldExterior.gameObject);

            var mats = new MaterialLibrary();
            new ExteriorBuilder(mats).Build(campusContent.transform);

            Transform newExterior = campusContent.transform.Find("ExteriorShell");
            if (newExterior == null)
                throw new InvalidOperationException("ExteriorBuilder failed to recreate ExteriorShell");

            newExterior.SetSiblingIndex(siblingIndex);
            PersistExteriorAssetsIfMissing(mats, newExterior);

            Debug.Log("[FICCT-FIX] Rebuilt ExteriorShell with flat rectangular FICCT roof deck and towers.");
        }

        private static void PersistExteriorAssetsIfMissing(MaterialLibrary mats, Transform exteriorRoot)
        {
            EnsureFolder("Assets/Generated/Textures");
            EnsureFolder("Assets/Generated/Materials");
            EnsureFolder("Assets/Generated/Meshes");

            var texMap = new Dictionary<Texture2D, Texture2D>();
            foreach (var kvp in mats.Textures.CachedTextures)
            {
                string texPath = $"Assets/Generated/Textures/{SanitizeFilename(kvp.Key)}.asset";
                Texture2D existingTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (existingTex != null)
                {
                    texMap[kvp.Value] = existingTex;
                }
                else
                {
                    AssetDatabase.CreateAsset(kvp.Value, texPath);
                    texMap[kvp.Value] = kvp.Value;
                }
            }

            var matMap = new Dictionary<Material, Material>();
            foreach (var kvp in mats.CachedMaterials)
            {
                string matPath = $"Assets/Generated/Materials/{SanitizeFilename(kvp.Key)}.mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (existing != null)
                {
                    matMap[kvp.Value] = existing;
                }
                else
                {
                    if (kvp.Value.mainTexture is Texture2D t && texMap.TryGetValue(t, out Texture2D savedTex))
                    {
                        kvp.Value.mainTexture = savedTex;
                        if (kvp.Value.HasProperty("_BaseMap"))
                            kvp.Value.SetTexture("_BaseMap", savedTex);
                    }
                    AssetDatabase.CreateAsset(kvp.Value, matPath);
                    matMap[kvp.Value] = kvp.Value;
                }
            }

            foreach (MeshRenderer mr in exteriorRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                var shared = mr.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] != null && matMap.TryGetValue(shared[i], out Material mapped))
                    {
                        shared[i] = mapped;
                        dirty = true;
                    }
                }
                if (dirty) mr.sharedMaterials = shared;
            }

            int meshIdx = 0;
            foreach (MeshFilter mf in exteriorRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = mf.sharedMesh;
                if (mesh == null || AssetDatabase.Contains(mesh)) continue;
                string safeName = SanitizeFilename(string.IsNullOrEmpty(mesh.name) ? $"ExteriorMesh_{meshIdx}" : mesh.name);
                string meshPath = $"Assets/Generated/Meshes/FlatRoof_{safeName}_{meshIdx++}.asset";
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
        }

        private static InventoryItemDefinition EnsureItemDefinitionAsset(
            string assetPath,
            string itemId,
            string displayName,
            string description,
            InventoryItemCategory category,
            string useHint,
            Color accentColor)
        {
            EnsureFolder("Assets/Generated/Inventory");
            var def = AssetDatabase.LoadAssetAtPath<InventoryItemDefinition>(assetPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<InventoryItemDefinition>();
                AssetDatabase.CreateAsset(def, assetPath);
            }

            var so = new SerializedObject(def);
            so.FindProperty("itemId").stringValue = itemId;
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("description").stringValue = description;
            so.FindProperty("category").enumValueIndex = (int)category;
            so.FindProperty("useHint").stringValue = useHint;
            so.FindProperty("accentColor").colorValue = accentColor;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(def);
            return def;
        }

        private static void PopulateWeaponsAndFractureTargets(InventoryItemDefinition flameDef, InventoryItemDefinition blasterDef)
        {
            GameObject bayGroup = GameObject.Find("Parqueo_Objetos_Inicio");
            if (bayGroup == null)
                throw new InvalidOperationException("Parqueo_Objetos_Inicio not found in Modulo236_FICCT.unity");

            DestroyNamedObjects("Pickup_Lanzallamas");
            DestroyNamedObjects("Pickup_ArmaDestructora");

            Vector3 flamePos = RaycastGround(new Vector3(-14.55f, 2f, 31.2f), -0.25f) + Vector3.up * 0.14f;
            var flamePickup = new GameObject("Pickup_Lanzallamas");
            flamePickup.transform.SetParent(bayGroup.transform, true);
            flamePickup.transform.position = flamePos;
            flamePickup.transform.rotation = Quaternion.Euler(0f, 25f, 0f);
            WeaponVisualBuilder.CreateFlamethrowerVisual(flamePickup.transform, "Visual", out _, false);
            PersistRendererMaterials(flamePickup, "Pickup_Lanzallamas");
            var flameCol = flamePickup.AddComponent<BoxCollider>();
            flameCol.center = new Vector3(0f, 0.04f, 0.12f);
            flameCol.size = new Vector3(0.36f, 0.36f, 0.78f);
            flamePickup.AddComponent<WorldItemPickup>().Configure(flameDef);

            Vector3 blasterPos = RaycastGround(new Vector3(-12.45f, 2f, 31.2f), -0.25f) + Vector3.up * 0.14f;
            var blasterPickup = new GameObject("Pickup_ArmaDestructora");
            blasterPickup.transform.SetParent(bayGroup.transform, true);
            blasterPickup.transform.position = blasterPos;
            blasterPickup.transform.rotation = Quaternion.Euler(0f, -20f, 0f);
            WeaponVisualBuilder.CreateFractureBlasterVisual(blasterPickup.transform, "Visual", out _, false);
            PersistRendererMaterials(blasterPickup, "Pickup_ArmaDestructora");
            var blasterCol = blasterPickup.AddComponent<BoxCollider>();
            blasterCol.center = new Vector3(0f, 0.02f, 0.08f);
            blasterCol.size = new Vector3(0.34f, 0.34f, 0.68f);
            blasterPickup.AddComponent<WorldItemPickup>().Configure(blasterDef);

            // Spawn 2 Fracturable test props nearby north of the blue bay for shooting verification
            DestroyNamedObjects("ZonaPruebas_FractureBlaster");
            var testZone = new GameObject("ZonaPruebas_FractureBlaster");
            GameObject worldRoot = GameObject.Find("Modulo236_FICCT_World");
            if (worldRoot != null) testZone.transform.SetParent(worldRoot.transform, true);

            SpawnFracturableTestTarget(
                "Assets/FractureTool/Prefabs/Fracturable_Column.prefab",
                "Fracturable_TestColumn",
                testZone.transform,
                RaycastGround(new Vector3(-14.6f, 3f, 35.0f), -0.26f));

            SpawnFracturableTestTarget(
                "Assets/FractureTool/Prefabs/Fracturable_Crate.prefab",
                "Fracturable_TestCrate",
                testZone.transform,
                RaycastGround(new Vector3(-12.4f, 3f, 35.0f), -0.26f));
        }

        private static void SpawnFracturableTestTarget(string prefabPath, string targetName, Transform parent, Vector3 groundPos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[FICCT-FIX] Missing FractureTool prefab at {prefabPath}");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = targetName;
            instance.transform.position = groundPos;
            EnsureUrpLitMaterials(instance, $"Fracturable_{targetName}");

            // Ensure target sits cleanly on ground based on combined bounds
            var cols = instance.GetComponentsInChildren<Collider>(true);
            if (cols.Length > 0)
            {
                Bounds b = cols[0].bounds;
                for (int i = 1; i < cols.Length; i++) b.Encapsulate(cols[i].bounds);
                float deltaY = groundPos.y - b.min.y;
                instance.transform.position += Vector3.up * deltaY;
            }
        }

        private static void EnsureUrpLitMaterials(GameObject go, string prefix)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;

            EnsureFolder("Assets/Generated/Materials");
            int idx = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null || src.shader == null || src.shader.name.Contains("Universal Render Pipeline"))
                        continue;

                    string path = $"Assets/Generated/Materials/{prefix}_{SanitizeFilename(src.name)}_{idx++}.mat";
                    Material urpMat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (urpMat == null)
                    {
                        urpMat = new Material(urpLit);
                        Color baseColor = src.HasProperty("_Color") ? src.color : Color.gray;
                        urpMat.color = baseColor;
                        if (urpMat.HasProperty("_BaseColor")) urpMat.SetColor("_BaseColor", baseColor);
                        if (src.HasProperty("_MainTex") && src.mainTexture != null)
                        {
                            urpMat.mainTexture = src.mainTexture;
                            if (urpMat.HasProperty("_BaseMap")) urpMat.SetTexture("_BaseMap", src.mainTexture);
                        }
                        AssetDatabase.CreateAsset(urpMat, path);
                    }
                    mats[i] = urpMat;
                    dirty = true;
                }
                if (dirty) r.sharedMaterials = mats;
            }
        }

        private static void PersistRendererMaterials(GameObject go, string prefix)
        {
            EnsureFolder("Assets/Generated/Materials");
            int idx = 0;
            var map = new Dictionary<Material, Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || AssetDatabase.Contains(mats[i])) continue;
                    if (!map.TryGetValue(mats[i], out Material assetMat))
                    {
                        string path = $"Assets/Generated/Materials/{prefix}_Mat_{idx++}.mat";
                        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (existing != null)
                        {
                            EditorUtility.CopySerialized(mats[i], existing);
                            assetMat = existing;
                        }
                        else
                        {
                            assetMat = new Material(mats[i]);
                            AssetDatabase.CreateAsset(assetMat, path);
                        }
                        map[mats[i]] = assetMat;
                    }
                    mats[i] = assetMat;
                    dirty = true;
                }
                if (dirty) r.sharedMaterials = mats;
            }
        }

        private static Vector3 RaycastGround(Vector3 probeOrigin, float fallbackY)
        {
            if (Physics.Raycast(probeOrigin, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point;
            return new Vector3(probeOrigin.x, fallbackY, probeOrigin.z);
        }

        private static void DestroyNamedObjects(string objName)
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t != null && t.name == objName)
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
        }

        public static void CaptureVerificationShots()
        {
            Directory.CreateDirectory(ArtifactsDir);

            var playerCam = GameObject.Find("MainCamera");
            if (playerCam != null) playerCam.SetActive(false);
            var playerObj = GameObject.Find("Player_FirstPerson");
            if (playerObj != null) playerObj.SetActive(false);

            var camObj = new GameObject("TempFixInspectCam");
            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 300f;
            cam.fieldOfView = 56f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.55f, 0.74f, 0.92f);
            FicctUrpPipelineSetup.ConfigureCameraForUrp(cam);

            try
            {
                // 1. Flat rectangular concrete roof + rooftop towers (zero tinglado)
                RenderShot(
                    cam,
                    "inspect_flat_roof_v17.png",
                    new Vector3(-26f, 27.5f, -12f),
                    new Vector3(0f, 15.5f, 21f),
                    1280,
                    800);

                // 2. Blue parking bay pickups + FractureTool test props
                RenderShot(
                    cam,
                    "inspect_weapons_bluebay_v17.png",
                    new Vector3(-17.4f, 2.3f, 27.4f),
                    new Vector3(-13.4f, 0.25f, 32.8f),
                    1280,
                    800);

                // 3. Simulated PyroParticles explosion & InteractiveFireHazard + Flamethrower stream
                RenderPyroPreviewShot(cam);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camObj);
                if (playerObj != null) playerObj.SetActive(true);
                if (playerCam != null) playerCam.SetActive(true);
            }

            Debug.Log($"[FICCT-FIX] Saved v17 visual inspection PNGs to {ArtifactsDir}");
        }

        private static void RenderPyroPreviewShot(Camera cam)
        {
            var catalog = PyroEffectsCatalog.LoadDefault();
            if (catalog == null) return;

            var previewRoot = new GameObject("Temp_PyroPreviewRoot");
            try
            {
                if (catalog.fireExplosionPrefab != null)
                {
                    var exp = UnityEngine.Object.Instantiate(catalog.fireExplosionPrefab, new Vector3(-3.5f, 5.0f, 18.0f), Quaternion.identity, previewRoot.transform);
                    exp.transform.localScale = Vector3.one * 2.3f;
                    SimulateParticles(exp, 0.35f);
                }

                if (catalog.smallFiresPrefab != null)
                {
                    var fireGo = UnityEngine.Object.Instantiate(catalog.smallFiresPrefab, new Vector3(-5.0f, 0.4f, 24.0f), Quaternion.identity, previewRoot.transform);
                    fireGo.transform.localScale = Vector3.one * 2.6f;
                    var hazard = fireGo.AddComponent<InteractiveFireHazard>();
                    hazard.InitializeMulti(fireGo.GetComponentsInChildren<ParticleSystem>(true), null, null, null, 1.0f);
                    SimulateParticles(fireGo, 0.9f);
                }

                if (catalog.flamethrowerPrefab != null)
                {
                    var flameGo = UnityEngine.Object.Instantiate(catalog.flamethrowerPrefab, new Vector3(-10.5f, 1.4f, 27.5f), Quaternion.LookRotation(new Vector3(0.75f, 0.08f, -0.55f)), previewRoot.transform);
                    SimulateParticles(flameGo, 0.65f);
                }

                RenderShot(
                    cam,
                    "inspect_pyro_ruins_v17.png",
                    new Vector3(-16.5f, 5.2f, 32.0f),
                    new Vector3(-4.5f, 2.8f, 21.5f),
                    1280,
                    800);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(previewRoot);
            }
        }

        private static void SimulateParticles(GameObject root, float timeSeconds)
        {
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Simulate(timeSeconds, true, true);
            }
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

        private static string SanitizeFilename(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Unnamed";
            string safe = name.Replace('/', '_').Replace('\\', '_').Replace('\n', '_').Replace('\r', '_').Replace(':', '_').Replace('"', '_').Replace('\'', '_').Replace('<', '_').Replace('>', '_').Replace('|', '_').Replace('?', '_').Replace('*', '_');
            foreach (char c in Path.GetInvalidFileNameChars())
                safe = safe.Replace(c, '_');
            return safe;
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
