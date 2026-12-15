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
    /// Configures the Floor 1 Dean's Office behind the balcony, replaces human NPC skins with the
    /// player's primary PlayerArmature (varying only material colors), populates 12 calm NPCs across
    /// Floors 1-4 + the Dean in his office, wires the FireDrillManager / DeanRubbleObstacle / Alarm,
    /// re-bakes multi-floor NavMesh, saves Modulo236_FICCT.unity, and captures v20 inspection PNGs.
    /// </summary>
    public static class FicctFireDrillSetup
    {
        private const string ArtifactsDir = "/home/chayomi/.gemini/antigravity-cli/brain/5f64c508-0317-4f03-ba34-7cb99ef97d53";
        private const string PlayerArmaturePath = "Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/PlayerArmature.prefab";

        [MenuItem("FICCT/Configurar Oficina Decano, NPCs Skin Principal y Simulacro")]
        public static void ApplyAll()
        {
            var scene = EditorSceneManager.OpenScene(FicctSceneGenerator.ScenePath, OpenSceneMode.Single);

            GameObject campusContent = GameObject.Find("Modulo236_CampusContent");
            if (campusContent == null)
                throw new InvalidOperationException("Modulo236_CampusContent not found in Modulo236_FICCT.unity");

            GameObject worldRoot = GameObject.Find("Modulo236_FICCT_World") ?? campusContent.transform.root.gameObject;

            // 1. Convert Floor 1 Room_236-101 (right behind the balcony/lobby) into the Dean's Office
            Transform deanOfficeTransform = RebuildDeanOfficeInFloor1(campusContent.transform);

            // 2. Replace existing human NPC visuals with PlayerArmature skin + create 12 indoor NPCs across Floors 1-4
            GameObject armaturePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerArmaturePath);
            if (armaturePrefab == null)
                throw new InvalidOperationException($"PlayerArmature prefab not found at {PlayerArmaturePath}");

            UpgradeExistingCampusHumanSkins(armaturePrefab);
            HumanNpcController deanNpc = PopulateBuildingNpcs(worldRoot.transform, campusContent.transform, armaturePrefab);

            // 3. Create Dean rubble pile, SafeEvacuationZone, Alarm station, and FireDrillManager
            GameObject deanRubble = CreateDeanRubblePile(worldRoot.transform, deanNpc);
            Transform safeZone = CreateSafeEvacuationZone(worldRoot.transform, campusContent.transform);
            CreateFireDrillAlarmStation(worldRoot.transform);
            FireDrillManager drillMgr = EnsureFireDrillManager(worldRoot.transform, safeZone, deanRubble, deanNpc);

            // 4. Ensure all building levels are active and re-bake multi-floor NavMesh (connecting staircases & doorways)
            FicctSceneGenerator.RestoreFullBuilding3D();
            var navSetup = UnityEngine.Object.FindFirstObjectByType<CampusNavMeshSetup>(FindObjectsInactive.Include);
            if (navSetup != null)
            {
                navSetup.EnsureAndBake();
                Debug.Log("[FICCT-DRILL] Multi-floor NavMesh re-baked cleanly.");
            }

            bool saved = EditorSceneManager.SaveScene(scene, FicctSceneGenerator.ScenePath);
            if (!saved)
                throw new InvalidOperationException($"Failed to save scene at {FicctSceneGenerator.ScenePath}");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FICCT-DRILL] Dean's Office, 12 PlayerArmature indoor NPCs, and FireDrillManager saved cleanly.");

            CaptureVerificationShots(campusContent.transform, deanOfficeTransform, deanNpc, deanRubble, drillMgr);
        }

        private static Transform RebuildDeanOfficeInFloor1(Transform campusContent)
        {
            string deanCode = BuildingSpec.GetRoomCode(1, true, 0);
            string roomName = $"Room_{deanCode}";
            Transform room101 = FindDeepChild(campusContent, roomName);
            if (room101 == null)
                throw new InvalidOperationException($"{roomName} not found inside Floor_1");

            // Strip old classroom interior & any prior dean office interior while keeping walls & interactive door intact
            for (int i = room101.childCount - 1; i >= 0; i--)
            {
                Transform child = room101.GetChild(i);
                string n = child.name;
                if (n.Contains("Classroom") || n.Contains("Decanato") || n.Contains("DeanOfficeCorridorSign") ||
                    n.Contains("Desk") || n.Contains("Chair") || n.Contains("Whiteboard") || n.Contains("Podium"))
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }

            float fy = BuildingSpec.FloorY(1);
            float clearH = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;
            float innerMinX = -BuildingSpec.OuterWindowPlaneX + 0.25f;
            float innerMaxX = -BuildingSpec.CorridorHalfWidth - 0.25f;
            float zStart = BuildingSpec.RoomBoundsZ[0];
            float zEnd = BuildingSpec.RoomBoundsZ[1];

            var mats = new MaterialLibrary();
            var roomBuilder = new RoomInteriorBuilder(mats);
            roomBuilder.BuildDeanOfficeInterior(room101, fy, innerMinX, innerMaxX, zStart, zEnd);

            float wallX = -BuildingSpec.CorridorHalfWidth;
            float doorCenterZ = zStart + 1.65f;
            MeshHelper.CreateTextSign("DeanOfficeCorridorSign", room101,
                new Vector3(wallX + 0.115f, fy + 2.38f, doorCenterZ),
                new Vector3(0f, -90f, 0f),
                $"DECANATO ({deanCode})", mats, new Color(0.55f, 0.10f, 0.12f), Color.white, 1.35f, 0.28f);

            PersistGeneratedMaterialsForRoot(mats, room101, "DeanOffice");
            return room101;
        }

        private static void UpgradeExistingCampusHumanSkins(GameObject armaturePrefab)
        {
            Color[] palette =
            {
                new Color(0.22f, 0.45f, 0.85f),
                new Color(0.16f, 0.62f, 0.42f),
                new Color(0.85f, 0.42f, 0.15f),
                new Color(0.55f, 0.30f, 0.80f),
                new Color(0.88f, 0.90f, 0.94f)
            };

            int idx = 0;
            foreach (var npc in UnityEngine.Object.FindObjectsByType<HumanNpcController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (npc == null) continue;
                if (npc.transform.parent != null && npc.transform.parent.name == "NPCs_Edificio_Simulacro")
                    continue;

                Color primary = npc.Config != null ? npc.Config.accentColor : palette[idx % palette.Length];
                Color secondary = new Color(0.16f, 0.18f, 0.22f);
                AttachPlayerArmatureSkin(npc.gameObject, armaturePrefab, primary, secondary, $"CampusNpc_{idx++}");
            }
        }

        private static HumanNpcController PopulateBuildingNpcs(Transform worldRoot, Transform campusContent, GameObject armaturePrefab)
        {
            DestroyNamedObjects("NPCs_Edificio_Simulacro");
            var group = new GameObject("NPCs_Edificio_Simulacro");
            group.transform.SetParent(worldRoot, true);

            // Helper converting Modulo236 local coordinates (X, floorY, Z) to world coordinates
            Vector3 ToWorld(float lx, int floor, float lz) =>
                campusContent.TransformPoint(new Vector3(lx, BuildingSpec.FloorY(floor) + 0.04f, lz));

            // 1. THE DEAN inside his Floor 1 Executive Office (Room_236-101, behind balcony/lobby)
            var deanConfig = new NpcConfig
            {
                displayName = "Decano de la FICCT",
                role = NpcRole.Dean,
                defaultBehavior = HumanDefaultBehavior.ObserveArea,
                maxHealth = 150f,
                walkSpeed = 2.0f,
                runSpeed = 4.2f,
                canFollowPlayer = true,
                fleeFromDanger = true,
                startFloor = 1,
                rescuePoints = 1000,
                crouchOnAlert = false,
                accentColor = new Color(0.82f, 0.62f, 0.14f),   // Gold executive upper body
                secondaryColor = new Color(0.46f, 0.09f, 0.12f) // Burgundy executive legs/trim
            };
            Vector3 deanWorldPos = ToWorld(-5.05f, 1, 15.8f);
            HumanNpcController deanNpc = SpawnIndoorNpc(
                group.transform, "NPC_Decano_F1", deanConfig, deanWorldPos, Quaternion.Euler(0f, 90f, 0f), armaturePrefab, "Dean");

            // 2. Calm NPCs distributed across Floors 1, 2, 3 and 4
            var specs = new (string name, string label, NpcRole role, int floor, int pts, bool crouch, Color primary, Color secondary, Vector3[] localWaypoints)[]
            {
                // Floor 1 (Balcony & Central Corridor)
                ("NPC_Estudiante_F1_Balcon", "Estudiante (Piso 1)", NpcRole.Student, 1, 100, false,
                    new Color(0.18f, 0.48f, 0.90f), new Color(0.14f, 0.18f, 0.28f),
                    new[] { new Vector3(-2.5f, 0f, 1.2f), new Vector3(2.8f, 0f, 1.2f), new Vector3(0.0f, 0f, 7.5f) }),
                ("NPC_Profesora_F1_Pasillo", "Profesora (Piso 1)", NpcRole.Professor, 1, 250, true,
                    new Color(0.92f, 0.94f, 0.97f), new Color(0.14f, 0.24f, 0.52f),
                    new[] { new Vector3(0.2f, 0f, 16.0f), new Vector3(-0.3f, 0f, 26.5f) }),

                // Floor 2 (Corridor, Classroom & Lounge)
                ("NPC_Estudiante_F2_A", "Estudiante (Piso 2)", NpcRole.Student, 2, 100, false,
                    new Color(0.14f, 0.68f, 0.36f), new Color(0.15f, 0.20f, 0.18f),
                    new[] { new Vector3(0.0f, 0f, 14.5f), new Vector3(0.0f, 0f, 29.0f) }),
                ("NPC_Estudiante_F2_B", "Estudiante Asustado (Piso 2)", NpcRole.Student, 2, 100, true,
                    new Color(0.92f, 0.45f, 0.12f), new Color(0.22f, 0.18f, 0.16f),
                    new[] { new Vector3(4.5f, 0f, 15.0f), new Vector3(0.5f, 0f, 13.0f) }),
                ("NPC_Profesor_F2", "Docente (Piso 2)", NpcRole.Professor, 2, 250, false,
                    new Color(0.10f, 0.58f, 0.78f), new Color(0.14f, 0.20f, 0.28f),
                    new[] { new Vector3(-1.5f, 0f, 6.5f), new Vector3(1.5f, 0f, 8.5f) }),

                // Floor 3 (Corridor, Classroom & Scientist)
                ("NPC_Estudiante_F3_A", "Estudiante (Piso 3)", NpcRole.Student, 3, 100, false,
                    new Color(0.56f, 0.28f, 0.86f), new Color(0.18f, 0.16f, 0.26f),
                    new[] { new Vector3(0.0f, 0f, 15.0f), new Vector3(0.0f, 0f, 31.0f) }),
                ("NPC_Estudiante_F3_B", "Estudiante Asustado (Piso 3)", NpcRole.Student, 3, 100, true,
                    new Color(0.10f, 0.72f, 0.65f), new Color(0.15f, 0.22f, 0.24f),
                    new[] { new Vector3(-4.2f, 0f, 15.5f), new Vector3(-0.4f, 0f, 13.2f) }),
                ("NPC_Cientifico_F3", "Científico (Piso 3)", NpcRole.Scientist, 3, 250, false,
                    new Color(0.94f, 0.96f, 0.98f), new Color(0.08f, 0.48f, 0.42f),
                    new[] { new Vector3(0.4f, 0f, 8.0f), new Vector3(0.4f, 0f, 22.0f) }),

                // Floor 4 (Labs & Auditorium)
                ("NPC_Estudiante_F4_LabA", "Estudiante Labs (Piso 4)", NpcRole.Student, 4, 100, false,
                    new Color(0.88f, 0.20f, 0.36f), new Color(0.20f, 0.16f, 0.18f),
                    new[] { new Vector3(0.0f, 0f, 16.0f), new Vector3(0.0f, 0f, 30.0f) }),
                ("NPC_Estudiante_F4_LabB", "Estudiante Asustado (Piso 4)", NpcRole.Student, 4, 100, true,
                    new Color(0.92f, 0.68f, 0.12f), new Color(0.22f, 0.20f, 0.14f),
                    new[] { new Vector3(-4.5f, 0f, 15.2f), new Vector3(-0.3f, 0f, 13.5f) }),
                ("NPC_Profesor_F4_Auditorio", "Docente Auditorio (Piso 4)", NpcRole.Professor, 4, 250, false,
                    new Color(0.26f, 0.30f, 0.80f), new Color(0.14f, 0.16f, 0.26f),
                    new[] { new Vector3(0.0f, 0f, 7.2f), new Vector3(0.0f, 0f, 12.8f) })
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                var worldPts = new Vector3[s.localWaypoints.Length];
                for (int w = 0; w < s.localWaypoints.Length; w++)
                    worldPts[w] = ToWorld(s.localWaypoints[w].x, s.floor, s.localWaypoints[w].z);

                var cfg = new NpcConfig
                {
                    displayName = s.label,
                    role = s.role,
                    defaultBehavior = HumanDefaultBehavior.PatrolWaypoints,
                    maxHealth = 100f,
                    walkSpeed = 2.15f,
                    runSpeed = 4.65f,
                    canFollowPlayer = true,
                    fleeFromDanger = true,
                    startFloor = s.floor,
                    rescuePoints = s.pts,
                    crouchOnAlert = s.crouch,
                    accentColor = s.primary,
                    secondaryColor = s.secondary,
                    patrolPoints = worldPts
                };

                SpawnIndoorNpc(group.transform, s.name, cfg, worldPts[0], Quaternion.identity, armaturePrefab, $"Indoor_{i}");
            }

            return deanNpc;
        }

        private static HumanNpcController SpawnIndoorNpc(
            Transform parent,
            string objName,
            NpcConfig cfg,
            Vector3 worldPos,
            Quaternion worldRot,
            GameObject armaturePrefab,
            string matSuffix)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(parent, true);
            go.transform.position = worldPos;
            go.transform.rotation = worldRot;

            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.88f, 0f);
            col.radius = 0.32f;
            col.height = 1.75f;

            var agent = go.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.34f;
            agent.height = 1.75f;
            agent.speed = cfg.walkSpeed;

            go.AddComponent<NpcHealth>();
            go.AddComponent<NpcSensor>();
            go.AddComponent<NpcAnimationBridge>();
            var ctrl = go.AddComponent<HumanNpcController>();

            AttachPlayerArmatureSkin(go, armaturePrefab, cfg.accentColor, cfg.secondaryColor, matSuffix);
            ctrl.Configure(cfg, worldPos, worldRot);
            return ctrl;
        }

        private static void AttachPlayerArmatureSkin(GameObject npcRoot, GameObject armaturePrefab, Color primary, Color secondary, string matTag)
        {
            // Remove any prior child visual rig
            for (int i = npcRoot.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(npcRoot.transform.GetChild(i).gameObject);

            GameObject vis = PrefabUtility.InstantiatePrefab(armaturePrefab) as GameObject;
            vis.name = "VisualRoot";
            vis.transform.SetParent(npcRoot.transform, false);
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localRotation = Quaternion.identity;
            PrefabUtility.UnpackPrefabInstance(vis, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            HumanNpcSkinBuilder.StripPlayerControlComponents(vis);
            var createdMats = HumanNpcSkinBuilder.ApplyColorTint(vis, primary, secondary);
            PersistMaterialList(vis, createdMats, $"Assets/Generated/Materials/NPC_Skins/{matTag}");
        }

        private static GameObject CreateDeanRubblePile(Transform worldRoot, HumanNpcController deanNpc)
        {
            DestroyNamedObjects("DeanRubbleObstacle");
            var rubble = new GameObject("DeanRubbleObstacle");
            rubble.transform.SetParent(worldRoot, true);
            rubble.transform.position = deanNpc.transform.position;

            var concreteMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.55f, 0.54f, 0.52f), 0.05f, 0.25f, "Concrete014_AmbientCG");
            var plasterMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.76f, 0.74f, 0.70f), 0.02f, 0.22f);
            var rebarMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.24f, 0.20f, 0.18f), 0.75f, 0.45f);

            // Sculpted debris slabs/chunks framing the trapped Dean (visible & clearly interactable)
            Vector3[] positions =
            {
                new Vector3( 0.42f, 0.26f,  0.32f),
                new Vector3(-0.38f, 0.24f,  0.38f),
                new Vector3( 0.05f, 0.54f,  0.22f),
                new Vector3( 0.34f, 0.22f, -0.35f),
                new Vector3(-0.42f, 0.28f, -0.22f)
            };
            Vector3[] scales =
            {
                new Vector3(0.75f, 0.42f, 0.55f),
                new Vector3(0.68f, 0.38f, 0.58f),
                new Vector3(0.95f, 0.26f, 0.48f),
                new Vector3(0.62f, 0.34f, 0.52f),
                new Vector3(0.70f, 0.40f, 0.48f)
            };
            Vector3[] eulers =
            {
                new Vector3(14f, 22f, -18f),
                new Vector3(-16f, -35f, 12f),
                new Vector3(22f, 12f, -26f),
                new Vector3(-10f, 45f, 15f),
                new Vector3(18f, -18f, -12f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                Material m = (i % 2 == 0) ? concreteMat : plasterMat;
                ProceduralPropMeshUtility.CreatePrimitivePart(
                    rubble.transform, $"RubbleChunk_{i}", PrimitiveType.Cube,
                    positions[i], scales[i], Quaternion.Euler(eulers[i]), m, false);
            }
            ProceduralPropMeshUtility.CreatePrimitivePart(
                rubble.transform, "BentRebar", PrimitiveType.Cylinder,
                new Vector3(0.1f, 0.62f, 0.32f), new Vector3(0.03f, 0.72f, 0.03f), Quaternion.Euler(72f, 25f, 0f), rebarMat, false);

            var bc = rubble.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.45f, 0.05f);
            bc.size = new Vector3(1.65f, 0.95f, 1.55f);

            var comp = rubble.AddComponent<DeanRubbleObstacle>();
            comp.BindDean(deanNpc);

            PersistMaterialList(rubble, new List<Material> { concreteMat, plasterMat, rebarMat }, "Assets/Generated/Materials/Props/DeanRubble");
            rubble.SetActive(false); // Activated when the Fire Drill starts
            return rubble;
        }

        private static Transform CreateSafeEvacuationZone(Transform worldRoot, Transform campusContent)
        {
            DestroyNamedObjects("SafeEvacuationZone");
            var go = new GameObject("SafeEvacuationZone");
            go.transform.SetParent(worldRoot, true);
            // Exterior front plaza just outside Module 236 ground portico
            go.transform.position = campusContent.TransformPoint(new Vector3(0f, 0.05f, -9.0f));
            return go.transform;
        }

        private static void CreateFireDrillAlarmStation(Transform worldRoot)
        {
            DestroyNamedObjects("Alarma_Simulacro_Incendio");
            var station = new GameObject("Alarma_Simulacro_Incendio");
            station.transform.SetParent(worldRoot, true);
            // Mounted neatly right at the west side entrance facing the blue parking bay
            station.transform.position = new Vector3(-10.15f, 1.30f, 31.2f);
            station.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            var redBox = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.88f, 0.10f, 0.10f), 0.25f, 0.55f);
            var whiteTrim = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.95f, 0.95f, 0.95f), 0.1f, 0.45f);
            var ledGlow = ProceduralPropMeshUtility.MakePbrMaterial(Color.red, 0f, 0.9f, emission: Color.red * 2.2f);

            ProceduralPropMeshUtility.CreatePrimitivePart(station.transform, "AlarmBox", PrimitiveType.Cube, Vector3.zero, new Vector3(0.32f, 0.42f, 0.14f), Quaternion.identity, redBox, false);
            ProceduralPropMeshUtility.CreatePrimitivePart(station.transform, "PullHandle", PrimitiveType.Cube, new Vector3(0f, -0.05f, 0.08f), new Vector3(0.18f, 0.12f, 0.05f), Quaternion.identity, whiteTrim, false);
            ProceduralPropMeshUtility.CreatePrimitivePart(station.transform, "StrobeLight", PrimitiveType.Sphere, new Vector3(0f, 0.25f, 0.04f), new Vector3(0.10f, 0.10f, 0.10f), Quaternion.identity, ledGlow, false);

            var bc = station.AddComponent<BoxCollider>();
            bc.center = Vector3.zero;
            bc.size = new Vector3(0.55f, 0.65f, 0.45f);
            station.AddComponent<FireDrillAlarmInteractable>();

            PersistMaterialList(station, new List<Material> { redBox, whiteTrim, ledGlow }, "Assets/Generated/Materials/Props/FireDrillAlarm");
        }

        private static FireDrillManager EnsureFireDrillManager(Transform worldRoot, Transform safeZone, GameObject deanRubble, HumanNpcController deanNpc)
        {
            DestroyNamedObjects("Modulo236_FireDrillSystem");
            var go = new GameObject("Modulo236_FireDrillSystem");
            go.transform.SetParent(worldRoot, true);
            var mgr = go.AddComponent<FireDrillManager>();
            mgr.ConfigureReferences(safeZone, deanRubble, deanNpc);
            return mgr;
        }

        private static void CaptureVerificationShots(
            Transform campusContent,
            Transform deanOffice,
            HumanNpcController deanNpc,
            GameObject deanRubble,
            FireDrillManager drillMgr)
        {
            Directory.CreateDirectory(ArtifactsDir);

            var playerCam = GameObject.Find("MainCamera");
            if (playerCam != null) playerCam.SetActive(false);
            var playerObj = GameObject.Find("Player_FirstPerson");
            if (playerObj != null) playerObj.SetActive(false);

            var camObj = new GameObject("TempDrillInspectCam");
            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 200f;
            cam.fieldOfView = 58f;
            cam.clearFlags = CameraClearFlags.Skybox;
            FicctUrpPipelineSetup.ConfigureCameraForUrp(cam);

            try
            {
                // 1. Dean's Office interior behind Floor 1 balcony with Dean inside
                Vector3 officeCamPos = campusContent.TransformPoint(new Vector3(-2.6f, BuildingSpec.FloorY(1) + 2.05f, 12.6f));
                Vector3 officeLook = campusContent.TransformPoint(new Vector3(-6.2f, BuildingSpec.FloorY(1) + 1.0f, 17.5f));
                RenderShot(cam, "inspect_dean_office_v20.png", officeCamPos, officeLook, 1280, 800);

                // 2. Floor 1 hallway/balcony showing PlayerArmature NPCs with color variations
                Vector3 npcCamPos = campusContent.TransformPoint(new Vector3(0.0f, BuildingSpec.FloorY(1) + 1.85f, 12.2f));
                Vector3 npcLook = campusContent.TransformPoint(new Vector3(0.0f, BuildingSpec.FloorY(1) + 1.15f, 17.5f));
                RenderShot(cam, "inspect_npcs_armature_v20.png", npcCamPos, npcLook, 1280, 800);

                // 3. Fire Drill preview: rubble over Dean + PyroParticles expandable fire inside corridor
                if (deanRubble != null) deanRubble.SetActive(true);
                var previewFire = InteractiveFireHazard.SpawnManagedFire(
                    campusContent.TransformPoint(new Vector3(-3.8f, BuildingSpec.FloorY(1) + 0.08f, 14.5f)),
                    null, scale: 1.9f, allowSpread: false);
                if (previewFire != null)
                {
                    foreach (var ps in previewFire.GetComponentsInChildren<ParticleSystem>(true))
                        ps.Simulate(0.8f, true, true);
                }

                RenderShot(cam, "inspect_fire_drill_v20.png", officeCamPos, deanNpc.transform.position + Vector3.up * 0.65f, 1280, 800);

                if (previewFire != null) UnityEngine.Object.DestroyImmediate(previewFire.gameObject);
                if (deanRubble != null) deanRubble.SetActive(false);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camObj);
                if (playerObj != null) playerObj.SetActive(true);
                if (playerCam != null) playerCam.SetActive(true);
            }

            Debug.Log($"[FICCT-DRILL] Saved v20 verification screenshots to {ArtifactsDir}");
        }

        private static void PersistGeneratedMaterialsForRoot(MaterialLibrary mats, Transform root, string subFolder)
        {
            string texDir = $"Assets/Generated/Textures/{subFolder}";
            string matDir = $"Assets/Generated/Materials/{subFolder}";
            EnsureFolder(texDir);
            EnsureFolder(matDir);

            var texMap = new Dictionary<Texture2D, Texture2D>();
            foreach (var kvp in mats.Textures.CachedTextures)
            {
                string safe = Sanitize(kvp.Key);
                string tPath = $"Assets/Generated/Textures/{safe}.asset";
                Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(tPath);
                if (existing != null) texMap[kvp.Value] = existing;
                else
                {
                    string altPath = $"{texDir}/{safe}.asset";
                    existing = AssetDatabase.LoadAssetAtPath<Texture2D>(altPath);
                    if (existing != null) texMap[kvp.Value] = existing;
                    else
                    {
                        AssetDatabase.CreateAsset(kvp.Value, altPath);
                        texMap[kvp.Value] = kvp.Value;
                    }
                }
            }

            var matMap = new Dictionary<Material, Material>();
            foreach (var kvp in mats.CachedMaterials)
            {
                string safe = Sanitize(kvp.Key);
                string existingPath = $"Assets/Generated/Materials/{safe}.mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(existingPath);
                if (existing != null) matMap[kvp.Value] = existing;
                else
                {
                    if (kvp.Value.mainTexture is Texture2D t && texMap.TryGetValue(t, out var savedTex))
                    {
                        kvp.Value.mainTexture = savedTex;
                        if (kvp.Value.HasProperty("_BaseMap")) kvp.Value.SetTexture("_BaseMap", savedTex);
                    }
                    string altPath = $"{matDir}/{safe}.mat";
                    existing = AssetDatabase.LoadAssetAtPath<Material>(altPath);
                    if (existing != null)
                    {
                        EditorUtility.CopySerialized(kvp.Value, existing);
                        matMap[kvp.Value] = existing;
                    }
                    else
                    {
                        AssetDatabase.CreateAsset(kvp.Value, altPath);
                        matMap[kvp.Value] = kvp.Value;
                    }
                }
            }

            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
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
        }

        private static void PersistMaterialList(GameObject root, List<Material> runtimeMats, string matDir)
        {
            EnsureFolder(matDir);
            var map = new Dictionary<Material, Material>();
            int idx = 0;
            foreach (var m in runtimeMats)
            {
                if (m == null || AssetDatabase.Contains(m)) continue;
                string path = $"{matDir}/Mat_{idx++}.mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(m, existing);
                    map[m] = existing;
                }
                else
                {
                    var clone = new Material(m);
                    AssetDatabase.CreateAsset(clone, path);
                    map[m] = clone;
                }
            }

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] != null && map.TryGetValue(shared[i], out Material mapped))
                    {
                        shared[i] = mapped;
                        dirty = true;
                    }
                }
                if (dirty) r.sharedMaterials = shared;
            }
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static void DestroyNamedObjects(string objName)
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t != null && t.name == objName)
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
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
            if (string.IsNullOrEmpty(name)) return "Asset";
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name.Replace('/', '_').Replace(' ', '_').Replace(':', '_');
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
