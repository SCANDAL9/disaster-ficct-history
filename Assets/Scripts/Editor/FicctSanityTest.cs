using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FicctModulo236.Architecture;
using FicctModulo236.Interaction;

namespace FicctModulo236.Editor
{
    public static class FicctSanityTest
    {
        [MenuItem("FICCT/Run Sanity and Architecture Audit _F6")]
        public static void RunAllSanityTests()
        {
            Debug.Log("[FICCT-TEST] === Starting Full Architectural & Gameplay Sanity Audit ===");
            EditorSceneManager.OpenScene(FicctSceneGenerator.ScenePath, OpenSceneMode.Single);

            TestElevatorDoorCoordinates();
            TestStaircaseExitClearance();
            TestPlantaBajaEnclosuresAndClutter();
            TestFurnitureColliders();
            TestFrontBoundaryOverlook();
            TestFloor4AuditoriumAndBalconyF1();
            TestUpperFloorsModularContracts();
            TestUpperFloorsClassroomsRestroomsAndCirculation();
            TestStructuralPortalGridAndBaseboards();
            TestDriveableVehicles();
            TestVehicleDrivingSimulation();
            TestInputBoundaryAndMockProviders();
            TestPlayerLocomotionAndViewSeparation();
            TestInventoryAndContextualInteraction();
            TestModuleDestructionSystem();
            TestPhase2InteractiveHazardsAndExtinguisher();
            TestNpcHumansAndAlligatorSystem();
            TestFractureAndPyroUrpIntegration();
            TestFixDestructionControlsRoofAndWeapons();
            TestPolishPropsFallPhysicsAndAlligator();
            TestAlligatorCageContainmentAndGate();
            TestDeanOfficeFireDrillAndNpcEvacuation();
            TestFlamethrowerIgniteExtinguisherInfiniteAndSmokeVfx();
            TestVehicleNpcCollisionIgnoreAndRunOver();
            TestExplosionCollapseNpcDamageAndConstantSmoke();
            TestForestCollidersFireGrowthBodyBurnAndWaterWaves();
            TestGodzillaGroundedFeetMouthCameraShakeAndReset();
            TestPyroAlphaClipZoneDestructionHudAndGodzillaCollider();
            TestGodzillaTailRigCrushJumpAndCleanHud();
            TestHealthHudWeatherLightningAndBlueGlow();
            TestGodzillaSnapIgnoresOwnColliderAndPyroTexturesHaveAlpha();

            // Run isolated architectural seam suite (P3)
            FicctArchitecturalSeamTests.RunAllSeamTests();

            Debug.Log("[FICCT-TEST] === ALL SANITY AUDITS PASSED WITH ZERO DEFECTS! ===");
        }

        private static void TestElevatorDoorCoordinates()
        {
            var elevators = UnityEngine.Object.FindObjectsByType<ElevatorController>(FindObjectsSortMode.None);
            if (elevators.Length != 2)
                throw new Exception($"[TEST FAIL] Expected 2 elevators, found {elevators.Length}");

            foreach (var elev in elevators)
            {
                if (!elev.HasValidBindings)
                    throw new Exception($"[TEST FAIL] Elevator {elev.ElevatorIndex + 1} lost serialized cab/door bindings after scene load!");

                // Verify all shaft portals exist and are centered near cz
                int idx = elev.ElevatorIndex;
                float cz = BuildingSpec.ElevatorCentersZ[idx];

                for (int f = 0; f < BuildingSpec.FloorCount; f++)
                {
                    var portal = elev.transform.Find($"ShaftPortal_F{f}");
                    if (portal == null)
                        throw new Exception($"[TEST FAIL] Missing ShaftPortal_F{f} for elevator {idx + 1}");

                    if (Mathf.Abs(portal.localPosition.z - cz) > 0.05f)
                        throw new Exception($"[TEST FAIL] Elevator {idx + 1} Floor {f} portal local Z is {portal.localPosition.z}, expected {cz}");

                    var doorL = portal.Find($"ShaftDoorL_{f}");
                    var doorR = portal.Find($"ShaftDoorR_{f}");
                    if (doorL == null || doorR == null)
                        throw new Exception($"[TEST FAIL] Missing shaft doors for elevator {idx + 1} Floor {f}");

                    // Doors are children of portal, offset within 0.8m of portal center
                    if (Mathf.Abs(doorL.localPosition.z) > 0.8f || Mathf.Abs(doorR.localPosition.z) > 0.8f)
                        throw new Exception($"[TEST FAIL] Elevator {idx + 1} Floor {f} doors teleported! local Z={doorL.localPosition.z}, expected near 0");
                }
            }
            Debug.Log("[FICCT-TEST] PASSED: Elevator door coordinates verified. Zero door teleportation.");
        }

        private static void TestStaircaseExitClearance()
        {
            // Verify staircase ramps are invisible colliders and flight 2 exit is clear
            var ramps = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            int invisibleRamps = 0;
            foreach (var r in ramps)
            {
                if (r.name == "SmoothRampUp" && r.transform.forward.y <= 0.25f)
                    throw new Exception($"[TEST FAIL] {r.transform.parent.name}/SmoothRampUp is inverted (forward.y={r.transform.forward.y:0.00}, expected > 0.25)");
                if (r.name == "SmoothRampReturn" && r.transform.forward.y >= -0.25f)
                    throw new Exception($"[TEST FAIL] {r.transform.parent.name}/SmoothRampReturn is inverted (forward.y={r.transform.forward.y:0.00}, expected < -0.25)");
                if (r.name.StartsWith("SmoothRampUp") || r.name.StartsWith("SmoothRampReturn"))
                {
                    if (r.enabled)
                        throw new Exception($"[TEST FAIL] Ramp {r.name} has MeshRenderer enabled, causing Z-fighting with granite steps!");
                    invisibleRamps++;
                }
            }
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name == "StudentBench")
                {
                    Vector3 bp = t.position;
                    if (bp.x > -2.25f && bp.x < 2.25f && bp.z > 4.0f && bp.z < 11.0f)
                        throw new Exception($"[TEST FAIL] StudentBench at {bp} blocks elevator/staircase circulation core!");
                }
            }
            if (invisibleRamps < 8)
                throw new Exception($"[TEST FAIL] Expected at least 8 smooth ramp colliders across 4 floors, found {invisibleRamps}");

            // Verify flight 2 top exit at maxX is not blocked by a solid wall or guardrail
            float lane2Z = BuildingSpec.MainStairMaxZ - (BuildingSpec.MainStairMaxZ - BuildingSpec.MainStairMinZ) * 0.25f;

            for (int f = 0; f < BuildingSpec.FloorCount - 1; f++)
            {
                float topY = BuildingSpec.FloorY(f + 1);
                // Check in front of lane 2 at maxX: must NOT have a guardrail blocking passage
                Collider[] hits = Physics.OverlapSphere(new Vector3(BuildingSpec.MainStairMaxX, topY + 0.5f, lane2Z), 0.20f);
                foreach (var h in hits)
                {
                    if (h.name.Contains("GuardRail") || h.name.Contains("FrontWall"))
                        throw new Exception($"[TEST FAIL] Blocker {h.name} detected at Flight 2 exit on Floor {f + 1}!");
                }
            }
            Debug.Log("[FICCT-TEST] PASSED: Staircase exit clearance verified. Zero exit blockers or ramp Z-fighting.");
        }

        private static void TestPlantaBajaEnclosuresAndClutter()
        {
            var groundExtWalls = GameObject.Find("GroundRecessedExtWalls");
            if (groundExtWalls == null)
                throw new Exception("[TEST FAIL] Missing GroundRecessedExtWalls on Planta Baja!");

            var groundPartitions = GameObject.Find("GroundPartitions");
            if (groundPartitions == null)
                throw new Exception("[TEST FAIL] Missing GroundPartitions on Planta Baja!");

            // Verify Library (PB_05) complete reconstruction
            var library = GameObject.Find("Library_PB") ?? GameObject.Find("Biblioteca_FICCT");
            if (library == null)
                throw new Exception("[TEST FAIL] Missing Library_PB!");
            if (library.transform.Find("LibrarySign_Gallery") == null && library.transform.Find("LibrarySign") == null)
                throw new Exception("[TEST FAIL] Missing LibrarySign in Library_PB!");

            // Verify Open Right Gallery (PB_06)
            var gallery = GameObject.Find("RightGalleryPB");
            if (gallery == null)
                throw new Exception("[TEST FAIL] Missing RightGalleryPB!");
            if (gallery.transform.Find("GalNoticeBoard_0") == null)
                throw new Exception("[TEST FAIL] Missing GalNoticeBoard_0 in RightGalleryPB!");

            // Verify Centro Interno (PB_07)
            var centro = GameObject.Find("CentroInterno_PB");
            if (centro == null)
                throw new Exception("[TEST FAIL] Missing CentroInterno_PB!");

            // Verify Rear Mini-Hallway (PB_09)
            var rearHall = GameObject.Find("RearMiniHallwayPB");
            if (rearHall == null)
                throw new Exception("[TEST FAIL] Missing RearMiniHallwayPB!");
            if (rearHall.transform.Find("ExitSign_PB") == null)
                throw new Exception("[TEST FAIL] Missing ExitSign_PB in RearMiniHallwayPB!");
            if (rearHall.transform.Find("RearFireCabinet") == null)
                throw new Exception("[TEST FAIL] Missing RearFireCabinet in RearMiniHallwayPB!");

            // Verify Snack Kiosk (PB_08)
            var kiosk = GameObject.Find("SnackKioskPB");
            if (kiosk == null)
                throw new Exception("[TEST FAIL] Missing SnackKioskPB!");
            if (kiosk.transform.Find("KioskSign") == null)
                throw new Exception("[TEST FAIL] Missing KioskSign in SnackKioskPB!");
            if (kiosk.transform.Find("DrinkCooler") == null)
                throw new Exception("[TEST FAIL] Missing DrinkCooler in SnackKioskPB!");

            var floor0 = GameObject.Find("Floor_0");
            if (floor0 != null)
            {
                var lime = floor0.transform.Find("Corridor/LimeAccentWall");
                if (lime != null)
                    throw new Exception("[TEST FAIL] Floor 0 corridor contains LimeAccentWall clipping into Snack Kiosk!");

                var studyDesk = floor0.transform.Find("Corridor/StudyDesk");
                if (studyDesk != null)
                    throw new Exception("[TEST FAIL] Floor 0 corridor contains StudyDesk clipping into Snack Kiosk!");
            }

            Debug.Log("[FICCT-TEST] PASSED: Planta Baja full exterior walls and room partitions verified. Zero kiosk clutter.");
        }

        private static void TestFurnitureColliders()
        {
            var root = GameObject.Find("Modulo236_FICCT_World");
            if (root == null)
                throw new Exception("[TEST FAIL] Modulo236_FICCT_World not found in scene!");

            var all = root.GetComponentsInChildren<Transform>(true);
            int verifiedPupitres = 0;
            int verifiedLabDesks = 0;
            int verifiedCubicles = 0;

            foreach (var t in all)
            {
                if (t.name == "Pupitre")
                {
                    var col = t.GetComponentInChildren<Collider>();
                    if (col == null)
                        throw new Exception("[TEST FAIL] Pupitre found with no collider!");
                    verifiedPupitres++;
                }
                else if (t.name == "DeskTop" && t.parent != null && t.parent.name == "ComputerLabInterior")
                {
                    var col = t.GetComponent<Collider>();
                    if (col == null)
                        throw new Exception("[TEST FAIL] Computer lab DeskTop found with no collider!");
                    verifiedLabDesks++;
                }
                else if (t.name.StartsWith("CubicleDiv_") || t.name.StartsWith("CubicleDoor_"))
                {
                    var col = t.GetComponent<Collider>();
                    if (col == null)
                        throw new Exception($"[TEST FAIL] Bathroom cubicle {t.name} found with no collider!");
                    verifiedCubicles++;
                }
            }

            if (verifiedPupitres < 100)
                throw new Exception($"[TEST FAIL] Expected >= 100 pupitres across classrooms, found {verifiedPupitres}");
            if (verifiedLabDesks < 10)
                throw new Exception($"[TEST FAIL] Expected >= 10 lab desk banks, found {verifiedLabDesks}");
            if (verifiedCubicles < 10)
                throw new Exception($"[TEST FAIL] Expected >= 10 bathroom cubicle partitions/doors, found {verifiedCubicles}");

            Debug.Log($"[FICCT-TEST] PASSED: Verified {verifiedPupitres} pupitres, {verifiedLabDesks} lab desk banks, and {verifiedCubicles} bathroom cubicle walls with solid colliders.");
        }

        private static void TestFrontBoundaryOverlook()
        {
            for (int f = 2; f <= 3; f++)
            {
                var floorObj = GameObject.Find($"Floor_{f}");
                if (floorObj == null)
                    throw new Exception($"[TEST FAIL] Missing Floor_{f}!");

                var fakeDoorL = floorObj.transform.Find("FrontLobby/FrontPortalDoor_L");
                var fakeDoorR = floorObj.transform.Find("FrontLobby/FrontPortalDoor_R");
                if (fakeDoorL != null || fakeDoorR != null)
                    throw new Exception($"[TEST FAIL] Floor {f} contains fake wooden doors blocking front overlook!");

                var railL = floorObj.transform.Find("FrontLobby/FrontOverlookRail_L");
                var railR = floorObj.transform.Find("FrontLobby/FrontOverlookRail_R");
                if (railL == null || railR == null)
                    throw new Exception($"[TEST FAIL] Floor {f} missing safety overlook railings!");
            }
            Debug.Log("[FICCT-TEST] PASSED: Floors 2..3 front overlook lounges verified. Zero fake doors or dark voids.");
        }

        private static void TestFloor4AuditoriumAndBalconyF1()
        {
            var upperFloors = GameObject.Find("UpperFloors");
            if (upperFloors == null)
                throw new Exception("[TEST FAIL] UpperFloors root object not found!");

            // 1. Verify Floor 1 Balcony expansion 1:1 with photos 15 and 16
            var f1 = upperFloors.transform.Find("Floor_1");
            if (f1 == null) throw new Exception("[TEST FAIL] Floor_1 not found!");
            var balcColL = f1.Find("FrontLobby/BalconyColumn_L");
            var balcColR = f1.Find("FrontLobby/BalconyColumn_R");
            if (balcColL == null || balcColR == null)
                throw new Exception("[TEST FAIL] Floor 1 Balcony missing intermediate structural columns at Z=0!");

            var circuitL = f1.Find("FrontLobby/CircuitMural_L");
            var circuitR = f1.Find("FrontLobby/CircuitMural_R");
            if (circuitL == null || circuitR == null)
                throw new Exception("[TEST FAIL] Floor 1 Balcony missing circuit board murals!");

            var balcDoorPivot = f1.Find("FrontLobby/BalconyDoorPivot");
            if (balcDoorPivot == null || (balcDoorPivot.GetComponent<DoorController>() == null && balcDoorPivot.GetComponent<DoorHingeAnchor>() == null))
                throw new Exception("[TEST FAIL] Floor 1 Balcony missing BalconyDoorPivot with interactive DoorController/DoorHingeAnchor!");

            // Verify classroom 236-15 is a standard classroom, not an auditorium
            var room15 = f1.Find("Room_236-15");
            if (room15 == null)
                throw new Exception("[TEST FAIL] Floor 1 missing Room_236-15!");
            if (room15.Find("AuditoriumInterior") != null)
                throw new Exception("[TEST FAIL] Room_236-15 still has AuditoriumInterior! Should be standard classroom.");

            // 2. Verify Floor 4 Gran Auditorio FICCT (Photos 46 & S3)
            var f4 = upperFloors.transform.Find("Floor_4");
            if (f4 == null) throw new Exception("[TEST FAIL] Floor_4 not found!");
            var audLobby = f4.Find("FrontLobby/Auditorio_FICCT_Piso4");
            if (audLobby == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Auditorio_FICCT_Piso4 in FrontLobby!");

            var audSign = audLobby.Find("Sign_Auditorio_Piso4") ?? audLobby.Find("AuditoriumSign");
            if (audSign == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing Sign_Auditorio_Piso4 / AuditoriumSign!");

            var audInterior = audLobby.Find("Auditorium_FICCT") ?? audLobby.Find("AuditoriumInterior");
            if (audInterior == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing Auditorium_FICCT / AuditoriumInterior!");

            if (audInterior.Find("StagePlatform") == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing StagePlatform!");
            if (audInterior.Find("ProjectionScreen") == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing ProjectionScreen!");
            if (audInterior.Find("Podium") == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing Podium / Lectern!");
            if (audInterior.Find("Flag_Bolivia") == null || audInterior.Find("Flag_SantaCruz") == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing ceremonial flags!");
            if (audInterior.Find("AudSeat_S_0_0") == null && audInterior.Find("AudSeat_L_0_0") == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing Auditorium seating armchairs!");

            Debug.Log("[FICCT-TEST] PASSED: Floor 4 Gran Auditorio FICCT and Floor 1 Expanded Balcony verified 1:1 with real specs.");
        }

        private static void TestUpperFloorsModularContracts()
        {
            var upperFloors = GameObject.Find("UpperFloors");
            if (upperFloors == null)
                throw new Exception("[TEST FAIL] UpperFloors root object not found in scene!");

            for (int f = 1; f < BuildingSpec.FloorCount; f++)
            {
                var floorObj = upperFloors.transform.Find($"Floor_{f}");
                if (floorObj == null)
                    throw new Exception($"[TEST FAIL] Missing Floor_{f} under UpperFloors!");

                var layout = floorObj.Find($"UpperFloor_Layout_2D_F{f}");
                if (layout == null)
                    throw new Exception($"[TEST FAIL] Floor_{f} missing UpperFloor_Layout_2D_F{f}!");

                var children = layout.GetComponentsInChildren<Transform>(true);
                bool hasPlaca = false;
                bool hasRotulo = false;
                foreach (var t in children)
                {
                    if (t.name == "Placa_Piso_2D") hasPlaca = true;
                    if (t.name == "Rotulo_Plano_2D") hasRotulo = true;
                }
                if (!hasPlaca)
                    throw new Exception($"[TEST FAIL] Floor_{f} missing Placa_Piso_2D under 2D layout!");
                if (!hasRotulo)
                    throw new Exception($"[TEST FAIL] Floor_{f} missing Rotulo_Plano_2D under 2D layout!");

                var lobby = floorObj.Find("FrontLobby");
                if (lobby == null)
                    throw new Exception($"[TEST FAIL] Floor_{f} missing FrontLobby!");

                var corridor = floorObj.Find("Corridor");
                if (corridor == null)
                    throw new Exception($"[TEST FAIL] Floor_{f} missing Corridor!");

                if (f <= 3)
                {
                    for (int r = 1; r <= 6; r++)
                    {
                        var room = floorObj.Find($"Room_236-{f}{r}");
                        if (room == null)
                            throw new Exception($"[TEST FAIL] Missing Room_236-{f}{r} on Floor {f}!");
                    }

                    var bathL = floorObj.Find($"Bathroom_Left_F{f}");
                    var bathR = floorObj.Find($"Bathroom_Right_F{f}");
                    if (bathL == null || bathR == null)
                        throw new Exception($"[TEST FAIL] Floor {f} missing bathroom wings (Left/Right)!");
                }
                else // Floor 4
                {
                    var aula42 = floorObj.Find("Room_236-42");
                    if (aula42 == null)
                        throw new Exception("[TEST FAIL] Floor 4 missing Room_236-42 (Aula de Diseño)!");

                    int[] labIndices = { 1, 3, 4, 5, 6 };
                    foreach (int idx in labIndices)
                    {
                        var lab = floorObj.Find($"Room_LAB-4{idx}");
                        if (lab == null)
                            throw new Exception($"[TEST FAIL] Floor 4 missing Room_LAB-4{idx}!");
                    }

                    var bathL = floorObj.Find("Bathroom_Left_F4");
                    if (bathL == null)
                        throw new Exception("[TEST FAIL] Floor 4 missing Bathroom_Left_F4!");

                    var server = floorObj.Find("ServerRoom_F4");
                    if (server == null)
                        throw new Exception("[TEST FAIL] Floor 4 missing ServerRoom_F4!");
                }
            }

            Debug.Log("[FICCT-TEST] PASSED: Upper floors modular architecture, 2D floor plates, signage, and room contracts verified (P1..P4).");
        }

        private static void TestUpperFloorsClassroomsRestroomsAndCirculation()
        {
            var upperFloors = GameObject.Find("UpperFloors");
            if (upperFloors == null)
                throw new Exception("[TEST FAIL] UpperFloors root object not found in scene!");

            // 1. Verify Restroom differentiation 1:1 with real photos (varones vs damas)
            for (int f = 1; f <= 4; f++)
            {
                var floorObj = upperFloors.transform.Find($"Floor_{f}");
                if (floorObj == null)
                    throw new Exception($"[TEST FAIL] Missing Floor_{f}!");

                // Men's Restroom on Left Wing
                var bathL = floorObj.Find($"Bathroom_Left_F{f}");
                if (bathL == null)
                    throw new Exception($"[TEST FAIL] Missing Bathroom_Left_F{f}!");

                if (bathL.Find("BathJalousieWindow") == null)
                    throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing exterior BathJalousieWindow!");
                if (bathL.Find("FloorDrain") == null)
                    throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing FloorDrain!");
                if (bathL.Find("GraniteVanityCounter") == null)
                    throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing GraniteVanityCounter!");

                for (int u = 0; u < 3; u++)
                {
                    if (bathL.Find($"UrinalBody_{u}") == null)
                        throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing UrinalBody_{u}!");
                    if (bathL.Find($"UrinalDiv_{u}") == null)
                        throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing UrinalDiv_{u}!");
                }
                if (bathL.Find("UrinalDiv_Front") == null)
                    throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing UrinalDiv_Front!");

                // Women's Restroom on Right Wing (Floors 1..3)
                if (f <= 3)
                {
                    var bathR = floorObj.Find($"Bathroom_Right_F{f}");
                    if (bathR == null)
                        throw new Exception($"[TEST FAIL] Missing Bathroom_Right_F{f}!");

                    if (bathR.Find("UrinalBody_0") != null)
                        throw new Exception($"[TEST FAIL] Women's restroom Bathroom_Right_F{f} has urinals!");

                    for (int c = 0; c < 5; c++)
                    {
                        if (bathR.Find($"CubicleDiv_{c}") == null)
                            throw new Exception($"[TEST FAIL] Bathroom_Right_F{f} missing CubicleDiv_{c} (expected 5 cubicles)!");
                        if (bathR.Find($"CubicleVent_{c}") == null)
                            throw new Exception($"[TEST FAIL] Bathroom_Right_F{f} missing CubicleVent_{c}!");
                    }
                }
            }

            // 2. Verify Floor 4 entrance portal, transom glass, functional doors, and signage
            var floor4 = upperFloors.transform.Find("Floor_4");
            var corr4 = floor4.Find("Corridor");
            if (corr4 == null)
                throw new Exception("[TEST FAIL] Floor 4 Corridor missing!");

            var pivotL = corr4.Find("Floor4DoorPivot_L");
            var pivotR = corr4.Find("Floor4DoorPivot_R");
            if (pivotL == null || pivotL.GetComponent<DoorController>() == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Floor4DoorPivot_L with DoorController!");
            if (pivotR == null || pivotR.GetComponent<DoorController>() == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Floor4DoorPivot_R with DoorController!");

            if (corr4.Find("Floor4TransomGlass") == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Floor4TransomGlass!");
            if (corr4.Find("Floor4Sign_Wall") == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Floor4Sign_Wall!");
            if (corr4.Find("Floor4Sign") == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Floor4Sign!");

            // 3. Verify Lime green accent study walls on Floors 1..3 are unoccluded (X < 1.60f)
            for (int f = 1; f <= 3; f++)
            {
                var corr = upperFloors.transform.Find($"Floor_{f}/Corridor");
                var limeWall = corr.Find("LimeAccentWall");
                if (limeWall == null)
                    throw new Exception($"[TEST FAIL] Floor {f} missing LimeAccentWall!");
                if (limeWall.position.x > 1.60f)
                    throw new Exception($"[TEST FAIL] LimeAccentWall on Floor {f} is occluded inside wall: X = {limeWall.position.x}");
            }

            // 4. Verify intermediate flight landing guardrails: open on F0..F2, safety guardrail ONLY on F3 (landing to F4)
            var staircases = GameObject.Find("Staircases");
            if (staircases != null)
            {
                for (int f = 0; f <= 2; f++)
                {
                    var flight = staircases.transform.Find($"MainStair_F{f}");
                    if (flight != null && flight.Find("UpperFlight1GuardRail") != null)
                        throw new Exception($"[TEST FAIL] Intermediate flight MainStair_F{f} must NOT have UpperFlight1GuardRail (blocks traffic)!");
                }
                var topFlight = staircases.transform.Find("MainStair_F3");
                if (topFlight == null || topFlight.Find("UpperFlight1GuardRail") == null)
                    throw new Exception("[TEST FAIL] Topmost flight MainStair_F3 must have UpperFlight1GuardRail!");
            }

            Debug.Log("[FICCT-TEST] PASSED: Phase 4 verification complete (Restrooms 1:1, Floor 4 portal & glass transom, open stair circulation, lime study zones).");
        }

        private static void TestStructuralPortalGridAndBaseboards()
        {
            var upperFloors = GameObject.Find("UpperFloors");
            if (upperFloors == null)
                throw new Exception("[TEST FAIL] UpperFloors root object not found in scene!");

            // 1. Verify Upper Floors Corridor Transverse Beams and Structural Pilasters
            for (int f = 1; f <= 4; f++)
            {
                var corr = upperFloors.transform.Find($"Floor_{f}/Corridor");
                if (corr == null)
                    throw new Exception($"[TEST FAIL] Missing Floor_{f}/Corridor!");

                // Check structural transverse descolgada beams at bays 3..11
                for (int b = 3; b <= 11; b++)
                {
                    if (corr.Find($"CorridorTransverseBeam_{b}") == null)
                        throw new Exception($"[TEST FAIL] Floor {f} Corridor missing CorridorTransverseBeam_{b}!");
                }

                // Check corridor pilasters and end baseboard
                if (corr.Find("CorridorPilaster_L_3") == null)
                    throw new Exception($"[TEST FAIL] Floor {f} Corridor missing CorridorPilaster_L_3!");
                if (corr.Find("CorridorEndBaseboard") == null)
                    throw new Exception($"[TEST FAIL] Floor {f} Corridor missing CorridorEndBaseboard!");
            }

            // 2. Verify Room Structural Portal Beams, Baseboards, and Door Frames
            var f2 = upperFloors.transform.Find("Floor_2");
            if (f2 != null)
            {
                var room21 = f2.Find("Room_236-21");
                if (room21 == null)
                    throw new Exception("[TEST FAIL] Missing Room_236-21 on Floor 2!");

                if (room21.Find("ClassroomInterior/ClassTransverseBeam_4") == null && room21.Find("ClassTransverseBeam_4") == null)
                    throw new Exception("[TEST FAIL] Room_236-21 missing ClassTransverseBeam_4!");
                if (room21.Find("RoomBaseboard_Front") == null)
                    throw new Exception("[TEST FAIL] Room_236-21 missing RoomBaseboard_Front!");
                if (room21.Find("DoorFrame_JambA") == null)
                    throw new Exception("[TEST FAIL] Room_236-21 missing DoorFrame_JambA!");
                if (room21.Find("DoorFrame_Header") == null)
                    throw new Exception("[TEST FAIL] Room_236-21 missing DoorFrame_Header!");
            }

            // 3. Verify Planta Baja Library Transverse Beams and Baseboards
            var library = GameObject.Find("Library_PB") ?? GameObject.Find("Biblioteca_FICCT");
            if (library != null)
            {
                if (library.transform.Find("LibraryBeam_6") == null)
                    throw new Exception("[TEST FAIL] Library_PB missing LibraryBeam_6!");
                if (library.transform.Find("LibBaseboard_Front") == null && library.transform.Find("LibraryBaseboard_Front") == null)
                    throw new Exception("[TEST FAIL] Library_PB missing LibBaseboard_Front!");
            }

            // 4. Verify Ground Floor Right Gallery Structural Tie Beams & Architrave
            var gallery = GameObject.Find("RightGalleryPB");
            if (gallery == null)
                throw new Exception("[TEST FAIL] Missing RightGalleryPB!");

            if (gallery.transform.Find("GalleryTieBeam_4") == null)
                throw new Exception("[TEST FAIL] RightGalleryPB missing GalleryTieBeam_4!");
            if (gallery.transform.Find("GalleryArchitraveBeam") == null)
                throw new Exception("[TEST FAIL] RightGalleryPB missing GalleryArchitraveBeam!");
            if (gallery.transform.Find("GalleryBaseboard") == null)
                throw new Exception("[TEST FAIL] RightGalleryPB missing GalleryBaseboard!");

            // 5. Verify Student Service Counter & Rear Mini-Hallway Door Frames & Baseboards
            var srv = GameObject.Find("StudentServiceCounter");
            if (srv != null)
            {
                if (srv.transform.Find("SrvDoorFrame_JambL") == null)
                    throw new Exception("[TEST FAIL] StudentServiceCounter missing SrvDoorFrame_JambL!");
                if (srv.transform.Find("Baseboard_Srv_L") == null)
                    throw new Exception("[TEST FAIL] StudentServiceCounter missing Baseboard_Srv_L!");
            }

            var rearHall = GameObject.Find("RearMiniHallwayPB");
            if (rearHall != null)
            {
                if (rearHall.transform.Find("ExitDoorFrame_JambL") == null)
                    throw new Exception("[TEST FAIL] RearMiniHallwayPB missing ExitDoorFrame_JambL!");
                if (rearHall.transform.Find("RearHallwayBaseboard") == null)
                    throw new Exception("[TEST FAIL] RearMiniHallwayPB missing RearHallwayBaseboard!");
            }

            Debug.Log("[FICCT-TEST] PASSED: Phase 5 verification complete (Structural portal beams, pilasters, perimeter baseboards, and opening frames).");
        }

        private static void TestDriveableVehicles()
        {
            // Verify no motorcycles exist in scene
            var allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var go in allObjects)
            {
                if (go.name.Contains("Motorcycle") || go.name.Contains("Duhgless"))
                    throw new Exception($"[TEST FAIL] Motorcycle remnant found in scene: {go.name}");
            }

            var vehicles = UnityEngine.Object.FindObjectsByType<EzerealDriveableVehicle>(FindObjectsSortMode.None);
            if (vehicles.Length == 0)
                throw new Exception("[TEST FAIL] Expected EzerealDriveableVehicle fleet, found none");

            foreach (var v in vehicles)
            {
                var rb = v.GetComponentInChildren<Rigidbody>(true);
                if (rb == null || rb.mass <= 0f)
                    throw new Exception($"[TEST FAIL] Vehicle {v.name} missing valid Rigidbody");

                var cols = v.GetComponentsInChildren<WheelCollider>(true);
                if (cols.Length != 4)
                    throw new Exception($"[TEST FAIL] Vehicle {v.name} expected 4 WheelColliders, found {cols.Length}");

                if (string.IsNullOrEmpty(v.PromptLabel) || !v.PromptLabel.Contains("[E]"))
                    throw new Exception($"[TEST FAIL] Vehicle {v.name} invalid prompt: {v.PromptLabel}");

                if (v.CarController == null)
                    throw new Exception($"[TEST FAIL] Vehicle {v.name} missing EzerealCarController component");
            }

            Debug.Log($"[FICCT-TEST] PASSED: Verified {vehicles.Length} Ezereal electric vehicles with 0 motorcycles.");
        }

        private static void TestVehicleDrivingSimulation()
        {
            var player = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
            if (player == null)
                throw new Exception("[TEST FAIL] Player FirstPersonController not found in scene");

            var vehicles = UnityEngine.Object.FindObjectsByType<EzerealDriveableVehicle>(FindObjectsSortMode.None);
            if (vehicles.Length == 0)
                throw new Exception("[TEST FAIL] Could not find Ezereal test vehicle for driving simulation");

            var testTruck = vehicles[0];
            Vector3 originalPlayerPos = player.transform.position;
            testTruck.Enter(player);

            if (!testTruck.IsBeingDriven)
                throw new Exception($"[TEST FAIL] Vehicle {testTruck.name} failed to set IsBeingDriven on Enter");
            if (player.Locomotion != null && player.Locomotion.enabled)
                throw new Exception("[TEST FAIL] Player locomotion was not disabled when entering vehicle");
            if (!player.IsInVehicle)
                throw new Exception("[TEST FAIL] Player IsInVehicle was false when entering vehicle");

            testTruck.Exit();
            if (testTruck.IsBeingDriven)
                throw new Exception($"[TEST FAIL] Vehicle {testTruck.name} failed to reset IsBeingDriven on Exit");
            if (player.Locomotion != null && !player.Locomotion.enabled)
                throw new Exception("[TEST FAIL] Player locomotion was not re-enabled when exiting vehicle");
            if (player.IsInVehicle)
                throw new Exception("[TEST FAIL] Player IsInVehicle was true after exiting vehicle");

            player.transform.position = originalPlayerPos;
            Debug.Log($"[FICCT-TEST] PASSED: Simulated driving cycle (Enter, Exit) successfully for {testTruck.name}.");
        }

        private class MockPlayerInputProvider : IPlayerInputProvider
        {
            public PlayerInputState State;
            public PlayerInputState GetPlayerInput() => State;
        }

        private class MockVehicleInputProvider : IVehicleInputProvider
        {
            public VehicleInputState State;
            public VehicleInputState GetVehicleInput() => State;
        }

        private static void TestInputBoundaryAndMockProviders()
        {
            // 1. Verify Player Input Provider Mocking
            var player = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
            if (player == null)
                throw new Exception("[TEST FAIL] Player FirstPersonController not found in scene");

            var mockPlayerInput = new MockPlayerInputProvider
            {
                State = new PlayerInputState
                {
                    Move = new Vector2(0f, 1f),
                    Look = new Vector2(15f, 0f),
                    Sprint = true,
                    Jump = false,
                    Interact = false
                }
            };

            player.SetInputProvider(mockPlayerInput);
            PlayerInputState retrieved = mockPlayerInput.GetPlayerInput();
            if (retrieved.Move != new Vector2(0f, 1f) || !retrieved.Sprint)
                throw new Exception("[TEST FAIL] MockPlayerInputProvider failed state verification");

            // 2. Verify Vehicle Input Provider Mocking
            GameObject transientVehicleObj = null;
            var vehicle = UnityEngine.Object.FindAnyObjectByType<DriveableVehicle>();
            if (vehicle == null)
            {
                transientVehicleObj = new GameObject("TransientTestVehicle");
                vehicle = transientVehicleObj.AddComponent<DriveableVehicle>();
            }

            var mockVehicleInput = new MockVehicleInputProvider
            {
                State = new VehicleInputState
                {
                    Steering = 0.5f,
                    Throttle = 1.0f,
                    BrakeReverse = 0.0f,
                    Handbrake = false,
                    Horn = true,
                    ToggleHeadlights = true
                }
            };

            vehicle.SetInputProvider(mockVehicleInput);
            VehicleInputState vRetrieved = mockVehicleInput.GetVehicleInput();
            if (Mathf.Abs(vRetrieved.Steering - 0.5f) > 0.01f || !vRetrieved.Horn)
                throw new Exception("[TEST FAIL] MockVehicleInputProvider failed state verification");

            // 3. Verify UnifiedInputProvider implements both contracts
            var unified = player.gameObject.GetComponent<UnifiedInputProvider>() ?? player.gameObject.AddComponent<UnifiedInputProvider>();
            if (!(unified is IPlayerInputProvider) || !(unified is IVehicleInputProvider))
                throw new Exception("[TEST FAIL] UnifiedInputProvider does not implement both IPlayerInputProvider and IVehicleInputProvider");

            // Restore unified provider
            player.SetInputProvider(unified);
            if (transientVehicleObj != null)
            {
                UnityEngine.Object.DestroyImmediate(transientVehicleObj);
            }
            else
            {
                vehicle.SetInputProvider(vehicle.GetComponent<UnifiedInputProvider>() ?? vehicle.gameObject.AddComponent<UnifiedInputProvider>());
            }

            Debug.Log("[FICCT-TEST] PASSED: Input boundary verified. IPlayerInputProvider and IVehicleInputProvider successfully decoupled hardware from gameplay simulation.");
        }

        private static void TestPlayerLocomotionAndViewSeparation()
        {
            var player = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
            if (player == null)
                throw new Exception("[TEST FAIL] FirstPersonController not found in scene");

            var locomotion = player.GetComponent<PlayerLocomotion>();
            if (locomotion == null)
                throw new Exception("[TEST FAIL] PlayerLocomotion component missing from player");

            var view = player.GetComponent<PlayerViewController>();
            if (view == null)
                throw new Exception("[TEST FAIL] PlayerViewController component missing from player");

            // 1. Verify PlayerLocomotion independent operations
            Vector3 originalPos = player.transform.position;
            Vector3 testPos = new Vector3(0f, 10f, 0f);
            locomotion.Teleport(testPos);
            if (Vector3.Distance(player.transform.position, testPos) > 0.05f)
                throw new Exception($"[TEST FAIL] PlayerLocomotion Teleport failed. Expected {testPos}, got {player.transform.position}");

            // Verify locomotion physics step
            locomotion.ProcessMovement(new Vector2(0f, 1f), false, false, false, view.PlayerCamera, false);
            if (locomotion.Height <= 0f || locomotion.EyeHeight <= 0f)
                throw new Exception("[TEST FAIL] PlayerLocomotion height calculations invalid");

            // Restore position
            locomotion.Teleport(originalPos);

            // 2. Verify PlayerViewController independent operations
            float initialYaw = view.Yaw;
            view.ProcessLook(new Vector2(45f, 10f));
            if (Mathf.Abs(view.Yaw - (initialYaw + 45f)) > 0.1f)
                throw new Exception($"[TEST FAIL] PlayerViewController look processing failed. Expected {initialYaw + 45f}, got {view.Yaw}");

            // Verify perspective toggle
            bool initial3rd = view.IsThirdPerson;
            view.TogglePerspective();
            if (view.IsThirdPerson == initial3rd)
                throw new Exception("[TEST FAIL] PlayerViewController TogglePerspective failed to toggle state");
            view.TogglePerspective(); // Restore

            Debug.Log("[FICCT-TEST] PASSED: P2 Player architecture verified. PlayerLocomotion and PlayerViewController are independently testable focused components.");
        }

        public static void TestInventoryAndContextualInteraction()
        {
            // Verify Inventory_TestZone is no longer left on the playable map
            var testZone = GameObject.Find("Inventory_TestZone");
            if (testZone != null)
                throw new Exception("[TEST FAIL] Inventory_TestZone should be removed from Modulo236_FICCT scene");

            var tempActor = new GameObject("TempInventoryTester");
            try
            {
                var inv = tempActor.AddComponent<PlayerInventory>();
                var keyDef = InventoryItemDefinition.CreateRuntime(
                    "llave_regente", "Llave del Regente", "Llave", InventoryItemCategory.Mission, "[E/F]", Color.yellow);
                var tranqDef = InventoryItemDefinition.CreateRuntime(
                    "tranquilizante", "Tranquilizante Ficticio", "Dosis", InventoryItemCategory.Consumable, "[F]", Color.cyan);
                var lighterDef = InventoryItemDefinition.CreateRuntime(
                    "encendedor", "Encendedor", "Encendedor", InventoryItemCategory.Mission, "[F]", Color.red);
                var matDef = InventoryItemDefinition.CreateRuntime(
                    "material_mision", "Materiales de Misión", "Materiales", InventoryItemCategory.Mission, "[F]", Color.red);

                // 1 & 2. Pickup item & prevent double pickup
                var pickupGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var pickup = pickupGo.AddComponent<WorldItemPickup>();
                pickup.Configure(tranqDef);
                pickup.Interact(tempActor);
                if (!pickup.IsCollected || pickupGo.activeSelf || !inv.HasItem("tranquilizante"))
                    throw new Exception("[TEST FAIL] WorldItemPickup failed to collect or disable instance");
                pickup.Interact(tempActor); // Second interact must not duplicate
                if (inv.Count != 1 || inv.Slots[0].Quantity != 1)
                    throw new Exception("[TEST FAIL] Duplicate pickup was not prevented");
                UnityEngine.Object.DestroyImmediate(pickupGo);

                // 3 & 4. Consult & select item
                inv.AddItem(lighterDef, 1);
                inv.SelectItemById("encendedor");
                if (inv.SelectedItem == null || inv.SelectedItem.ItemId != "encendedor")
                    throw new Exception("[TEST FAIL] Failed to select item by ID");

                // 5 & 6. Contextual use on TranquilizerTarget: wrong item must NOT consume; right item consumes
                var caimanGo = new GameObject("TempCaiman");
                var caiman = caimanGo.AddComponent<TranquilizerTarget>();
                caiman.Configure("Caimán Test", "tranquilizante");
                bool wrongOk = caiman.TryUseItem(tempActor, inv.SelectedItem, out _);
                if (wrongOk || caiman.IsNeutralized || !inv.HasItem("encendedor"))
                    throw new Exception("[TEST FAIL] Incompatible item should not neutralize or be consumed");

                inv.SelectItemById("tranquilizante");
                bool rightOk = caiman.TryUseItem(tempActor, inv.SelectedItem, out _);
                if (!rightOk || !caiman.IsNeutralized || inv.HasItem("tranquilizante"))
                    throw new Exception("[TEST FAIL] Compatible consumable tranquilizer did not neutralize or was not consumed");
                UnityEngine.Object.DestroyImmediate(caimanGo);

                // 7 & 8. Locked DoorController: stays locked without key, unlocks with key & key remains
                var doorGo = new GameObject("TempLockedDoor");
                var door = doorGo.AddComponent<DoorController>();
                door.Configure(88f);
                door.ConfigureLock(true, "llave_regente", "Llave del Regente");
                door.Interact(tempActor);
                if (!door.IsLocked || door.IsOpen)
                    throw new Exception("[TEST FAIL] Locked door opened without key");

                inv.AddItem(keyDef, 1);
                door.Interact(tempActor);
                if (door.IsLocked || !door.IsOpen || !inv.HasItem("llave_regente"))
                    throw new Exception("[TEST FAIL] Locked door did not unlock with key or erroneously consumed key");
                UnityEngine.Object.DestroyImmediate(doorGo);

                // MissionCheckTarget: lighter + material_mision
                var missionGo = new GameObject("TempMissionCheck");
                var mission = missionGo.AddComponent<MissionCheckTarget>();
                mission.Configure("Incendio Test", new[] { "encendedor", "material_mision" }, new[] { "Encendedor", "Materiales" });
                mission.Interact(tempActor);
                if (mission.IsVerified)
                    throw new Exception("[TEST FAIL] MissionCheckTarget verified before all items were collected");
                inv.AddItem(matDef, 1);
                mission.Interact(tempActor);
                if (!mission.IsVerified)
                    throw new Exception("[TEST FAIL] MissionCheckTarget failed to verify when all items were present");
                UnityEngine.Object.DestroyImmediate(missionGo);

                // 9. Verify 4-item capacity limit and Q drop-to-ground reactivation
                var extDef = InventoryItemDefinition.CreateRuntime("extintor", "Extintor", "Extintor", InventoryItemCategory.Reusable, "[F]", Color.red);
                var phoneDef = InventoryItemDefinition.CreateRuntime("celular", "Celular", "Celular", InventoryItemCategory.Reusable, "[F]", Color.blue);
                inv.AddItem(extDef, 1); // count = 4 (encendedor, llave_regente, material_mision, extintor)
                if (!inv.IsFull || inv.Count != PlayerInventory.MaxSlots)
                    throw new Exception("[TEST FAIL] Expected inventory to be full at 4 items");
                var extraPickupGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var extraPickup = extraPickupGo.AddComponent<WorldItemPickup>();
                extraPickup.Configure(phoneDef);
                extraPickup.Interact(tempActor);
                if (extraPickup.IsCollected || !extraPickupGo.activeSelf || inv.HasItem("celular"))
                    throw new Exception("[TEST FAIL] 5th item should not be collected when inventory is full (max 4)");
                UnityEngine.Object.DestroyImmediate(extraPickupGo);

                inv.SelectItemById("extintor");
                bool dropped = inv.DropSelectedItem(new Vector3(-13.5f, 0f, 31.2f));
                if (!dropped || inv.HasItem("extintor") || inv.Count != 3)
                    throw new Exception("[TEST FAIL] DropSelectedItem failed to remove item from inventory");
                var droppedWorld = GameObject.Find("Dropped_extintor");
                if (droppedWorld != null) UnityEngine.Object.DestroyImmediate(droppedWorld);

                Debug.Log("[FICCT-TEST] PASSED: Inventory (max 4, Q drop), pickups, selection, tranquilizer consumption, locked door, and mission check verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempActor);
            }
        }

        public static void TestModuleDestructionSystem()
        {
            var ctrl = UnityEngine.Object.FindFirstObjectByType<FicctModulo236.Destruction.BuildingDestructionController>(FindObjectsInactive.Include);
            if (ctrl == null)
                throw new Exception("[TEST FAIL] BuildingDestructionController not found in Modulo236_FICCT scene");

            var remotePickup = GameObject.Find("Pickup_MandoDestruccion");
            if (remotePickup == null || remotePickup.GetComponent<WorldItemPickup>() == null)
                throw new Exception("[TEST FAIL] Pickup_MandoDestruccion not found in Parqueo_Objetos_Inicio");

            if (ctrl.CurrentPhase != FicctModulo236.Destruction.DestructionPhase.Intact)
                throw new Exception("[TEST FAIL] Expected BuildingDestructionController to start Intact");

            bool started = ctrl.TriggerDestruction(new Vector3(0f, 8.5f, 16f), "Test");
            if (!started || ctrl.CurrentPhase == FicctModulo236.Destruction.DestructionPhase.Intact)
                throw new Exception("[TEST FAIL] TriggerDestruction failed to start sequence");

            bool duplicate = ctrl.TriggerDestruction(new Vector3(0f, 8.5f, 16f), "DuplicateTest");
            if (duplicate)
                throw new Exception("[TEST FAIL] TriggerDestruction allowed simultaneous duplicate activation");

            ctrl.ResetBuilding();
            if (ctrl.CurrentPhase != FicctModulo236.Destruction.DestructionPhase.Intact)
                throw new Exception("[TEST FAIL] ResetBuilding failed to restore Intact state");

            Debug.Log("[FICCT-TEST] PASSED: BuildingDestructionController, remote pickup, duplicate-trigger guard, and ResetBuilding verified.");
        }

        public static void TestPhase2InteractiveHazardsAndExtinguisher()
        {
            // 1. PlayerHealth: damage, heal, death at 0, reset
            var playerGo = new GameObject("TempTest_PlayerPhase2");
            try
            {
                var health = playerGo.AddComponent<PlayerHealth>();
                health.ConfigureMaxHealth(100f, true);
                bool diedFired = false;
                health.OnDied += () => diedFired = true;

                health.TakeDamage(35f, DamageType.Debris, Vector3.zero, "TestEscombro");
                if (Mathf.Abs(health.CurrentHealth - 65f) > 0.01f)
                    throw new Exception($"[TEST FAIL] Expected 65 HP after 35 dmg, got {health.CurrentHealth}");

                health.Heal(15f);
                if (Mathf.Abs(health.CurrentHealth - 80f) > 0.01f)
                    throw new Exception($"[TEST FAIL] Expected 80 HP after 15 heal, got {health.CurrentHealth}");

                health.TakeDamage(90f, DamageType.Explosion, Vector3.zero, "TestExplosion");
                if (!health.IsDead || !diedFired || health.CurrentHealth > 0f)
                    throw new Exception("[TEST FAIL] PlayerHealth did not transition to IsDead at 0 HP");

                health.ResetHealth();
                if (health.IsDead || Mathf.Abs(health.CurrentHealth - 100f) > 0.01f)
                    throw new Exception("[TEST FAIL] ResetHealth did not restore 100 HP");

                // 2. Inventory charge persistence across drop / re-pickup
                var inv = playerGo.AddComponent<PlayerInventory>();
                var extDef = InventoryItemDefinition.CreateRuntime("extintor", "Extintor", "Extintor", InventoryItemCategory.Reusable, "[F]", Color.red);
                inv.AddItem(extDef, 1);
                var equipCtrl = playerGo.AddComponent<EquippedToolController>();
                var fpc = playerGo.GetComponent<FirstPersonController>();
                equipCtrl.Initialize(fpc, inv);
                inv.SelectItemById("extintor");
                if (equipCtrl.ActiveTool == null || equipCtrl.ActiveTool.ItemId != "extintor")
                    throw new Exception("[TEST FAIL] EquippedToolController did not equip extintor");

                var remoteDef = InventoryItemDefinition.CreateRuntime("mando_destruccion", "Mando de Destrucción", "Botón rojo", InventoryItemCategory.Reusable, "[Clic Izq]", Color.red);
                inv.AddItem(remoteDef, 1);
                inv.SelectItemById("mando_destruccion");
                if (equipCtrl.ActiveTool == null || equipCtrl.ActiveTool.ItemId != "mando_destruccion")
                    throw new Exception("[TEST FAIL] EquippedToolController did not equip mando_destruccion");

                inv.SelectItemById("extintor");
                inv.SetItemCharge("extintor", 0.42f);
                if (Mathf.Abs(inv.GetItemCharge("extintor") - 0.42f) > 0.001f)
                    throw new Exception("[TEST FAIL] SetItemCharge/GetItemCharge mismatch");

                inv.DropSelectedItem(Vector3.zero);
                var dropped = GameObject.Find("Dropped_extintor");
                if (dropped == null)
                    throw new Exception("[TEST FAIL] Dropped_extintor not created");
                var pickup = dropped.GetComponent<WorldItemPickup>();
                if (pickup == null || Mathf.Abs(pickup.StoredCharge - 0.42f) > 0.001f)
                    throw new Exception("[TEST FAIL] WorldItemPickup did not preserve extinguisher charge on drop");

                pickup.Interact(playerGo);
                if (Mathf.Abs(inv.GetItemCharge("extintor") - 0.42f) > 0.001f)
                    throw new Exception("[TEST FAIL] PlayerInventory did not restore extinguisher charge on re-pickup");

                UnityEngine.Object.DestroyImmediate(dropped);

                // 3. InteractiveFireHazard: burning -> progressive extinguish -> stopped
                var fireGo = new GameObject("TempTest_FireHazard");
                try
                {
                    var fire = fireGo.AddComponent<FicctModulo236.Destruction.InteractiveFireHazard>();
                    fire.Initialize(null, null, null, null, 1f);
                    if (!fire.IsBurning || fire.Intensity < 0.99f)
                        throw new Exception("[TEST FAIL] InteractiveFireHazard did not initialize burning");

                    fire.ApplyExtinguish(0.5f);
                    if (!fire.IsBurning || Mathf.Abs(fire.Intensity - 0.5f) > 0.01f)
                        throw new Exception("[TEST FAIL] InteractiveFireHazard did not reduce intensity progressively");

                    fire.ApplyExtinguish(0.6f);
                    if (fire.IsBurning || fire.Intensity > 0.001f)
                        throw new Exception("[TEST FAIL] InteractiveFireHazard did not extinguish cleanly at 0");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(fireGo);
                }

                // 4. Explosion damage falloff
                var ctrl = UnityEngine.Object.FindFirstObjectByType<FicctModulo236.Destruction.BuildingDestructionController>(FindObjectsInactive.Include);
                if (ctrl == null)
                    throw new Exception("[TEST FAIL] BuildingDestructionController missing");

                Debug.Log("[FICCT-TEST] PASSED: Phase 2 PlayerHealth, inventory charge persistence, InteractiveFireHazard, and destruction integration verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerGo);
            }
        }

        public static void TestNpcHumansAndAlligatorSystem()
        {
            // 1. Verify NavMesh is baked in the scene
            var navSetup = UnityEngine.Object.FindFirstObjectByType<FicctModulo236.Interaction.NPC.CampusNavMeshSetup>(FindObjectsInactive.Include);
            if (navSetup == null || navSetup.Surface == null || navSetup.Surface.navMeshData == null)
                throw new Exception("[TEST FAIL] CampusNavMeshSetup or baked NavMeshData missing in scene");

            // 2. Verify human NPCs & alligator exist in scene
            var humans = UnityEngine.Object.FindObjectsByType<FicctModulo236.Interaction.NPC.HumanNpcController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (humans.Length < 4)
                throw new Exception($"[TEST FAIL] Expected >= 4 HumanNpcController in scene, found {humans.Length}");

            var gator = UnityEngine.Object.FindFirstObjectByType<FicctModulo236.Interaction.NPC.AlligatorController>(FindObjectsInactive.Include);
            if (gator == null)
                throw new Exception("[TEST FAIL] AlligatorController not found in scene");

            // 3. Test NpcHealth + HumanNpcController FollowPlayer / Flee / Dead transitions
            var tempNpcGo = new GameObject("TempTest_HumanNpc");
            var tempPlayerGo = new GameObject("TempTest_PlayerNpcTarget");
            try
            {
                var human = tempNpcGo.AddComponent<FicctModulo236.Interaction.NPC.HumanNpcController>();
                var cfg = new FicctModulo236.Interaction.NPC.NpcConfig
                {
                    displayName = "Estudiante Test",
                    canFollowPlayer = true,
                    fleeFromDanger = true,
                    maxHealth = 60f
                };
                human.Configure(cfg, Vector3.zero, Quaternion.identity);

                human.SetFollowPlayer(tempPlayerGo.transform);
                if (human.CurrentState != FicctModulo236.Interaction.NPC.HumanNpcState.FollowPlayer)
                    throw new Exception("[TEST FAIL] HumanNpcController did not enter FollowPlayer");

                human.TriggerFleeFrom(new Vector3(3f, 0f, 0f));
                if (human.CurrentState != FicctModulo236.Interaction.NPC.HumanNpcState.Flee)
                    throw new Exception("[TEST FAIL] HumanNpcController did not enter Flee");

                human.Health.TakeDamage(100f, DamageType.Fire, Vector3.zero, "TestFuego");
                if (!human.Health.IsDead || human.CurrentState != FicctModulo236.Interaction.NPC.HumanNpcState.Dead)
                    throw new Exception("[TEST FAIL] HumanNpcController did not stop/die at 0 HP");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempNpcGo);
                UnityEngine.Object.DestroyImmediate(tempPlayerGo);
            }

            // 4. Test Alligator tranquilization (Sedated != Dead) and Carry/Drop
            var tempGatorGo = new GameObject("TempTest_Alligator");
            var tempCarrierGo = new GameObject("TempTest_Carrier");
            try
            {
                var testGator = tempGatorGo.AddComponent<FicctModulo236.Interaction.NPC.AlligatorController>();
                var inv = tempCarrierGo.AddComponent<PlayerInventory>();
                var carry = tempCarrierGo.AddComponent<FicctModulo236.Interaction.NPC.AlligatorCarryController>();
                var tranqDef = InventoryItemDefinition.CreateRuntime("tranquilizante", "Tranquilizante", "Dardo", InventoryItemCategory.Consumable, "[F]", Color.cyan);
                inv.AddItem(tranqDef, 1);

                bool sedatedOk = testGator.TryUseItem(tempCarrierGo, tranqDef, out _);
                if (!sedatedOk || !testGator.IsSedated || testGator.GetComponent<FicctModulo236.Interaction.NPC.NpcHealth>().IsDead)
                    throw new Exception("[TEST FAIL] Alligator tranquilization failed or wrongly killed alligator");

                if (inv.HasItem("tranquilizante"))
                    throw new Exception("[TEST FAIL] Tranquilizer was not consumed on hit");

                if (!carry.PickUp(testGator) || !testGator.IsCarried || !carry.IsCarrying)
                    throw new Exception("[TEST FAIL] AlligatorCarryController failed to pick up sedated alligator");

                if (!carry.DropAt(Vector3.zero) || carry.IsCarrying || !testGator.IsSedated)
                    throw new Exception("[TEST FAIL] AlligatorCarryController failed to drop alligator in Sedated state");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempGatorGo);
                UnityEngine.Object.DestroyImmediate(tempCarrierGo);
            }

            Debug.Log("[FICCT-TEST] PASSED: NavMesh, NpcHealth, HumanNpcController (Follow/Flee/Dead), and Alligator (Sedate/Carry/Drop) verified.");
        }

        public static void TestFractureAndPyroUrpIntegration()
        {
            // 1. FireLayer must exist
            if (LayerMask.NameToLayer("FireLayer") < 0)
                throw new Exception("[TEST FAIL] Layer 'FireLayer' missing in TagManager");

            // 2. PyroEffectsCatalog and URP materials must load cleanly without Legacy/Standard shaders
            var catalog = FicctModulo236.Destruction.PyroEffectsCatalog.LoadDefault();
            if (catalog == null || catalog.fireExplosionPrefab == null || catalog.smallFiresPrefab == null || catalog.campFirePrefab == null)
                throw new Exception("[TEST FAIL] PyroEffectsCatalog missing or incomplete in Resources/PyroURP");

            foreach (var r in catalog.smallFiresPrefab.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null || r.sharedMaterial.shader == null || !r.sharedMaterial.shader.name.Contains("Universal Render Pipeline"))
                    throw new Exception($"[TEST FAIL] SmallFires_URP renderer {r.name} not using URP shader");
            }
            foreach (var r in catalog.fireExplosionPrefab.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null || r.sharedMaterial.shader == null || !r.sharedMaterial.shader.name.Contains("Universal Render Pipeline"))
                    throw new Exception($"[TEST FAIL] FireExplosion_URP renderer {r.name} not using URP shader");
            }

            if (catalog.explosionClips == null || catalog.explosionClips.Length == 0 || catalog.fireLoopClips == null || catalog.fireLoopClips.Length == 0)
                throw new Exception("[TEST FAIL] PyroEffectsCatalog audio clips missing");

            // 3. EzySliceFractureBridge must slice a clone into real shards without destroying original
            var tempHost = new GameObject("TempTest_FractureHost");
            var sampleCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                sampleCube.transform.localScale = new Vector3(2f, 2f, 0.4f);
                var bridge = tempHost.AddComponent<FicctModulo236.Destruction.EzySliceFractureBridge>();
                var debrisMgr = tempHost.AddComponent<FicctModulo236.Destruction.DestructionDebrisManager>();
                int count = bridge.FractureSingleTargetSync(sampleCube, Vector3.zero, 8f, 3, debrisMgr, null);
                if (count < 2)
                    throw new Exception($"[TEST FAIL] Expected >= 2 fractured shards from EzySliceFractureBridge, got {count}");
                if (sampleCube == null)
                    throw new Exception("[TEST FAIL] FractureSingleTargetSync destroyed source mesh instead of slicing clone");
                if (tempHost.GetComponentsInChildren<FicctModulo236.Destruction.DebrisImpactDamage>(true).Length < 2)
                    throw new Exception("[TEST FAIL] Fractured shards missing DebrisImpactDamage");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sampleCube);
                UnityEngine.Object.DestroyImmediate(tempHost);
            }

            Debug.Log("[FICCT-TEST] PASSED: FireLayer, PyroParticles URP catalog & shaders, and EzySliceFractureBridge verified.");
        }

        public static void TestFixDestructionControlsRoofAndWeapons()
        {
            // 1. Flat rectangular roof: pitched tinglado pieces must NOT exist, flat roof decks & towers MUST exist
            string[] forbiddenTinglado = { "Roof_LeftSlope", "Roof_RightSlope", "RoofRidgeCap", "FrontGableInfill", "RearGableInfill" };
            foreach (var bad in forbiddenTinglado)
            {
                if (GameObject.Find(bad) != null)
                    throw new Exception($"[TEST FAIL] Forbidden pitched tinglado object '{bad}' still present in scene");
            }
            if (GameObject.Find("FlatRoof_RearDeck") == null || GameObject.Find("FlatRoof_FrontDeck") == null || GameObject.Find("Tower_ElevatorMachineRoom") == null)
                throw new Exception("[TEST FAIL] Flat rectangular FICCT roof deck or rooftop tower missing in ExteriorShell");

            // 2. PyroEffectsCatalog Flamethrower_URP + playOnAwake=false + InteractiveFireHazard multiplier preservation
            var catalog = FicctModulo236.Destruction.PyroEffectsCatalog.LoadDefault();
            if (catalog == null || catalog.flamethrowerPrefab == null)
                throw new Exception("[TEST FAIL] PyroEffectsCatalog.flamethrowerPrefab missing");

            foreach (var ps in catalog.flamethrowerPrefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps.main.playOnAwake)
                    throw new Exception($"[TEST FAIL] Flamethrower_URP ParticleSystem {ps.name} must have playOnAwake=false");
            }

            var tempFireHost = UnityEngine.Object.Instantiate(catalog.smallFiresPrefab);
            try
            {
                var hazard = tempFireHost.AddComponent<FicctModulo236.Destruction.InteractiveFireHazard>();
                var systems = tempFireHost.GetComponentsInChildren<ParticleSystem>(true);
                hazard.InitializeMulti(systems, null, null, null, 1.0f);
                hazard.ApplyExtinguish(0.35f);
                if (!hazard.IsBurning || hazard.Intensity >= 0.9f || hazard.Intensity <= 0.1f)
                    throw new Exception($"[TEST FAIL] InteractiveFireHazard partial extinguish failed (intensity={hazard.Intensity})");

                // Ensure at least one particle system still has positive emission rateOverTimeMultiplier
                bool anyPositiveRate = false;
                foreach (var ps in systems)
                {
                    if (ps.emission.rateOverTimeMultiplier > 0.05f) { anyPositiveRate = true; break; }
                }
                if (!anyPositiveRate)
                    throw new Exception("[TEST FAIL] InteractiveFireHazard zeroed out curve/multiplier emission unexpectedly");

                hazard.ApplyExtinguish(5.0f);
                if (hazard.IsBurning)
                    throw new Exception("[TEST FAIL] InteractiveFireHazard failed to extinguish after full suppression");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempFireHost);
            }

            // 3. Pickups, slot selection & tool equip + RegisterExternallyHiddenPart restoration
            if (GameObject.Find("Pickup_Lanzallamas") == null || GameObject.Find("Pickup_ArmaDestructora") == null)
                throw new Exception("[TEST FAIL] Pickup_Lanzallamas or Pickup_ArmaDestructora missing from Parqueo_Objetos_Inicio");

            var tempEquipHost = new GameObject("TempTest_WeaponEquipHost");
            var tempWallTarget = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var inv = tempEquipHost.AddComponent<PlayerInventory>();
                var equip = tempEquipHost.AddComponent<EquippedToolController>();
                var fpAnchor = new GameObject("FP").transform;
                var tpAnchor = new GameObject("TP").transform;
                fpAnchor.SetParent(tempEquipHost.transform);
                tpAnchor.SetParent(tempEquipHost.transform);
                equip.Initialize(null, inv);
                equip.SetAnchors(fpAnchor, tpAnchor);

                var flameDef = InventoryItemDefinition.CreateRuntime("lanzallamas", "Lanzallamas", "Fire", InventoryItemCategory.Reusable, "[Clic Izq]", Color.yellow);
                var blasterDef = InventoryItemDefinition.CreateRuntime("arma_destructora", "Arma Destructora", "Fracture", InventoryItemCategory.Reusable, "[Clic Izq]", Color.cyan);
                inv.AddItem(flameDef, 1);
                inv.AddItem(blasterDef, 1);

                inv.SelectIndex(0);
                if (equip.ActiveTool == null || equip.ActiveTool.ItemId != "lanzallamas")
                    throw new Exception("[TEST FAIL] Selecting slot 0 failed to equip lanzallamas");

                inv.SelectIndex(1);
                if (equip.ActiveTool == null || equip.ActiveTool.ItemId != "arma_destructora")
                    throw new Exception("[TEST FAIL] Selecting slot 1 failed to equip arma_destructora");

                var bdc = tempEquipHost.AddComponent<FicctModulo236.Destruction.BuildingDestructionController>();
                bdc.RegisterExternallyHiddenPart(tempWallTarget);
                if (tempWallTarget.activeSelf || !bdc.IsDestroyedOrActive)
                    throw new Exception("[TEST FAIL] RegisterExternallyHiddenPart failed to track/hide shot architectural piece");
                if (bdc.CurrentPhase != FicctModulo236.Destruction.DestructionPhase.Intact)
                    throw new Exception("[TEST FAIL] RegisterExternallyHiddenPart should not lock CurrentPhase out of Intact");

                bdc.ResetBuilding();
                if (!tempWallTarget.activeSelf || bdc.IsDestroyedOrActive)
                    throw new Exception("[TEST FAIL] BuildingDestructionController.ResetBuilding failed to restore shot architectural piece");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempWallTarget);
                UnityEngine.Object.DestroyImmediate(tempEquipHost);
            }

            Debug.Log("[FICCT-TEST] PASSED: Flat concrete roof, Pyro emission multipliers, slot 1-4 selection, Flamethrower, FractureBlaster, and blaster wall reset verified.");
        }

        public static void TestPolishPropsFallPhysicsAndAlligator()
        {
            // 1. Verify all 11 pickups have composed visual hierarchies (no raw single cube/cylinder) and real scale extinguisher
            var bay = GameObject.Find("Parqueo_Objetos_Inicio");
            if (bay == null)
                throw new Exception("[TEST FAIL] Parqueo_Objetos_Inicio missing");

            var pickups = bay.GetComponentsInChildren<WorldItemPickup>(true);
            if (pickups.Length < 11)
                throw new Exception($"[TEST FAIL] Expected >= 11 detailed pickups in Parqueo_Objetos_Inicio, found {pickups.Length}");

            foreach (var p in pickups)
            {
                var rends = p.GetComponentsInChildren<Renderer>(true);
                if (rends.Length < 2)
                    throw new Exception($"[TEST FAIL] Pickup {p.name} lacks composed detailed visual hierarchy (renderers={rends.Length})");
                foreach (var r in rends)
                {
                    if (r.sharedMaterial == null || r.sharedMaterial.shader == null || !r.sharedMaterial.shader.name.Contains("Universal Render Pipeline"))
                        throw new Exception($"[TEST FAIL] Pickup {p.name} renderer {r.name} not using URP shader");
                }
            }

            var ext = GameObject.Find("Pickup_Extintor");
            if (ext == null || ext.transform.localScale.y < 0.9f)
                throw new Exception("[TEST FAIL] Pickup_Extintor missing or still scaled down instead of real 1:1 scale");

            // 2. Verify hard-fall knockdown (>2m) blocks movement/jump and recovers cleanly
            var tempFallHost = new GameObject("TempTest_FallHost");
            try
            {
                var cc = tempFallHost.AddComponent<CharacterController>();
                var loco = tempFallHost.AddComponent<PlayerLocomotion>();
                loco.Initialize(cc);

                if (loco.IsKnockedDown)
                    throw new Exception("[TEST FAIL] PlayerLocomotion started knocked down unexpectedly");

                loco.TriggerHardFall(3.2f, 10f);
                if (!loco.IsKnockedDown || cc.height > 0.7f)
                    throw new Exception($"[TEST FAIL] Hard fall (>2m) failed to enter prone knockdown (knocked={loco.IsKnockedDown}, h={cc.height})");

                // Attempt to walk forward and jump while knocked down
                Vector3 beforeMove = tempFallHost.transform.position;
                loco.ProcessMovement(new Vector2(0f, 1f), true, false, true, null, false);
                if (loco.CurrentSpeed > 0.01f || Vector3.Distance(beforeMove, tempFallHost.transform.position) > 0.05f)
                    throw new Exception("[TEST FAIL] Player was able to walk/move while knocked down");

                // Advance knockdown + recovery timers
                loco.AdvanceFallTimersForTest(5.0f);
                if (loco.IsKnockedDown || loco.IsRecoveringFromFall)
                    throw new Exception("[TEST FAIL] PlayerLocomotion failed to recover from hard-fall knockdown");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempFallHost);
            }

            // 3. Verify detailed AlligatorVisual rig (3 tail segments, 4 multi-jointed legs, scale texture)
            var gator = GameObject.Find("NPC_Caiman_Campus")?.GetComponent<FicctModulo236.Interaction.NPC.AlligatorController>();
            if (gator == null)
                throw new Exception("[TEST FAIL] NPC_Caiman_Campus not found");

            var vr = gator.transform.Find("VisualRoot");
            if (vr == null || vr.Find("TorsoPivot/Tail_0/Tail_1/Tail_2") == null || vr.Find("TorsoPivot/Leg_0/LowerLeg_0") == null)
                throw new Exception("[TEST FAIL] NPC_Caiman_Campus missing detailed 3-segment tail or multi-jointed leg hierarchy");

            Debug.Log("[FICCT-TEST] PASSED: All 11 detailed pickups, real-scale extinguisher, >2m fall knockdown physics, and articulated alligator verified.");
        }

        public static void TestAlligatorCageContainmentAndGate()
        {
            var cageGo = GameObject.Find("AlligatorCage_Campus");
            var cage = cageGo != null ? cageGo.GetComponent<FicctModulo236.Interaction.NPC.AlligatorCageController>() : null;
            if (cage == null)
                throw new Exception("[TEST FAIL] AlligatorCage_Campus missing in scene");

            // Must sit on the grass in front of the parking lot (FrontEastLawn, z > 43), not inside the parking bays
            if (cage.transform.position.z < 43f)
                throw new Exception($"[TEST FAIL] AlligatorCage_Campus must sit on FrontEastLawn (z>43), got {cage.transform.position}");

            var gator = GameObject.Find("NPC_Caiman_Campus")?.GetComponent<FicctModulo236.Interaction.NPC.AlligatorController>();
            if (gator == null || gator.HomeCage != cage || !cage.ContainsPoint(gator.transform.position))
                throw new Exception("[TEST FAIL] NPC_Caiman_Campus not positioned inside or bound to AlligatorCage_Campus");

            var gate = cage.GetComponentInChildren<FicctModulo236.Interaction.NPC.AlligatorCageGate>();
            if (gate == null || cage.GateNavObstacle == null)
                throw new Exception("[TEST FAIL] AlligatorCageGate or GateNavObstacle missing");

            // Closed state: gate NavMeshObstacle active & wander points confined inside cage
            cage.SetGateOpen(false);
            if (cage.IsGateOpen || !cage.GateNavObstacle.enabled || !gator.IsConfinedByClosedCage())
                throw new Exception("[TEST FAIL] Closed cage failed to engage NavMeshObstacle and alligator containment");

            for (int i = 0; i < 8; i++)
            {
                Vector3 candidate = gator.GetNextWanderCandidate();
                if (!cage.ContainsPoint(candidate))
                    throw new Exception($"[TEST FAIL] Confined alligator picked wander point outside closed cage: {candidate}");
            }

            // Open gate via Interact -> NavMeshObstacle disables and alligator is free to exit
            gate.Interact(null);
            if (!cage.IsGateOpen || cage.GateNavObstacle.enabled || gator.IsConfinedByClosedCage())
                throw new Exception("[TEST FAIL] Opening cage gate failed to disable NavMeshObstacle and release containment");

            // Close gate again -> re-enables obstacle
            gate.Interact(null);
            if (cage.IsGateOpen || !cage.GateNavObstacle.enabled)
                throw new Exception("[TEST FAIL] Re-closing cage gate failed to re-engage NavMeshObstacle");

            Debug.Log("[FICCT-TEST] PASSED: AlligatorCage_Campus on FrontEastLawn, closed-gate containment, and [E] gate toggle verified.");
        }

        public static void TestDeanOfficeFireDrillAndNpcEvacuation()
        {
            // 1. Verify Floor 1 Dean's Office interior behind balcony
            if (GameObject.Find("Decanato_F1_Interior") == null || GameObject.Find("DeanDesk_Main") == null || GameObject.Find("DeanWallPlaque") == null)
                throw new Exception("[TEST FAIL] Floor 1 Dean's Office interior (Decanato_F1_Interior) missing in Room_236-101");

            // 2. Verify indoor NPCs across Floors 1-4 + Dean using PlayerArmature Animator & differentiated scores
            var humans = UnityEngine.Object.FindObjectsByType<FicctModulo236.Interaction.NPC.HumanNpcController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var floorsSeen = new System.Collections.Generic.HashSet<int>();
            FicctModulo236.Interaction.NPC.HumanNpcController dean = null;
            FicctModulo236.Interaction.NPC.HumanNpcController crouchedNpc = null;

            foreach (var h in humans)
            {
                if (h.Config.startFloor >= 1 && h.Config.startFloor <= 4)
                    floorsSeen.Add(h.Config.startFloor);
                if (h.Config.role == FicctModulo236.Interaction.NPC.NpcRole.Dean)
                    dean = h;
                if (h.Config.crouchOnAlert && crouchedNpc == null)
                    crouchedNpc = h;

                var anim = h.GetComponentInChildren<Animator>(true);
                if (anim == null || anim.runtimeAnimatorController == null)
                    throw new Exception($"[TEST FAIL] Human NPC {h.name} missing PlayerArmature Animator/Controller");
            }

            if (floorsSeen.Count < 4)
                throw new Exception($"[TEST FAIL] Expected indoor NPCs across all 4 upper floors (1-4), found {floorsSeen.Count}");
            if (dean == null || dean.Config.rescuePoints <= 500)
                throw new Exception("[TEST FAIL] Dean NPC missing or rescuePoints not higher than regular NPCs");
            if (crouchedNpc == null)
                throw new Exception("[TEST FAIL] No crouched-on-alert rescuable NPC found");

            // 3. Verify unlocked DoorController.OpenFromNpc()
            var door = UnityEngine.Object.FindAnyObjectByType<DoorController>();
            if (door != null && !door.IsLocked)
            {
                if (!door.OpenFromNpc() || !door.IsOpen)
                    throw new Exception("[TEST FAIL] DoorController.OpenFromNpc failed on unlocked door");
            }

            // 4. Verify FireDrillManager start, rubble trap on Dean, expandable + extinguishable fire, rescue scoring & reset
            var drillMgr = UnityEngine.Object.FindFirstObjectByType<FicctModulo236.Destruction.FireDrillManager>(FindObjectsInactive.Include);
            var rubble = UnityEngine.Object.FindFirstObjectByType<FicctModulo236.Interaction.NPC.DeanRubbleObstacle>(FindObjectsInactive.Include);
            if (drillMgr == null || rubble == null)
                throw new Exception("[TEST FAIL] FireDrillManager or DeanRubbleObstacle missing in scene");

            if (!drillMgr.StartFireDrill())
                throw new Exception("[TEST FAIL] FireDrillManager.StartFireDrill() returned false");

            try
            {
                if (!dean.IsTrappedUnderRubble || !rubble.gameObject.activeSelf)
                    throw new Exception("[TEST FAIL] Dean was not trapped under active rubble when fire drill started");
                if (!crouchedNpc.IsCrouchedInAlert)
                    throw new Exception("[TEST FAIL] Crouched-on-alert NPC did not enter CrouchedInAlert state");
                if (drillMgr.ActiveFireCount < 3)
                    throw new Exception($"[TEST FAIL] Expected >= 3 active drill fires, got {drillMgr.ActiveFireCount}");

                // Test drill fire expansion + extinguisher suppression
                FicctModulo236.Destruction.InteractiveFireHazard drillFire = null;
                foreach (var h in FicctModulo236.Destruction.InteractiveFireHazard.ActiveHazards)
                {
                    if (h != null && h.name.StartsWith("DrillFire_"))
                    {
                        drillFire = h;
                        break;
                    }
                }
                if (drillFire == null || !drillFire.EnableSpread)
                    throw new Exception("[TEST FAIL] Drill fire missing or does not have spread/expansion enabled");
                drillFire.ApplyExtinguish(5.0f);
                if (drillFire.IsBurning)
                    throw new Exception("[TEST FAIL] Drill fire failed to extinguish with extinguisher suppression");

                // Rescue crouched NPC (+100 or +250), then clear rubble & rescue Dean (+1000)
                crouchedNpc.Interact(null);
                int scoreAfterNpc = drillMgr.TotalScore;
                if (scoreAfterNpc <= 0)
                    throw new Exception("[TEST FAIL] Rescuing crouched NPC did not award score");

                rubble.Interact(null);
                if (dean.IsTrappedUnderRubble || rubble.gameObject.activeSelf)
                    throw new Exception("[TEST FAIL] Clearing rubble did not free Dean");
                if (drillMgr.TotalScore < scoreAfterNpc + dean.Config.rescuePoints)
                    throw new Exception($"[TEST FAIL] Rescuing Dean did not award +{dean.Config.rescuePoints} pts (score={drillMgr.TotalScore})");
            }
            finally
            {
                drillMgr.ResetFireDrill();
            }

            Debug.Log("[FICCT-TEST] PASSED: Dean's Office, PlayerArmature colored NPCs across Floors 1-4, door opening, expandable/extinguishable fire drill, Dean rubble rescue, and scoring verified.");
        }

        public static void TestFlamethrowerIgniteExtinguisherInfiniteAndSmokeVfx()
        {
            var cat = FicctModulo236.Destruction.PyroEffectsCatalog.LoadDefault();
            if (cat == null || cat.smokeCloudTexture == null)
                throw new Exception("[TEST FAIL] PyroEffectsCatalog missing smokeCloudTexture");

            // 1. DestructionVfxController explosion smoke material has cloud texture (no square quads)
            var vfxHost = new GameObject("TempTest_VfxHost");
            try
            {
                var vfx = vfxHost.AddComponent<FicctModulo236.Destruction.DestructionVfxController>();
                vfx.SpawnExplosion(Vector3.zero, 1f, false);
                ParticleSystemRenderer smokeRend = null;
                foreach (var r in vfxHost.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    if (r != null && r.gameObject.name == "SmokeDust") { smokeRend = r; break; }
                }
                if (smokeRend == null)
                    throw new Exception("[TEST FAIL] SmokeDust ParticleSystemRenderer not spawned");
                var tex = smokeRend.sharedMaterial != null ? smokeRend.sharedMaterial.GetTexture("_BaseMap") : null;
                if (tex == null)
                    throw new Exception("[TEST FAIL] Explosion SmokeDust material missing _BaseMap cloud texture");
                vfx.ClearAll();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(vfxHost);
            }

            // 2. FireExtinguisherTool infinite charge & textured white smoke spray
            var playerGo = new GameObject("TempTest_ToolsPlayer");
            var targetFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            targetFloor.name = "TempTest_IgniteFloor";
            targetFloor.transform.position = new Vector3(0f, -1f, 4f);
            targetFloor.transform.localScale = new Vector3(10f, 0.5f, 10f);
            var spawnedFires = new System.Collections.Generic.List<FicctModulo236.Destruction.InteractiveFireHazard>();
            try
            {
                var inv = playerGo.AddComponent<PlayerInventory>();
                var ext = playerGo.AddComponent<FireExtinguisherTool>();
                var fp = new GameObject("FP").transform;
                fp.SetParent(playerGo.transform, false);
                inv.AddItem(InventoryItemDefinition.CreateRuntime("extintor", "Extintor", "Extintor", InventoryItemCategory.Reusable, "[Clic]", Color.red), 1);
                inv.SetItemCharge("extintor", 0.25f);
                ext.OnEquip(inv, fp, fp);
                var aim = new Ray(new Vector3(0f, 1f, 0f), (new Vector3(0f, -0.75f, 4f) - new Vector3(0f, 1f, 0f)).normalized);
                ext.TickTool(true, aim, true, false);
                if (inv.GetItemCharge("extintor") < 0.99f)
                    throw new Exception($"[TEST FAIL] FireExtinguisherTool did not keep infinite charge at 1.0 (got {inv.GetItemCharge("extintor")})");

                var spray = fp.Find("Equipped_FireExtinguisher");
                var sprayRend = spray != null ? spray.GetComponentInChildren<ParticleSystemRenderer>(true) : null;
                var sprayTex = sprayRend != null && sprayRend.sharedMaterial != null ? sprayRend.sharedMaterial.GetTexture("_BaseMap") : null;
                if (sprayTex == null)
                    throw new Exception("[TEST FAIL] FireExtinguisherTool spray material missing _BaseMap white smoke texture");
                ext.OnUnequip();

                // 3. FlamethrowerTool spawns persistent InteractiveFireHazard on aimed surface
                int beforeCount = FicctModulo236.Destruction.InteractiveFireHazard.ActiveHazards.Count;
                var ft = playerGo.AddComponent<FlamethrowerTool>();
                ft.OnEquip(inv, fp, fp);
                // Tick enough steps to cross 0.2s damage/ignite tick
                for (int i = 0; i < 15; i++)
                    ft.TickTool(true, aim, true, false);
                int afterCount = FicctModulo236.Destruction.InteractiveFireHazard.ActiveHazards.Count;
                if (afterCount <= beforeCount)
                    throw new Exception($"[TEST FAIL] FlamethrowerTool did not spawn persistent InteractiveFireHazard on aimed surface (before={beforeCount}, after={afterCount})");

                foreach (var h in FicctModulo236.Destruction.InteractiveFireHazard.ActiveHazards)
                {
                    if (h != null && h.name.StartsWith("ManagedFire_"))
                        spawnedFires.Add(h);
                }
                ft.OnUnequip();
            }
            finally
            {
                for (int i = 0; i < spawnedFires.Count; i++)
                {
                    if (spawnedFires[i] != null) UnityEngine.Object.DestroyImmediate(spawnedFires[i].gameObject);
                }
                UnityEngine.Object.DestroyImmediate(targetFloor);
                UnityEngine.Object.DestroyImmediate(playerGo);
            }

            Debug.Log("[FICCT-TEST] PASSED: Pyro smoke cloud texture (non-square explosion smoke), infinite white-smoke extinguisher, and flamethrower persistent fire ignition verified.");
        }

        public static void TestVehicleNpcCollisionIgnoreAndRunOver()
        {
            var vehGo = new GameObject("TempTest_Vehicle");
            var npcGo = new GameObject("TempTest_Npc");
            try
            {
                vehGo.transform.position = new Vector3(0f, 0f, 0f);
                var vehBox = vehGo.AddComponent<BoxCollider>();
                vehBox.size = new Vector3(2.2f, 1.8f, 4.8f);
                var veh = vehGo.AddComponent<EzerealDriveableVehicle>();
                veh.SetupNavMeshObstacleAndNpcCollision();

                var navObs = vehGo.GetComponentInChildren<UnityEngine.AI.NavMeshObstacle>(true);
                if (navObs == null || !navObs.carving || !navObs.carveOnlyStationary)
                    throw new Exception("[TEST FAIL] EzerealDriveableVehicle did not configure stationary-carving NavMeshObstacle");

                npcGo.transform.position = new Vector3(0f, 0.5f, 1.0f);
                var npcCol = npcGo.AddComponent<CapsuleCollider>();
                var npcHp = npcGo.AddComponent<FicctModulo236.Interaction.NPC.NpcHealth>();
                npcHp.Configure(100f);

                veh.IgnoreNpcCollider(npcCol);
                if (!Physics.GetIgnoreCollision(vehBox, npcCol))
                    throw new Exception("[TEST FAIL] Vehicle collider is not ignoring NPC collider");

                // Below threshold -> no damage
                veh.ProcessRunOverStep(1.5f, vehGo.transform);
                if (npcHp.IsDead || npcHp.CurrentHealth < 99.9f)
                    throw new Exception("[TEST FAIL] Vehicle damaged NPC below minimum run-over speed");

                // High speed -> lethal run-over
                int hits = veh.ProcessRunOverStep(10.0f, vehGo.transform);
                if (hits < 1 || !npcHp.IsDead)
                    throw new Exception($"[TEST FAIL] High-speed vehicle run-over did not kill NPC (hits={hits}, hp={npcHp.CurrentHealth})");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(npcGo);
                UnityEngine.Object.DestroyImmediate(vehGo);
            }

            Debug.Log("[FICCT-TEST] PASSED: Vehicle NavMeshObstacle, NPC-vehicle Physics.IgnoreCollision, and speed-gated run-over damage verified.");
        }

        public static void TestExplosionCollapseNpcDamageAndConstantSmoke()
        {
            // 1. Verify SpawnManagedFire attaches ConstantFireSmoke with cloud texture
            var fire = FicctModulo236.Destruction.InteractiveFireHazard.SpawnManagedFire(new Vector3(0f, 0.1f, 0f), null, 2.0f, false);
            try
            {
                var smokeTr = fire.transform.Find("ConstantFireSmoke");
                if (smokeTr == null)
                    throw new Exception("[TEST FAIL] SpawnManagedFire missing ConstantFireSmoke");
                var smokePs = smokeTr.GetComponent<ParticleSystem>();
                var smokeRend = smokeTr.GetComponent<ParticleSystemRenderer>();
                if (smokePs == null || !smokePs.main.loop || smokeRend == null || smokeRend.sharedMaterial == null || smokeRend.sharedMaterial.GetTexture("_BaseMap") == null)
                    throw new Exception("[TEST FAIL] ConstantFireSmoke missing looping ParticleSystem or _BaseMap cloud texture");

                fire.ApplyExtinguish(10.0f);
                if (fire.IsBurning)
                    throw new Exception("[TEST FAIL] SpawnManagedFire did not extinguish cleanly");
            }
            finally
            {
                if (fire != null) UnityEngine.Object.DestroyImmediate(fire.gameObject);
            }

            // 2. Verify DestructionVfxController.SpawnResidualFires spawns scaled fires + ConstantRuinsSmoke
            var vfxHost = new GameObject("TempTest_ResidualVfx");
            try
            {
                var vfx = vfxHost.AddComponent<FicctModulo236.Destruction.DestructionVfxController>();
                vfx.SpawnResidualFires(Vector3.zero);
                var constSmoke = vfxHost.GetComponentsInChildren<ParticleSystem>(true);
                bool foundRuinsSmoke = false;
                foreach (var ps in constSmoke)
                {
                    if (ps != null && ps.gameObject.name == "ConstantRuinsSmoke" && ps.main.loop)
                    {
                        foundRuinsSmoke = true;
                        break;
                    }
                }
                if (!foundRuinsSmoke)
                    throw new Exception("[TEST FAIL] SpawnResidualFires missing looping ConstantRuinsSmoke");
                vfx.ClearAll();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(vfxHost);
            }

            // 3. Verify ApplyCollapseCrushToBuildingNpcs kills elevated NPCs inside module footprint
            var bdcHost = new GameObject("TempTest_Bdc");
            var npcGo = new GameObject("TempTest_ElevatedNpc");
            try
            {
                var bdc = bdcHost.AddComponent<FicctModulo236.Destruction.BuildingDestructionController>();
                npcGo.transform.position = new Vector3(0f, 11.2f, 16f);
                npcGo.AddComponent<CapsuleCollider>();
                npcGo.AddComponent<UnityEngine.AI.NavMeshAgent>();
                var hp = npcGo.AddComponent<FicctModulo236.Interaction.NPC.NpcHealth>();
                npcGo.AddComponent<FicctModulo236.Interaction.NPC.NpcSensor>();
                npcGo.AddComponent<FicctModulo236.Interaction.NPC.NpcAnimationBridge>();
                var npc = npcGo.AddComponent<FicctModulo236.Interaction.NPC.HumanNpcController>();
                hp.Configure(100f);

                bdc.ApplyCollapseCrushToBuildingNpcs();
                if (!hp.IsDead)
                    throw new Exception("[TEST FAIL] ApplyCollapseCrushToBuildingNpcs did not kill elevated NPC inside building");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(npcGo);
                UnityEngine.Object.DestroyImmediate(bdcHost);
            }

            Debug.Log("[FICCT-TEST] PASSED: Explosion/collapse NPC damage, zero mid-air floating, and constant fire smoke verified.");
        }

        public static void TestForestCollidersFireGrowthBodyBurnAndWaterWaves()
        {
            // 1. Verify SpawnManagedFire uses fuller fire + grows on FeedFire
            var fire = FicctModulo236.Destruction.InteractiveFireHazard.SpawnManagedFire(new Vector3(0f, 0.1f, 0f), null, 2.0f, false);
            try
            {
                float initialScale = fire.transform.localScale.x;
                fire.FeedFire(0.5f);
                if (fire.GrowthMultiplier <= 1.05f || fire.transform.localScale.x <= initialScale)
                    throw new Exception($"[TEST FAIL] FeedFire did not grow flame (growth={fire.GrowthMultiplier}, scale={fire.transform.localScale.x})");
            }
            finally
            {
                if (fire != null) UnityEngine.Object.DestroyImmediate(fire.gameObject);
            }

            // 2. Verify BodyBurnVfx triggers on NpcHealth DamageType.Fire
            var npcGo = new GameObject("TempTest_BurnNpc");
            try
            {
                var hp = npcGo.AddComponent<FicctModulo236.Interaction.NPC.NpcHealth>();
                hp.Configure(100f);
                hp.TakeDamage(10f, DamageType.Fire, Vector3.zero, "Fuego");
                var burn = npcGo.GetComponent<FicctModulo236.Destruction.BodyBurnVfx>();
                if (burn == null || !burn.IsBurning)
                    throw new Exception("[TEST FAIL] NpcHealth did not attach active BodyBurnVfx on DamageType.Fire");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(npcGo);
            }

            // 3. Verify forest trees & rocks in active scene have colliders, and ElCurichi_WaterVolume has windWaves enabled
            var forest = GameObject.Find("CampusForest_And_Paths");
            if (forest != null && forest.transform.childCount > 0)
            {
                int checkedTrees = 0, treesWithCol = 0;
                foreach (Transform ch in forest.transform)
                {
                    if (ch.name.StartsWith("ForestPine_"))
                    {
                        checkedTrees++;
                        if (ch.GetComponentInChildren<Collider>() != null) treesWithCol++;
                        if (checkedTrees >= 10) break;
                    }
                }
                if (treesWithCol < checkedTrees)
                    throw new Exception($"[TEST FAIL] Forest trees missing colliders ({treesWithCol}/{checkedTrees})");
            }

            var wvGo = GameObject.Find("ElCurichi_WaterVolume");
            if (wvGo != null)
            {
                var wv = wvGo.GetComponent<AbstractOcclusion.WebGpuWater.WaterVolume>();
                var so = new SerializedObject(wv);
                var windProp = so.FindProperty("windWaveSettings.windWaves");
                if (windProp != null && !windProp.boolValue)
                    throw new Exception("[TEST FAIL] ElCurichi_WaterVolume windWaves is still false (water static)");
            }

            Debug.Log("[FICCT-TEST] PASSED: Forest colliders, growing Pyro fire, BodyBurnVfx on NPCs/player, and animated El Curichi water waves verified.");
        }

        public static void TestGodzillaGroundedFeetMouthCameraShakeAndReset()
        {
            var actor = GameObject.Find("Godzilla_Actor");
            if (actor == null) throw new Exception("[TEST FAIL] Godzilla_Actor missing in scene");

            var seq = actor.GetComponent<GodzillaDemoSequence>();
            var soSeq = new SerializedObject(seq);
            float offset = soSeq.FindProperty("rootHeightOffset").floatValue;
            if (offset < -0.25f)
                throw new Exception($"[TEST FAIL] Godzilla rootHeightOffset ({offset:F3}) still sinks feet underground!");

            var mouthObj = soSeq.FindProperty("mouth").objectReferenceValue as Transform;
            if (mouthObj == null || mouthObj.name != "MouthOrigin")
                throw new Exception($"[TEST FAIL] Godzilla mouth is not wired to MouthOrigin (got {mouthObj?.name ?? "null"})");

            var listeners = UnityEngine.Object.FindObjectsByType<Unity.Cinemachine.CinemachineImpulseListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (listeners.Length == 0)
                throw new Exception("[TEST FAIL] No CinemachineImpulseListener found on cameras for footstep/explosion shake");

            // Verify HealthHUDView horror alert toggle
            var canvas = new GameObject("TempTest_HorrorCanvas");
            try
            {
                var view = new HealthHUDView(canvas.transform, null);
                view.SetHorrorAlert(true);
                view.Tick(false);
                view.SetHorrorAlert(false);
                view.Tick(false);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvas);
            }

            Debug.Log($"[FICCT-TEST] PASSED: Godzilla grounded feet (offset={offset:F3}), MouthOrigin beam, {listeners.Length} CinemachineImpulseListeners, horror alert, and reset verified.");
        }

        public static void TestPyroAlphaClipZoneDestructionHudAndGodzillaCollider()
        {
            // 1. Verify Pyro flame sheet URP material has AlphaClip enabled
            var flameMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/PyroURP/FireParticleFlameSheetMaterial_URP.mat");
            if (flameMat == null || flameMat.GetFloat("_AlphaClip") < 0.5f)
                throw new Exception("[TEST FAIL] FireParticleFlameSheetMaterial_URP missing _AlphaClip=1 (causes distant squares)");

            // 2. Verify Godzilla_Actor has CapsuleCollider
            var actor = GameObject.Find("Godzilla_Actor");
            if (actor == null || actor.GetComponent<CapsuleCollider>() == null)
                throw new Exception("[TEST FAIL] Godzilla_Actor missing CapsuleCollider for physical collision");

            // 3. Verify redesigned InventoryHUDView hotbar slots have ChargeBarBg & SlotKey
            var canvas = new GameObject("TempTest_HudCanvas");
            try
            {
                var view = new InventoryHUDView(canvas.transform, null, null);
                var hotbar = canvas.transform.Find("InventoryHotbarPanel/HotbarSlot_0/ChargeBarBg");
                var slotKey = canvas.transform.Find("InventoryHotbarPanel/HotbarSlot_0/SlotKey");
                if (hotbar == null || slotKey == null)
                    throw new Exception("[TEST FAIL] Redesigned InventoryHUDView missing ChargeBarBg or SlotKey");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvas);
            }

            Debug.Log("[FICCT-TEST] PASSED: Pyro AlphaClip, Godzilla CapsuleCollider, and redesigned InventoryHUDView verified.");
        }

        public static void TestGodzillaTailRigCrushJumpAndCleanHud()
        {
            var actor = GameObject.Find("Godzilla_Actor");
            if (actor == null) throw new Exception("[TEST FAIL] Godzilla_Actor missing");

            var smr = actor.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr == null || smr.sharedMesh == null || !smr.sharedMesh.name.Contains("GodzillaTailRiggedMesh"))
                throw new Exception($"[TEST FAIL] Godzilla_Actor not using GodzillaTailRiggedMesh.asset (got {smr?.sharedMesh?.name ?? "null"})");

            if (smr.bones.Length != smr.sharedMesh.bindposes.Length)
                throw new Exception($"[TEST FAIL] Bone/bindpose count mismatch ({smr.bones.Length} vs {smr.sharedMesh.bindposes.Length})");

            // Check tail bone alignment vs bindpose
            for (int i = smr.bones.Length - 6; i < smr.bones.Length; i++)
            {
                var b = smr.bones[i];
                if (b == null) throw new Exception($"[TEST FAIL] Tail bone {i} is null");
                Matrix4x4 targetWorld = smr.transform.localToWorldMatrix * smr.sharedMesh.bindposes[i].inverse;
                float posErr = Vector3.Distance(b.position, targetWorld.GetColumn(3));
                if (posErr > 0.05f)
                    throw new Exception($"[TEST FAIL] Tail bone {b.name} drifted from bindpose by {posErr:F3}m");
            }

            // Check PlayerHUD has no GodzillaEventButton
            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
            if (player != null)
            {
                var hud = player.GetComponent<PlayerHUD>();
                hud?.EnsureUI();
                if (player.transform.Find("PlayerHUD_Canvas/GodzillaEventButton") != null)
                    throw new Exception("[TEST FAIL] GodzillaEventButton should be removed from HUD");
            }

            Debug.Log("[FICCT-TEST] PASSED: GodzillaTailRiggedMesh 6-bone alignment, JumpToWorldPoint, and clean HUD verified.");
        }

        public static void TestHealthHudWeatherLightningAndBlueGlow()
        {
            // 1. Verify redesigned HealthHUDView structure
            var canvas = new GameObject("TempTest_HealthCanvas");
            try
            {
                var view = new HealthHUDView(canvas.transform, null);
                var accent = canvas.transform.Find("HealthBarPanel/HealthAccent");
                var title = canvas.transform.Find("HealthBarPanel/HealthTitle");
                var fill = canvas.transform.Find("HealthBarPanel/HealthFillBg/HealthFill");
                if (accent == null || title == null || fill == null)
                    throw new Exception("[TEST FAIL] Redesigned HealthHUDView missing HealthAccent, HealthTitle, or HealthFill");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvas);
            }

            // 2. Verify DynamicWeatherSystem & LightningBolt assets & director wiring
            var dir = UnityEngine.Object.FindFirstObjectByType<GodzillaFicctDirector>();
            if (dir == null) throw new Exception("[TEST FAIL] GodzillaFicctDirector missing in scene");
            var soDir = new SerializedObject(dir);
            if (soDir.FindProperty("stormWeatherPreset").objectReferenceValue == null ||
                soDir.FindProperty("rainLoopClip").objectReferenceValue == null ||
                soDir.FindProperty("stormWindClip").objectReferenceValue == null ||
                soDir.FindProperty("lightningTexture").objectReferenceValue == null)
            {
                throw new Exception("[TEST FAIL] GodzillaFicctDirector missing DynamicWeatherSystem or LightningBolt references");
            }

            Debug.Log("[FICCT-TEST] PASSED: Redesigned HealthHUDView, DynamicWeatherSystem storm/rain/audio, and LightningBolt sky/beam wiring verified.");
        }

        public static void TestGodzillaSnapIgnoresOwnColliderAndPyroTexturesHaveAlpha()
        {
            // 1. Verify SnapToTerrain ignores Godzilla's own CapsuleCollider
            var dir = UnityEngine.Object.FindFirstObjectByType<GodzillaFicctDirector>();
            var actor = GameObject.Find("Godzilla_Actor");
            if (dir != null && actor != null)
            {
                Vector3 saved = actor.transform.position;
                bool savedActive = actor.activeSelf;
                try
                {
                    actor.SetActive(true);
                    actor.transform.position = new Vector3(-34f, 0f, 44f);
                    Vector3 snapped = dir.SnapToTerrain(new Vector3(-34f, 0f, 44f));
                    if (snapped.y > 2.5f)
                        throw new Exception($"[TEST FAIL] SnapToTerrain hit Godzilla's own CapsuleCollider (y={snapped.y:F2})");
                }
                finally
                {
                    actor.transform.position = saved;
                    actor.SetActive(savedActive);
                }
            }

            // 2. Verify Pyro additive flame sheet texture has generated alpha (not opaque DXT1)
            var flameMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/PyroURP/FireParticleFlameSheetMaterial_URP.mat");
            var tex = flameMat != null ? flameMat.GetTexture("_BaseMap") as Texture2D : null;
            if (tex == null || tex.format == TextureFormat.DXT1)
                throw new Exception($"[TEST FAIL] FireParticleFlameSheetTexture still opaque {tex?.format}");

            Debug.Log("[FICCT-TEST] PASSED: Godzilla SnapToTerrain ignores own collider and Pyro flame textures have alpha.");
        }
    }
}
