using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Unity.Cinemachine;
using Ezereal;
using FicctModulo236.Architecture;
using FicctModulo236.Interaction;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Editor utility and CLI batchmode entrypoint that procedurally constructs
    /// the complete Módulo 236 (FICCT - UAGRM) scene, saves it to Assets/Scenes/Modulo236_FICCT.unity,
    /// configures Build Settings, and verifies architectural counts.
    /// </summary>
    public static class FicctSceneGenerator
    {
        public const string ScenePath = "Assets/Scenes/Modulo236_FICCT.unity";

        [MenuItem("FICCT/Rebuild Scene and Build Linux Player _F7")]
        public static void BuildSceneAndLinuxPlayer()
        {
            BuildAndSaveScene();
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/FICCT_Modulo236.x86_64",
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException($"Linux build failed: {report.summary.result}");

            Debug.Log($"[FICCT] Linux build succeeded: Builds/FICCT_Modulo236.x86_64 ({report.summary.totalSize / (1024f * 1024f):0.1f} MB)");
        }

        [MenuItem("FICCT/Generate Modulo 236 Scene")]
        public static void BuildAndSaveScene()
        {
            FicctUrpPipelineSetup.EnsureUrpPipelineConfigured();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLighting();

            var mats = new MaterialLibrary();
            var root = new GameObject("Modulo236_FICCT_World");
            FicctUrpPipelineSetup.EnsureGlobalPostProcessVolume(root.transform);

            var campusPivot = new GameObject("Modulo236_CampusPivot");
            campusPivot.transform.SetParent(root.transform, false);
            campusPivot.transform.position = new Vector3(0f, 0f, 20f);

            var campusContent = new GameObject("Modulo236_CampusContent");
            campusContent.transform.SetParent(campusPivot.transform, false);
            campusContent.transform.localPosition = new Vector3(0f, 0f, -20f);

            new ExteriorBuilder(mats).Build(campusContent.transform);
            new InteriorBuilder(mats).Build(campusContent.transform);
            var siteBuilder = new CampusSiteBuilder(mats);
            siteBuilder.Build(campusContent.transform, root.transform);

            // Rotate Module 236, plaza, parking, and vehicles 180° around (0, 0, 20) while keeping El Curichi fixed.
            campusPivot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            siteBuilder.BuildEnvironment(root.transform);
            SetupCurichiWaterVolume(root.transform);
            SetupCampusFleet(root.transform);
            SetupMapPerimeterBarriers(root.transform);

            SceneGameplayBinder.BindAll(root);

            CreatePlayer(root.transform, mats);
            CreateTopDown2DCamera(root.transform);
            VerifyStructuralCounts(root.transform);
            RestoreFullBuilding3D();
            PersistGeneratedAssets(mats, root.transform);

            EnsureDirectory("Assets/Scenes");
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
                throw new InvalidOperationException($"Failed to save scene at {ScenePath}");

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[FICCT] Scene generated and saved successfully: {ScenePath}");
        }

        public static void SetupMapPerimeterBarriers(Transform root)
        {
            if (root == null) return;
            Transform existing = root.Find("MapPerimeterBarriers");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var holder = new GameObject("MapPerimeterBarriers");
            holder.transform.SetParent(root, false);

            float minX = -175f, maxX = 175f, minZ = -175f, maxZ = 175f, baseY = -10f;
            var terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            if (terrain != null && terrain.terrainData != null)
            {
                Vector3 tp = terrain.transform.position;
                Vector3 ts = terrain.terrainData.size;
                const float inset = 2.5f;
                minX = tp.x + inset;
                maxX = tp.x + ts.x - inset;
                minZ = tp.z + inset;
                maxZ = tp.z + ts.z - inset;
                baseY = tp.y - 10f;
            }

            float centerX = (minX + maxX) * 0.5f;
            float centerZ = (minZ + maxZ) * 0.5f;
            float widthX = Mathf.Max(20f, maxX - minX);
            float widthZ = Mathf.Max(20f, maxZ - minZ);
            const float wallHeight = 80f;
            const float wallThick = 4f;
            float wallY = baseY + wallHeight * 0.5f;

            void CreateWall(string name, Vector3 pos, Vector3 size)
            {
                var w = new GameObject(name);
                w.transform.SetParent(holder.transform, false);
                w.transform.position = pos;
                var box = w.AddComponent<BoxCollider>();
                box.size = size;
                box.isTrigger = false;
            }

            CreateWall("MapBoundary_North", new Vector3(centerX, wallY, maxZ + wallThick * 0.5f), new Vector3(widthX + wallThick * 2f, wallHeight, wallThick));
            CreateWall("MapBoundary_South", new Vector3(centerX, wallY, minZ - wallThick * 0.5f), new Vector3(widthX + wallThick * 2f, wallHeight, wallThick));
            CreateWall("MapBoundary_East", new Vector3(maxX + wallThick * 0.5f, wallY, centerZ), new Vector3(wallThick, wallHeight, widthZ + wallThick * 2f));
            CreateWall("MapBoundary_West", new Vector3(minX - wallThick * 0.5f, wallY, centerZ), new Vector3(wallThick, wallHeight, widthZ + wallThick * 2f));
        }

        private static void SetupLighting()
        {
            var moonObj = new GameObject("DirectionalMoon");
            var moon = moonObj.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.88f, 0.92f, 0.98f);
            moon.intensity = 1.15f;
            moon.shadows = LightShadows.Soft;
            moonObj.transform.eulerAngles = new Vector3(55f, -32f, 0f);

            // Bright ambient sky fill
            var skyFillObj = new GameObject("DirectionalNightFill");
            var skyFill = skyFillObj.AddComponent<Light>();
            skyFill.type = LightType.Directional;
            skyFill.color = new Color(0.70f, 0.78f, 0.90f);
            skyFill.intensity = 0.45f;
            skyFill.shadows = LightShadows.None;
            skyFillObj.transform.eulerAngles = new Vector3(38f, 142f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.46f, 0.52f);
            RenderSettings.ambientIntensity = 1.15f;
            DynamicGI.UpdateEnvironment();
        }

        private static void SetupCurichiWaterVolume(Transform root)
        {
            var curichiWater = root.Find("MappedCampusEnvironment/ElCurichi_Water");
            if (curichiWater == null)
            {
                Debug.LogWarning("[FICCT] ElCurichi_Water not found in MappedCampusEnvironment.");
                return;
            }

            // Disable procedural flat mesh renderer to prevent z-fighting with GPU simulated surface,
            // while preserving BoxCollider and WaterZone for physics drag & splash triggering.
            var mr = curichiWater.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;

            // Center of El Curichi lagoon from its bounding collider or layout
            var col = curichiWater.GetComponent<BoxCollider>();
            Vector3 center = col != null ? col.center : new Vector3(-157.17f, -0.22f, 133.30f);

            const string prefabPath = "Assets/WebGpuWater/Waters/WaterVolumePrefab/WaterVolume.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                // Auto-create prefab if missing
                var builderType = typeof(AbstractOcclusion.WebGpuWater.WaterVolume).Assembly.GetType("AbstractOcclusion.WebGpuWater.Editor.WaterSceneBuilder")
                                  ?? Type.GetType("AbstractOcclusion.WebGpuWater.Editor.WaterSceneBuilder, AbstractOcclusion.WebGpuWater.Editor");
                if (builderType == null)
                {
                    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (asm.FullName.Contains("WebGpuWater.Editor"))
                        {
                            builderType = asm.GetType("AbstractOcclusion.WebGpuWater.Editor.WaterSceneBuilder");
                            break;
                        }
                    }
                }
                var method = builderType?.GetMethod("CreateWaterVolumePrefab", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                method?.Invoke(null, null);
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }

            if (prefab == null)
            {
                Debug.LogError("[FICCT] Could not load or generate WaterVolume prefab at " + prefabPath);
                return;
            }

            var waterVolumeObj = PrefabUtility.InstantiatePrefab(prefab) as GameObject ?? UnityEngine.Object.Instantiate(prefab);
            waterVolumeObj.name = "ElCurichi_WaterVolume";
            waterVolumeObj.transform.SetParent(root, false);
            waterVolumeObj.transform.position = new Vector3(center.x, -0.22f, center.z);
            waterVolumeObj.transform.rotation = Quaternion.identity;

            var wv = waterVolumeObj.GetComponent<AbstractOcclusion.WebGpuWater.WaterVolume>();
            if (wv != null)
            {
                var preset = AssetDatabase.LoadAssetAtPath<AbstractOcclusion.WebGpuWater.WaterLookPreset>(
                    "Packages/com.abstractocclusion.webgpuwater/Presets/Coastal - Tropical Lagoon.asset");
                if (preset != null)
                {
                    wv.ApplyLookPreset(preset);
                }

                var so = new SerializedObject(wv);

                // Constrain volume extent cleanly within the embankment perimeter
                var extentProp = so.FindProperty("volumeExtent");
                if (extentProp != null) extentProp.vector3Value = new Vector3(42f, 2.5f, 36f);

                // Disable expensive real-time planar reflections (extra camera pass that stalls Intel iGPU)
                var planarProp = so.FindProperty("reflectionSettings.usePlanarReflection");
                if (planarProp != null) planarProp.boolValue = false;

                var ssrProp = so.FindProperty("reflectionSettings.useScreenSpaceReflection");
                if (ssrProp != null) ssrProp.boolValue = true;

                var sunlightProp = so.FindProperty("reflectionSettings.reflectSunlight");
                if (sunlightProp != null) sunlightProp.boolValue = true;

                var sunIntProp = so.FindProperty("reflectionSettings.sunReflectionIntensity");
                if (sunIntProp != null) sunIntProp.floatValue = 1.0f;

                // Keep calm inland lagoon bounds while animating gentle wind waves
                var openWaterProp = so.FindProperty("ocean.openWater");
                if (openWaterProp != null) openWaterProp.boolValue = false;

                var windWavesProp = so.FindProperty("windWaveSettings.windWaves");
                if (windWavesProp != null) windWavesProp.boolValue = true;
                var windSpeedProp = so.FindProperty("windWaveSettings.windSpeed");
                if (windSpeedProp != null) windSpeedProp.floatValue = 2.6f;
                var waveHProp = so.FindProperty("windWaveSettings.waveHeightMeters");
                if (waveHProp != null) waveHProp.floatValue = 0.08f;
                var waveAnimProp = so.FindProperty("windWaveSettings.waveAnimationSpeed");
                if (waveAnimProp != null) waveAnimProp.floatValue = 1.0f;
                var waveNormProp = so.FindProperty("windWaveSettings.waveNormalStrength");
                if (waveNormProp != null) waveNormProp.floatValue = 0.85f;

                // Use native disc surface so water matches the oval lagoon without rectangular corners
                var discProp = so.FindProperty("discSurface");
                if (discProp != null) discProp.boolValue = true;

                // Disable fullscreen 3D fog box so no rectangular dark-teal volume tints the grass/path outside the lagoon
                var fullFogProp = so.FindProperty("waterFogSettings.fullscreenVolumeFog");
                if (fullFogProp != null) fullFogProp.boolValue = false;
                var waterFogProp = so.FindProperty("waterFogSettings.waterFog");
                if (waterFogProp != null) waterFogProp.boolValue = false;

                // Soften caustic fade to eliminate red/pink fringe artifacts at water borders
                var causticFadeProp = so.FindProperty("depthAttenuation.causticDepthFade");
                if (causticFadeProp != null) causticFadeProp.floatValue = 0.85f;

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Also assign a disc mesh to Water (above) and Water (under) for Edit Mode & non-swapped tiers
            const string discMeshPath = "Assets/WebGpuWater/Waters/CurichiOvalWaterDisc.asset";
            var discMesh = AssetDatabase.LoadAssetAtPath<Mesh>(discMeshPath);
            if (discMesh == null)
            {
                var mbType = typeof(AbstractOcclusion.WebGpuWater.WaterVolume).Assembly.GetType("AbstractOcclusion.WebGpuWater.WaterMeshBuilder");
                var buildDisc = mbType?.GetMethod("BuildDisc", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (buildDisc != null)
                {
                    discMesh = buildDisc.Invoke(null, new object[] { 128, 128 }) as Mesh;
                    if (discMesh != null)
                    {
                        discMesh.name = "CurichiOvalWaterDisc";
                        AssetDatabase.CreateAsset(discMesh, discMeshPath);
                        AssetDatabase.SaveAssets();
                    }
                }
            }
            if (discMesh != null)
            {
                foreach (var childName in new[] { "Water (above)", "Water (under)" })
                {
                    var child = waterVolumeObj.transform.Find(childName);
                    var mf = child != null ? child.GetComponent<MeshFilter>() : null;
                    if (mf != null) mf.sharedMesh = discMesh;
                }
            }

            Debug.Log($"[FICCT] WebGpuWater interactive volume integrated at {waterVolumeObj.transform.position} with oval disc surface and extent (42, 2.5, 36).");
        }

        [MenuItem("FICCT/Vehicles/Deploy Electric Fleet to Parking")]
        public static void DeployCampusFleetMenu()
        {
            var world = GameObject.Find("Modulo236_FICCT_World");
            if (world == null)
            {
                Debug.LogError("[FICCT] Modulo236_FICCT_World not found in active scene.");
                return;
            }
            SetupCampusFleet(world.transform);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        public static void SetupCampusFleet(Transform root)
        {
            const string prefabPath = "Assets/Ezereal Assets/Ezereal Car Controller/Prefabs/Electric Truck - Ready To Drive.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[FICCT] Ezereal Electric Truck prefab not found at {prefabPath}");
                return;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");

            (string name, Vector3 pos, Color color, string colorName)[] slots = new[]
            {
                ("Campus_ElectricTruck_White", new Vector3(-13.60f, 0.25f, 26.50f), new Color(0.92f, 0.92f, 0.92f, 1f), "Blanco Glaciar"),
                ("Campus_ElectricTruck_Navy", new Vector3(-13.60f, 0.25f, 22.50f), new Color(0.08f, 0.18f, 0.38f, 1f), "Azul Marino"),
                ("Campus_ElectricTruck_Crimson", new Vector3(-13.60f, 0.25f, 18.50f), new Color(0.65f, 0.08f, 0.12f, 1f), "Rojo Carmesí"),
                ("Campus_ElectricTruck_Charcoal", new Vector3(-13.60f, 0.25f, 14.50f), new Color(0.20f, 0.21f, 0.23f, 1f), "Gris Grafito"),
                ("Campus_ElectricTruck_Silver", new Vector3(-13.60f, 0.25f, 10.20f), new Color(0.70f, 0.72f, 0.75f, 1f), "Plata Satinado"),
                ("Campus_ElectricTruck_Olive", new Vector3(-13.60f, 0.25f, 6.00f), new Color(0.18f, 0.32f, 0.20f, 1f), "Verde Oliva"),
                ("Campus_ElectricTruck_Black", new Vector3(-13.60f, 0.25f, 1.50f), new Color(0.05f, 0.05f, 0.06f, 1f), "Negro Obsidiana"),
                ("Campus_ElectricTruck", new Vector3(-13.60f, 0.25f, -3.00f), Color.white, "Blanco Perla")
            };

            foreach (var slot in slots)
            {
                var existing = root.Find(slot.name);
                GameObject truckObj;
                if (existing != null)
                {
                    truckObj = existing.gameObject;
                }
                else
                {
                    truckObj = PrefabUtility.InstantiatePrefab(prefab) as GameObject ?? UnityEngine.Object.Instantiate(prefab);
                    truckObj.name = slot.name;
                    truckObj.transform.SetParent(root, false);
                }

                truckObj.transform.position = slot.pos;
                truckObj.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

                // 1. Remove duplicate camera and audio listener to preserve single authoritative scene camera
                var dupCamTr = truckObj.transform.Find("Cameras/Main Camera");
                if (dupCamTr != null)
                {
                    UnityEngine.Object.DestroyImmediate(dupCamTr.gameObject);
                }

                // 2. Remove demo reload / cursor scripts to prevent hijacking scene lifecycle
                var restartScript = truckObj.GetComponentInChildren(typeof(Ezereal.Restart));
                if (restartScript != null)
                {
                    UnityEngine.Object.DestroyImmediate(restartScript);
                }

                var hideCursorScript = truckObj.GetComponentInChildren(typeof(Ezereal.HideCursor));
                if (hideCursorScript != null)
                {
                    UnityEngine.Object.DestroyImmediate(hideCursorScript);
                }

                // 3. Add and configure the architectural boarding/driving adapter
                var driveable = truckObj.GetComponent<EzerealDriveableVehicle>();
                if (driveable == null)
                {
                    driveable = truckObj.AddComponent<EzerealDriveableVehicle>();
                }

                // 4. Ensure Cinemachine vehicle cameras track and look at the physical truck body
                var targetTr = truckObj.transform.Find("Electric Truck");
                var camsTr = truckObj.transform.Find("Cameras");
                if (camsTr != null && targetTr != null)
                {
                    foreach (Transform camTr in camsTr)
                    {
                        var vcam = camTr.GetComponent<CinemachineCamera>();
                        if (vcam != null)
                        {
                            vcam.Target.TrackingTarget = targetTr;
                            vcam.Target.LookAtTarget = targetTr;
                            vcam.Priority.Enabled = true;
                            vcam.Priority.Value = (camTr.name == "Close Free Camera") ? 50 : 0;
                        }
                    }
                }

                var camCtrl = truckObj.GetComponentInChildren<EzerealCameraController>(true);
                if (camCtrl != null)
                {
                    camCtrl.ResolveCameras();
                    camCtrl.SetCameraView(CameraViews.close);
                }

                // 5. Update vehicle dashboard HUD controls text with clear, localized instructions
                var controlsTmp = truckObj.transform.Find("Overlay Canvas/Background/Controls (TMP)")?.GetComponent<TMP_Text>();
                if (controlsTmp != null)
                {
                    controlsTmp.text = "<b>CONTROLES DE CONDUCCIÓN</b>\n\n" +
                                       "<b>W</b> - Acelerar (D)\n" +
                                       "<b>S</b> - Frenar / Retroceso (R)\n" +
                                       "<b>A / D</b> - Girar dirección\n" +
                                       "<b>Espacio</b> - Freno de mano\n" +
                                       "<b>V</b> - Cambiar cámara (5 vistas)\n" +
                                       "<b>L</b> - Luces (Bajas / Mantener Altas)\n" +
                                       "<b>H</b> - Luces de emergencia\n" +
                                       "<b>Q</b> - Señalizador de giro\n" +
                                       "<b>F</b> - Salir del vehículo";
                }

                // 6. Create or load the vehicle paint material and apply to body panels
                string safeName = slot.name.Replace("Campus_ElectricTruck_", "").Replace("Campus_ElectricTruck", "DefaultWhite");
                string matPath = $"Assets/Art/Materials/Vehicles/Mat_TruckPaint_{safeName}.mat";
                Material paintMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (paintMat == null)
                {
                    paintMat = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Lit"));
                    paintMat.name = $"Mat_TruckPaint_{safeName}";
                    paintMat.color = slot.color;
                    paintMat.SetFloat("_Metallic", 0.85f);
                    paintMat.SetFloat("_Smoothness", 0.80f);
                    AssetDatabase.CreateAsset(paintMat, matPath);
                }
                else
                {
                    paintMat.color = slot.color;
                    paintMat.SetFloat("_Metallic", 0.85f);
                    paintMat.SetFloat("_Smoothness", 0.80f);
                    EditorUtility.SetDirty(paintMat);
                }

                ApplyPaintMaterialToTruck(truckObj, paintMat);

                driveable.ResolveReferences();
                driveable.SetUnoccupiedState();
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[FICCT] Ezereal Electric Truck fleet (8 vehicles) deployed into ParkingLotEast.");
        }

        private static void ApplyPaintMaterialToTruck(GameObject truckObj, Material paintMat)
        {
            if (truckObj == null || paintMat == null) return;
            var renderers = truckObj.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null &&
                        (mats[i].name.Contains("Main Color") || mats[i].name.Contains("Door") || mats[i].name.Contains("Hood") || mats[i].name.StartsWith("Mat_TruckPaint")) &&
                        !mats[i].name.Contains("Hinge") && !mats[i].name.Contains("Handle"))
                    {
                        mats[i] = paintMat;
                        changed = true;
                    }
                }
                if (changed)
                {
                    r.sharedMaterials = mats;
                    EditorUtility.SetDirty(r);
                }
            }
        }

        private static void CreatePlayer(Transform parent, MaterialLibrary mats)
        {
            var player = new GameObject("Player_FirstPerson");
            player.tag = "Player";
            player.transform.SetParent(parent, false);
            player.transform.position = new Vector3(0f, 0.2f, 52.0f);
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            player.AddComponent<AbstractOcclusion.WebGpuWater.WaterInteractable>();

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.30f;
            cc.center = new Vector3(0f, 0.875f, 0f);
            cc.stepOffset = 0.35f;

            // Load and instantiate StarterAssets PlayerArmature
            var armaturePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/PlayerArmature.prefab");
            GameObject bodyRoot = null;
            Transform lArm = null;
            Transform rArm = null;
            Transform lLeg = null;
            Transform rLeg = null;

            if (armaturePrefab != null)
            {
                bodyRoot = PrefabUtility.InstantiatePrefab(armaturePrefab) as GameObject;
                bodyRoot.name = "CharacterBody";
                bodyRoot.transform.SetParent(player.transform, false);
                bodyRoot.transform.localPosition = Vector3.zero;
                bodyRoot.transform.localRotation = Quaternion.identity;
                PrefabUtility.UnpackPrefabInstance(bodyRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                // Strip inner duplicate controllers so the root player facade coordinates physics & inputs
                var innerTpc = bodyRoot.GetComponent<StarterAssets.ThirdPersonController>();
                if (innerTpc != null) UnityEngine.Object.DestroyImmediate(innerTpc);
                var innerPi = bodyRoot.GetComponent<UnityEngine.InputSystem.PlayerInput>();
                if (innerPi != null) UnityEngine.Object.DestroyImmediate(innerPi);
                var innerPush = bodyRoot.GetComponent<StarterAssets.BasicRigidBodyPush>();
                if (innerPush != null) UnityEngine.Object.DestroyImmediate(innerPush);
                var innerSai = bodyRoot.GetComponent<StarterAssets.StarterAssetsInputs>();
                if (innerSai != null) UnityEngine.Object.DestroyImmediate(innerSai);
                var innerCc = bodyRoot.GetComponent<CharacterController>();
                if (innerCc != null) UnityEngine.Object.DestroyImmediate(innerCc);

                var skel = bodyRoot.transform.Find("Skeleton");
                if (skel != null)
                {
                    lArm = FindDeepChild(skel, "Left_UpperArm");
                    rArm = FindDeepChild(skel, "Right_UpperArm");
                    lLeg = FindDeepChild(skel, "Left_UpperLeg");
                    rLeg = FindDeepChild(skel, "Right_UpperLeg");
                }
            }
            else
            {
                // Fallback procedural rig
                bodyRoot = new GameObject("CharacterBody");
                bodyRoot.transform.SetParent(player.transform, false);

                var torso = MeshHelper.CreateBox("Torso", bodyRoot.transform,
                    new Vector3(0f, 1.10f, 0f), new Vector3(0.42f, 0.56f, 0.24f), mats.RoyalBlue, false);
                _ = torso;
                MeshHelper.CreateBox("Backpack", bodyRoot.transform,
                    new Vector3(0f, 1.12f, -0.17f), new Vector3(0.32f, 0.40f, 0.14f), mats.CharcoalGray, false);
                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name = "Head";
                head.transform.SetParent(bodyRoot.transform, false);
                head.transform.localPosition = new Vector3(0f, 1.56f, 0f);
                head.transform.localScale = new Vector3(0.28f, 0.30f, 0.28f);
                UnityEngine.Object.DestroyImmediate(head.GetComponent<Collider>());
                head.GetComponent<MeshRenderer>().sharedMaterial = mats.DeskWhite;

                var lArmPivot = MeshHelper.CreateGroup("LeftArmPivot", bodyRoot.transform, new Vector3(-0.27f, 1.32f, 0f));
                MeshHelper.CreateBox("LeftArm", lArmPivot.transform, new Vector3(0f, -0.24f, 0f), new Vector3(0.12f, 0.52f, 0.12f), mats.RoyalBlue, false);
                lArm = lArmPivot.transform;

                var rArmPivot = MeshHelper.CreateGroup("RightArmPivot", bodyRoot.transform, new Vector3(0.27f, 1.32f, 0f));
                MeshHelper.CreateBox("RightArm", rArmPivot.transform, new Vector3(0f, -0.24f, 0f), new Vector3(0.12f, 0.52f, 0.12f), mats.RoyalBlue, false);
                rArm = rArmPivot.transform;

                var lLegPivot = MeshHelper.CreateGroup("LeftLegPivot", bodyRoot.transform, new Vector3(-0.11f, 0.80f, 0f));
                MeshHelper.CreateBox("LeftLeg", lLegPivot.transform, new Vector3(0f, -0.38f, 0f), new Vector3(0.15f, 0.76f, 0.16f), mats.CharcoalGray, false);
                lLeg = lLegPivot.transform;

                var rLegPivot = MeshHelper.CreateGroup("RightLegPivot", bodyRoot.transform, new Vector3(0.11f, 0.80f, 0f));
                MeshHelper.CreateBox("RightLeg", rLegPivot.transform, new Vector3(0f, -0.38f, 0f), new Vector3(0.15f, 0.76f, 0.16f), mats.CharcoalGray, false);
                rLeg = rLegPivot.transform;
            }

            var camObj = new GameObject("MainCamera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(player.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 250f;
            cam.fieldOfView = 65f;
            camObj.AddComponent<AudioListener>();
            var brain = camObj.AddComponent<Unity.Cinemachine.CinemachineBrain>();
            brain.DefaultBlend = new Unity.Cinemachine.CinemachineBlendDefinition(Unity.Cinemachine.CinemachineBlendDefinition.Styles.Cut, 0f);
            FicctUrpPipelineSetup.ConfigureCameraForUrp(cam);

            var flashObj = new GameObject("Flashlight");
            flashObj.transform.SetParent(camObj.transform, false);
            var spot = flashObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 30f;
            spot.spotAngle = 48f;
            spot.innerSpotAngle = 26f;
            spot.color = new Color(1.0f, 0.95f, 0.86f);
            spot.intensity = 2.8f;
            spot.shadows = LightShadows.Soft;
            spot.enabled = true;

            var fpc = player.AddComponent<FirstPersonController>();
            player.AddComponent<TextureThemeSwitcher>();

            // Configure StarterAssets audio clips in PlayerLocomotion
            var loco = player.GetComponent<PlayerLocomotion>();
            if (loco != null)
            {
                var footstepList = new System.Collections.Generic.List<AudioClip>();
                for (int i = 1; i <= 10; i++)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Starter Assets/Runtime/ThirdPersonController/Character/Sfx/Player_Footstep_{i:D2}.wav");
                    if (clip != null) footstepList.Add(clip);
                }
                loco.FootstepClips = footstepList.ToArray();
                loco.LandingClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Starter Assets/Runtime/ThirdPersonController/Character/Sfx/Player_Land.wav");
            }

            fpc.BindCharacterRig(bodyRoot, lArm, rArm, lLeg, rLeg);
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent == null) return null;
            if (parent.name == name) return parent;
            foreach (Transform child in parent)
            {
                var found = FindDeepChild(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static void VerifyStructuralCounts(Transform root)
        {
            int elevators = root.GetComponentsInChildren<ElevatorController>(true).Length;
            int doors = root.GetComponentsInChildren<DoorController>(true).Length;

            int classroomsF1To3 = 0;
            int classroom42 = 0;
            int labsF4 = 0;
            int bathroomsF1To3 = 0;
            int bathroomsF4 = 0;

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Room_236-1") || t.name.StartsWith("Room_236-2") || t.name.StartsWith("Room_236-3"))
                    classroomsF1To3++;
                else if (t.name == "Room_236-42")
                    classroom42++;
                else if (t.name.StartsWith("Room_LAB-4"))
                    labsF4++;
                else if (t.name.StartsWith("Bathroom_") && (t.name.EndsWith("_F1") || t.name.EndsWith("_F2") || t.name.EndsWith("_F3")))
                    bathroomsF1To3++;
                else if (t.name.StartsWith("Bathroom_") && t.name.EndsWith("_F4"))
                    bathroomsF4++;
            }

            if (elevators != 2) throw new InvalidOperationException($"Expected 2 elevators, got {elevators}");
            if (classroomsF1To3 != 18) throw new InvalidOperationException($"Expected 18 classrooms across floors 1-3, got {classroomsF1To3}");
            if (classroom42 != 1) throw new InvalidOperationException($"Expected Aula 236-42 on floor 4, got {classroom42}");
            if (labsF4 != 5) throw new InvalidOperationException($"Expected 5 computer labs on floor 4, got {labsF4}");
            if (bathroomsF1To3 != 6) throw new InvalidOperationException($"Expected 6 bathrooms across floors 1-3, got {bathroomsF1To3}");
            if (bathroomsF4 != 1) throw new InvalidOperationException($"Expected 1 bathroom on floor 4, got {bathroomsF4}");

            Debug.Log($"[FICCT] Verified: {elevators} elevators, {classroomsF1To3} classrooms (F1-F3), {labsF4} computer labs (F4 x 40 PCs), {bathroomsF1To3} bathrooms (F1-F3), {bathroomsF4} bathroom (F4), {doors} interactive doors.");
        }

        private static string SanitizeFilename(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Unnamed";
            string safe = name.Replace('/', '_').Replace('\\', '_').Replace('\n', '_').Replace('\r', '_').Replace(':', '_').Replace('"', '_').Replace('\'', '_').Replace('<', '_').Replace('>', '_').Replace('|', '_').Replace('?', '_').Replace('*', '_');
            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
            {
                safe = safe.Replace(c, '_');
            }
            return safe;
        }

        private static void PersistGeneratedAssets(MaterialLibrary mats, Transform root)
        {
            EnsureDirectory("Assets/Generated/Textures");
            EnsureDirectory("Assets/Generated/Materials");
            EnsureDirectory("Assets/Generated/Meshes");

            var texMap = new System.Collections.Generic.Dictionary<Texture2D, Texture2D>();
            foreach (var kvp in mats.Textures.CachedTextures)
            {
                string safeKey = SanitizeFilename(kvp.Key);
                string texPath = $"Assets/Generated/Textures/{safeKey}.asset";
                Texture2D existingTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (existingTex == null)
                {
                    AssetDatabase.CreateAsset(kvp.Value, texPath);
                    texMap[kvp.Value] = kvp.Value;
                }
                else
                {
                    EditorUtility.CopySerialized(kvp.Value, existingTex);
                    texMap[kvp.Value] = existingTex;
                }
            }

            foreach (var kvp in mats.CachedMaterials)
            {
                if (kvp.Value.mainTexture is Texture2D t && texMap.TryGetValue(t, out Texture2D savedTex))
                {
                    kvp.Value.mainTexture = savedTex;
                    if (kvp.Value.HasProperty("_BaseMap"))
                        kvp.Value.SetTexture("_BaseMap", savedTex);
                }

                string safeKey = SanitizeFilename(kvp.Key);
                string matPath = $"Assets/Generated/Materials/{safeKey}.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(matPath) == null)
                    AssetDatabase.CreateAsset(kvp.Value, matPath);
                else
                {
                    Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    EditorUtility.CopySerialized(kvp.Value, existing);
                    foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.sharedMaterial == kvp.Value)
                            mr.sharedMaterial = existing;
                    }
                }
            }

            int meshIdx = 0;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = mf.sharedMesh;
                if (mesh == null || AssetDatabase.Contains(mesh)) continue;
                string safeName = string.IsNullOrEmpty(mesh.name) ? $"Mesh_{meshIdx}" : mesh.name.Replace("/", "_");
                string meshPath = $"Assets/Generated/Meshes/{safeName}_{meshIdx++}.asset";
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
        }

        private static void CreateTopDown2DCamera(Transform parent)
        {
            var camObj = new GameObject("Camara_TopDown_2D_PB");
            camObj.transform.SetParent(parent, false);
            camObj.transform.position = new Vector3(0f, 25f, 24.5f);
            camObj.transform.eulerAngles = new Vector3(90f, 0f, 0f);

            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 27f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.depth = -2;
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        [MenuItem("FICCT/Planta Baja/Aislar Vista 2D PB")]
        public static void IsolatePlantaBaja2D()
        {
            IsolateFloor2D(0);
        }

        [MenuItem("FICCT/Pisos Superiores/Aislar Piso 1 (2D)")]
        public static void IsolatePiso1_2D() => IsolateFloor2D(1);

        [MenuItem("FICCT/Pisos Superiores/Aislar Piso 2 (2D)")]
        public static void IsolatePiso2_2D() => IsolateFloor2D(2);

        [MenuItem("FICCT/Pisos Superiores/Aislar Piso 3 (2D)")]
        public static void IsolatePiso3_2D() => IsolateFloor2D(3);

        [MenuItem("FICCT/Pisos Superiores/Aislar Piso 4 (2D)")]
        public static void IsolatePiso4_2D() => IsolateFloor2D(4);

        private static Transform FindInCampus(string name)
        {
            var content = GameObject.Find("Modulo236_CampusContent");
            if (content != null)
            {
                var trs = content.GetComponentsInChildren<Transform>(true);
                foreach (var t in trs)
                {
                    if (t.name == name) return t;
                }
            }
            return null;
        }

        public static void IsolateFloor2D(int floor)
        {
            var exterior = FindInCampus("ExteriorShell")?.gameObject;
            if (exterior != null) exterior.SetActive(false);

            var floor0 = FindInCampus("Floor_0")?.gameObject;
            if (floor0 != null) floor0.SetActive(floor == 0);

            var upperFloors = FindInCampus("UpperFloors")?.gameObject;
            if (upperFloors != null)
            {
                upperFloors.SetActive(floor > 0);
                for (int f = 1; f < BuildingSpec.FloorCount; f++)
                {
                    var flObj = upperFloors.transform.Find($"Floor_{f}");
                    if (flObj != null) flObj.gameObject.SetActive(f == floor);
                }
            }

            var upperSlabs = FindInCampus("UpperFloorSlabs")?.gameObject;
            if (upperSlabs != null)
            {
                upperSlabs.SetActive(floor > 0);
                for (int f = 1; f < BuildingSpec.FloorCount; f++)
                {
                    var slabAbove = upperSlabs.transform.Find($"Slab_F{f}");
                    if (slabAbove != null) slabAbove.gameObject.SetActive(f < floor);

                    var ceilAbove = upperSlabs.transform.Find($"Ceiling_F{f - 1}");
                    if (ceilAbove != null) ceilAbove.gameObject.SetActive(f - 1 < floor);

                    var balc = upperSlabs.transform.Find(f == 1 ? "Slab_F1_Balcony" : $"Slab_F{f}_FrontBay");
                    if (balc != null) balc.gameObject.SetActive(f <= floor);
                }

                var topCeil = upperSlabs.transform.Find("Slab_Ceiling_F4");
                if (topCeil != null) topCeil.gameObject.SetActive(false);
            }

            float targetY = BuildingSpec.FloorY(floor);
            var sceneView = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            if (sceneView != null)
            {
                sceneView.orthographic = true;
                sceneView.in2DMode = false;
                sceneView.LookAt(new Vector3(0f, targetY, 24.5f), Quaternion.Euler(90f, 0f, 0f), 32f);
                sceneView.Repaint();
                sceneView.Focus();
            }
            Debug.Log($"[FICCT] Piso {floor} aislado en vista 2D superior para edición arquitectónica.");
        }

        [MenuItem("FICCT/Planta Baja/Restaurar Vista 3D Completa")]
        public static void RestoreFullBuilding3D()
        {
            var content = GameObject.Find("Modulo236_CampusContent");
            if (content != null)
            {
                foreach (var t in content.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "ExteriorShell" || t.name == "Floor_0" || t.name == "UpperFloors" || t.name == "UpperFloorSlabs" || t.name.StartsWith("Floor_") || t.name.StartsWith("Slab_") || t.name.StartsWith("Ceiling_"))
                    {
                        t.gameObject.SetActive(true);
                    }
                }
            }

            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.orthographic = false;
                SceneView.lastActiveSceneView.LookAt(new Vector3(0f, 10f, 0f), Quaternion.Euler(25f, -35f, 0f), 45f);
                SceneView.lastActiveSceneView.Repaint();
            }
            Debug.Log("[FICCT] Edificio completo restaurado.");
        }

        private static void EnsureDirectory(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string[] parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}

