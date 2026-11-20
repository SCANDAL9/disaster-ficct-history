using System.Collections.Generic;
using UnityEngine;
using FicctModulo236.Interaction;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Builds all 5 interior floors of Módulo 236 (FICCT - UAGRM) matching the reference photos:
    /// - PB: Atrium lobby with square columns, commemorative bronze plaques, student service counter with queue TV,
    ///       snack kiosk with drink cooler, Library (Mario Gomber Zeballos Cruz) with 3D silver sign, folding steel grille,
    ///       anti-theft gates, reading tables, book stacks, and glass-partitioned server room.
    /// - Floors 1-3 & Auditorium: Acrylic whiteboards, ceiling projectors, blue arm-desks, split AC, pleated royal blue curtains,
    ///       and Auditorium with raised wooden stage, speaker podium, microphone, Bolivian & Cruceña flags.
    /// - Floor 4: Computer labs with entrance glass doors ("PISO #4"), workstations with blue monitors, blue chairs, cable trays.
    /// - Vertical circulation & services: Polished granite staircases with wooden handrails, roll-up metal shutters,
    ///       lime-green study walls with tables and benches, stainless water fountains, fire hose cabinets,
    ///       dual beige elevators with stainless cab and button panels, restrooms with granite vanity counters and urinals.
    /// </summary>
    public sealed class InteriorBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly float _clearHeight = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;

        public InteriorBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public GameObject Build(Transform parent)
        {
            GameObject root = MeshHelper.CreateGroup("InteriorBuilding", parent);

            BuildSlabsAndCeilings(root.transform);
            BuildElevators(root.transform);
            BuildStaircases(root.transform);

            for (int f = 0; f < BuildingSpec.FloorCount; f++)
                BuildFloor(root.transform, f);

            return root;
        }

        private void BuildSlabsAndCeilings(Transform parent)
        {
            GameObject slabs = MeshHelper.CreateGroup("FloorSlabs", parent);
            Rect[] openings =
            {
                new Rect(-4.50f, 3.80f, 2.30f, 7.60f), // 2-elevator shaft
                new Rect(BuildingSpec.MainStairMinX, BuildingSpec.MainStairMinZ,
                    BuildingSpec.MainStairMaxX - BuildingSpec.MainStairMinX,
                    BuildingSpec.MainStairMaxZ - BuildingSpec.MainStairMinZ)
            };

            MeshHelper.CreateBox("Slab_F0", slabs.transform,
                new Vector3(0f, -BuildingSpec.SlabThickness * 0.5f, BuildingSpec.BuildingLength * 0.5f),
                new Vector3(BuildingSpec.BuildingWidth, BuildingSpec.SlabThickness, BuildingSpec.BuildingLength),
                _mats.TileFloor);

            for (int f = 1; f < BuildingSpec.FloorCount; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                MeshHelper.CreateSlabWithOpenings($"Slab_F{f}", slabs.transform,
                    -BuildingSpec.OuterWindowPlaneX, BuildingSpec.OuterWindowPlaneX,
                    BuildingSpec.CoreStartZ, BuildingSpec.BuildingLength,
                    fy, BuildingSpec.SlabThickness, _mats.TileFloor, openings);

                // Bright white ceiling lining on underside of slab for floor f-1
                MeshHelper.CreateSlabWithOpenings($"Ceiling_F{f - 1}", slabs.transform,
                    -BuildingSpec.OuterWindowPlaneX, BuildingSpec.OuterWindowPlaneX,
                    BuildingSpec.CoreStartZ, BuildingSpec.BuildingLength,
                    fy - BuildingSpec.SlabThickness + 0.02f, 0.03f, _mats.CeilingWhite, openings);

                if (f == 1)
                {
                    MeshHelper.CreateBox("Slab_F1_Balcony", slabs.transform,
                        new Vector3(0f, fy - BuildingSpec.SlabThickness * 0.5f, 2.18f),
                        new Vector3(BuildingSpec.BuildingWidth - 0.2f, BuildingSpec.SlabThickness, 3.45f),
                        _mats.TileFloor);
                }
                else
                {
                    MeshHelper.CreateBox($"Slab_F{f}_FrontBay", slabs.transform,
                        new Vector3(0f, fy - BuildingSpec.SlabThickness * 0.5f, 2.18f),
                        new Vector3(BuildingSpec.BuildingWidth - 1.4f, BuildingSpec.SlabThickness, 3.45f),
                        _mats.TileFloor);
                }
            }

            // Top ceiling slab (Floor 4 ceiling)
            float topCeilY = BuildingSpec.FloorY(BuildingSpec.FloorCount);
            MeshHelper.CreateSlabWithOpenings("Slab_Ceiling_F4", slabs.transform,
                -BuildingSpec.OuterWindowPlaneX, BuildingSpec.OuterWindowPlaneX,
                0.70f, BuildingSpec.BuildingLength,
                topCeilY, BuildingSpec.SlabThickness, _mats.CeilingWhite, openings[0]);
        }

        private void BuildElevators(Transform parent)
        {
            GameObject elevGroup = MeshHelper.CreateGroup("ElevatorCore", parent);
            float totalH = BuildingSpec.FloorCount * BuildingSpec.FloorHeight;
            float shaftZ0 = 3.80f;
            float shaftZ1 = 11.40f;
            float shaftLen = shaftZ1 - shaftZ0;
            float shaftMidZ = (shaftZ0 + shaftZ1) * 0.5f;

            // Back & side charcoal enclosure of the 2-elevator shaft
            MeshHelper.CreateBox("ShaftBackWall", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth, totalH * 0.5f, shaftMidZ),
                new Vector3(0.20f, totalH, shaftLen), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftSideWall_Front", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, shaftZ0),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.20f), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftSideWall_Rear", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, shaftZ1),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.20f), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftDivider", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, 6.80f),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.16f), _mats.CharcoalGray);

            // Corridor transition walls
            float transW = 2.25f - 1.70f;
            float transX = -1.975f;
            MeshHelper.CreateBox("ElevCorridorTransition_Front", elevGroup.transform,
                new Vector3(transX, totalH * 0.5f, shaftZ0),
                new Vector3(transW, totalH, 0.20f), _mats.CharcoalGray);
            MeshHelper.CreateBox("ElevCorridorTransition_Rear", elevGroup.transform,
                new Vector3(transX, totalH * 0.5f, shaftZ1),
                new Vector3(transW, totalH, 0.20f), _mats.CharcoalGray);

            for (int idx = 0; idx < BuildingSpec.ElevatorCentersZ.Length; idx++)
            {
                float cz = BuildingSpec.ElevatorCentersZ[idx];
                GameObject ctrlObj = MeshHelper.CreateGroup($"Elevator_{idx + 1}", elevGroup.transform);
                var controller = ctrlObj.AddComponent<ElevatorController>();

                // Elevator Cab (matching photo 40: stainless steel panels, rubber floor, handrail)
                GameObject cab = MeshHelper.CreateGroup("Cab", ctrlObj.transform,
                    new Vector3(BuildingSpec.ElevatorWallX - 1.05f, 0f, cz));
                MeshHelper.CreateBox("CabFloor", cab.transform, new Vector3(0f, -0.05f, 0f), new Vector3(1.80f, 0.10f, 1.85f), _mats.DarkMetal);
                MeshHelper.CreateBox("CabCeiling", cab.transform, new Vector3(0f, 2.55f, 0f), new Vector3(1.80f, 0.10f, 1.85f), _mats.CeilingWhite);
                MeshHelper.CreateBox("CabLight", cab.transform, new Vector3(0f, 2.48f, 0f), new Vector3(0.80f, 0.04f, 0.80f), _mats.FluorescentGlow, false);
                MeshHelper.CreateBox("CabWallBack", cab.transform, new Vector3(-0.85f, 1.25f, 0f), new Vector3(0.08f, 2.50f, 1.85f), _mats.ElevatorInterior);
                MeshHelper.CreateBox("CabWallLeft", cab.transform, new Vector3(0f, 1.25f, -0.88f), new Vector3(1.80f, 2.50f, 0.08f), _mats.ElevatorInterior);
                MeshHelper.CreateBox("CabWallRight", cab.transform, new Vector3(0f, 1.25f, 0.88f), new Vector3(1.80f, 2.50f, 0.08f), _mats.ElevatorInterior);

                // Horizontal cab handrail (photo 40)
                MeshHelper.CreateBox("CabHandrail", cab.transform,
                    new Vector3(0f, 0.95f, -0.82f), new Vector3(1.70f, 0.05f, 0.05f), _mats.AluminumMetal, false);

                GameObject cabDoorL = MeshHelper.CreateBox("CabDoor_L", cab.transform,
                    new Vector3(0.86f, 1.12f, -0.275f), new Vector3(0.05f, 2.20f, 0.54f), _mats.CreamElevatorDoor);
                GameObject cabDoorR = MeshHelper.CreateBox("CabDoor_R", cab.transform,
                    new Vector3(0.86f, 1.12f, 0.275f), new Vector3(0.05f, 2.20f, 0.54f), _mats.CreamElevatorDoor);

                // Inside button panel with floor indicators (photo 43)
                GameObject cabPanel = MeshHelper.CreateBox("CabButtonPanel", cab.transform,
                    new Vector3(0.75f, 1.20f, 0.78f), new Vector3(0.18f, 0.52f, 0.06f), _mats.ElevatorButtons);
                cabPanel.AddComponent<ElevatorButtonInteractable>().Configure(controller, 0, true);

                var shaftDoors = new List<(Transform, Transform)>();
                for (int f = 0; f < BuildingSpec.FloorCount; f++)
                {
                    float fy = BuildingSpec.FloorY(f);
                    BuildElevatorDoorWall(ctrlObj.transform, fy, cz, out Transform sL, out Transform sR);
                    shaftDoors.Add((sL, sR));

                    // Call button panel on dark charcoal wall (photo 21)
                    float panelZ = idx == 0 ? 6.66f : 6.94f;
                    GameObject callBtn = MeshHelper.CreateBox($"CallPanel_F{f}", ctrlObj.transform,
                        new Vector3(BuildingSpec.ElevatorWallX + 0.12f, fy + 1.15f, panelZ),
                        new Vector3(0.04f, 0.26f, 0.16f), _mats.AluminumMetal);
                    callBtn.AddComponent<ElevatorButtonInteractable>().Configure(controller, f, false);

                    if (idx == 0)
                    {
                        // "ASCENSOR" blue sign clearly visible between doors (photo 21)
                        MeshHelper.CreateTextSign($"CareSign_F{f}", ctrlObj.transform,
                            new Vector3(BuildingSpec.ElevatorWallX + 0.115f, fy + 1.58f, 6.80f),
                            new Vector3(0f, -90f, 0f),
                            "ASCENSOR", _mats, new Color(0.12f, 0.34f, 0.72f), Color.white, 0.48f, 0.24f);

                        // "BIENESTAR ESTUDIANTIL" signage on landing wall (photo 21)
                        if (f == 1)
                        {
                            MeshHelper.CreateTextSign("BienestarSign", ctrlObj.transform,
                                new Vector3(BuildingSpec.ElevatorWallX + 0.115f, fy + 2.45f, 6.80f),
                                new Vector3(0f, -90f, 0f),
                                "BIENESTAR ESTUDIANTIL", _mats, new Color(0.08f, 0.45f, 0.22f), Color.white, 1.4f, 0.28f);
                        }
                    }
                }

                controller.Initialize(idx, cab.transform, cabDoorL.transform, cabDoorR.transform, shaftDoors);
            }

            // Continuous seamless charcoal wall segments
            for (int f = 0; f < BuildingSpec.FloorCount; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                MeshHelper.CreateBox($"CoreGapFront_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 4.35f),
                    new Vector3(0.20f, _clearHeight, 1.10f), _mats.CharcoalGray);
                MeshHelper.CreateBox($"CoreGapMid_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 6.80f),
                    new Vector3(0.20f, _clearHeight, 1.60f), _mats.CharcoalGray);
                MeshHelper.CreateBox($"CoreGapRear_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 10.05f),
                    new Vector3(0.20f, _clearHeight, 2.70f), _mats.CharcoalGray);
            }
        }

        private void BuildElevatorDoorWall(Transform parent, float fy, float cz, out Transform doorL, out Transform doorR)
        {
            float wx = BuildingSpec.ElevatorWallX;
            float topH = _clearHeight - BuildingSpec.ElevatorDoorHeight;
            int floorIndex = Mathf.RoundToInt(fy / BuildingSpec.FloorHeight);
            GameObject portal = MeshHelper.CreateGroup($"ShaftPortal_F{floorIndex}", parent, new Vector3(wx, fy, cz));

            MeshHelper.CreateBox($"ElevHeader_{floorIndex}", portal.transform,
                new Vector3(0f, BuildingSpec.ElevatorDoorHeight + topH * 0.5f, 0f),
                new Vector3(0.20f, topH, BuildingSpec.ElevatorDoorWidth), _mats.CharcoalGray);

            MeshHelper.CreateBox($"ElevJambL_{floorIndex}", portal.transform,
                new Vector3(0.08f, BuildingSpec.ElevatorDoorHeight * 0.5f, -0.56f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.04f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox($"ElevJambR_{floorIndex}", portal.transform,
                new Vector3(0.08f, BuildingSpec.ElevatorDoorHeight * 0.5f, 0.56f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.04f), _mats.AluminumMetal, false);

            GameObject dL = MeshHelper.CreateBox($"ShaftDoorL_{floorIndex}", portal.transform,
                new Vector3(-0.02f, BuildingSpec.ElevatorDoorHeight * 0.5f, -0.275f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.54f), _mats.CreamElevatorDoor);

            GameObject dR = MeshHelper.CreateBox($"ShaftDoorR_{floorIndex}", portal.transform,
                new Vector3(-0.02f, BuildingSpec.ElevatorDoorHeight * 0.5f, 0.275f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.54f), _mats.CreamElevatorDoor);

            doorL = dL.transform;
            doorR = dR.transform;
        }

        private void BuildStaircases(Transform parent)
        {
            GameObject stairs = MeshHelper.CreateGroup("Staircases", parent);

            for (int f = 0; f < BuildingSpec.FloorCount - 1; f++)
            {
                BuildStairFlightPair(stairs.transform, $"MainStair_F{f}",
                    BuildingSpec.FloorY(f),
                    BuildingSpec.MainStairMinX, BuildingSpec.MainStairMaxX,
                    BuildingSpec.MainStairMinZ, BuildingSpec.MainStairMaxZ);
            }
        }

        private void BuildStairFlightPair(Transform parent, string name, float baseY, float minX, float maxX, float minZ, float maxZ)
        {
            GameObject group = MeshHelper.CreateGroup(name, parent);
            float midY = baseY + BuildingSpec.FloorHeight * 0.5f;
            float topY = baseY + BuildingSpec.FloorHeight;
            float widthX = maxX - minX;
            float lengthZ = maxZ - minZ;
            float flightW = widthX * 0.5f;
            float landingDepth = 1.45f;
            float runLength = lengthZ - landingDepth;

            // Stairwell outer and rear perimeter walls
            MeshHelper.CreateBox("StairOuterWall", group.transform,
                new Vector3(maxX, baseY + BuildingSpec.FloorHeight * 0.5f, (minZ + maxZ) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, BuildingSpec.FloorHeight, lengthZ), _mats.WarmWall);

            MeshHelper.CreateBox("StairRearWall", group.transform,
                new Vector3((minX + maxX) * 0.5f, baseY + BuildingSpec.FloorHeight * 0.5f, maxZ),
                new Vector3(widthX, BuildingSpec.FloorHeight, BuildingSpec.WallThickness), _mats.WarmWall);

            // Corridor dividing wall with open portal for side entrance
            float portalW = 2.40f;
            float solidWallLen = lengthZ - portalW;
            MeshHelper.CreateBox("StairCorrWall", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight * 0.5f, minZ + portalW + solidWallLen * 0.5f),
                new Vector3(BuildingSpec.WallThickness, BuildingSpec.FloorHeight, solidWallLen), _mats.WarmWall);
            MeshHelper.CreateBox("StairPortalHeader", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight - 0.35f, minZ + portalW * 0.5f),
                new Vector3(BuildingSpec.WallThickness, 0.70f, portalW), _mats.WarmWall);

            // Galvanized metal security roll-up shutter at stairwell portal (photo 14)
            MeshHelper.CreateBox("StairShutterBox", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight - 0.20f, minZ + portalW * 0.5f),
                new Vector3(0.25f, 0.25f, portalW + 0.10f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("StairShutterRoll", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight - 0.45f, minZ + portalW * 0.5f),
                new Vector3(0.05f, 0.28f, portalW), _mats.MetalGrate, false);

            // Intermediate mid-flight resting landing with polished speckled granite (photos 14, 19)
            MeshHelper.CreateBox("MidLanding", group.transform,
                new Vector3((minX + maxX) * 0.5f, midY - 0.10f, maxZ - landingDepth * 0.5f),
                new Vector3(widthX, 0.20f, landingDepth), _mats.GraniteSpeckled);

            // Notice board on landing wall (photo 19, 31)
            MeshHelper.CreateBox("LandingNoticeBoard", group.transform,
                new Vector3((minX + maxX) * 0.5f, midY + 1.25f, maxZ - 0.06f),
                new Vector3(1.80f, 1.10f, 0.04f), _mats.CorkBoard, false);

            int stepsPerFlight = 10;
            float stepRise = (BuildingSpec.FloorHeight * 0.5f) / stepsPerFlight;
            float stepRun = runLength / stepsPerFlight;

            float flightAngle = Mathf.Atan2(BuildingSpec.FloorHeight * 0.5f, runLength) * Mathf.Rad2Deg;
            float flightHyp = Mathf.Sqrt(Mathf.Pow(BuildingSpec.FloorHeight * 0.5f, 2) + runLength * runLength);

            // Flight 1: Upward flight from minZ to maxZ (photo 14)
            float lane1X = minX + flightW * 0.5f;
            GameObject rampUp = MeshHelper.CreateSlopedPanel("SmoothRampUp", group.transform,
                new Vector3(lane1X, baseY + BuildingSpec.FloorHeight * 0.25f, minZ + runLength * 0.5f),
                new Vector3(flightW - 0.05f, 0.08f, flightHyp),
                new Vector3(flightAngle, 0f, 0f), _mats.GraniteSpeckled);
            var rendUp = rampUp.GetComponent<MeshRenderer>();
            if (rendUp != null) rendUp.enabled = false; // Invisible smooth slope collider (no Z-fighting)

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = baseY + (s + 0.5f) * stepRise;
                float sz = minZ + (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepUp_{s}", group.transform,
                    new Vector3(lane1X, sy, sz), new Vector3(flightW - 0.04f, stepRise, stepRun + 0.04f), _mats.GraniteSpeckled, false);
            }

            // Flight 2: Return flight from maxZ to minZ (photos 14, 29)
            float lane2X = maxX - flightW * 0.5f;
            GameObject rampRet = MeshHelper.CreateSlopedPanel("SmoothRampReturn", group.transform,
                new Vector3(lane2X, midY + BuildingSpec.FloorHeight * 0.25f, (maxZ - landingDepth) - runLength * 0.5f),
                new Vector3(flightW - 0.05f, 0.08f, flightHyp),
                new Vector3(-flightAngle, 0f, 0f), _mats.GraniteSpeckled);
            var rendRet = rampRet.GetComponent<MeshRenderer>();
            if (rendRet != null) rendRet.enabled = false; // Invisible smooth slope collider (no Z-fighting)

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = midY + (s + 0.5f) * stepRise;
                float sz = (maxZ - landingDepth) - (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepReturn_{s}", group.transform,
                    new Vector3(lane2X, sy, sz), new Vector3(flightW - 0.04f, stepRise, stepRun + 0.04f), _mats.GraniteSpeckled, false);
            }

            // Central divider rail with varnished wood top cap (photos 14, 29)
            float midX = (minX + maxX) * 0.5f;
            MeshHelper.CreateBox("CenterDividerRail", group.transform,
                new Vector3(midX, midY + 0.45f, minZ + runLength * 0.5f),
                new Vector3(0.08f, 1.0f, runLength), _mats.AluminumMetal, true);
            MeshHelper.CreateBox("CenterWoodCap", group.transform,
                new Vector3(midX, midY + 0.98f, minZ + runLength * 0.5f),
                new Vector3(0.14f, 0.06f, runLength), _mats.WoodBrown, false);

            // Solid safety guardrail at topY guarding the Flight 1 opening ONLY (X = minX to midX)
            // Leaves Flight 2 (X = midX to maxX) 100% open so students can walk smoothly off the stairs!
            MeshHelper.CreateBox("UpperFlight1GuardRail", group.transform,
                new Vector3((minX + midX) * 0.5f, topY + 0.52f, minZ),
                new Vector3(flightW, 1.05f, 0.08f), _mats.AluminumMetal, true);
            MeshHelper.CreateBox("UpperFlight1WoodCap", group.transform,
                new Vector3((minX + midX) * 0.5f, topY + 1.06f, minZ),
                new Vector3(flightW, 0.06f, 0.12f), _mats.WoodBrown, false);

            // Wall under Flight 2 on ground/base level with student lockers (matching photo 19)
            MeshHelper.CreateBox("BaseUnderStairsWall", group.transform,
                new Vector3(lane2X, baseY + 1.15f, minZ + 0.08f),
                new Vector3(flightW, 2.30f, 0.16f), _mats.WarmWall);
            MeshHelper.CreateBox("StudentLockers", group.transform,
                new Vector3(lane2X, baseY + 1.05f, minZ - 0.06f),
                new Vector3(flightW - 0.20f, 1.95f, 0.35f), _mats.RoyalBlue);
        }

        private void BuildFloor(Transform parent, int floor)
        {
            float fy = BuildingSpec.FloorY(floor);
            GameObject floorRoot = MeshHelper.CreateGroup($"Floor_{floor}", parent);

            BuildLobbyAndFrontBoundary(floorRoot.transform, floor, fy);
            BuildCorridor(floorRoot.transform, floor, fy);

            float wallLimitX = floor == 0 ? BuildingSpec.GroundColonnadeWallX : BuildingSpec.OuterWindowPlaneX;

            if (floor == 0)
            {
                // Planta Baja (PB):
                // Full recessed exterior walls along the colonnade (X = ±7.45m)
                BuildGroundRecessedExteriorWalls(floorRoot.transform, fy, wallLimitX);

                // Full transverse partition walls at structural grid lines
                BuildGroundPartitionWalls(floorRoot.transform, fy, wallLimitX);

                // Left side: Library (Z = 11.4 to 31.8) & Server Room CPD (Z = 31.8 to 41.8)
                BuildLibrary(floorRoot.transform, fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, BuildingSpec.RoomBoundsZ[0], BuildingSpec.RoomBoundsZ[2]);
                BuildServerHallwayInterior(floorRoot.transform, fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, BuildingSpec.RoomBoundsZ[2], BuildingSpec.RoomBoundsZ[3]);

                // Right side: Student Service Counter (Z = 11.4 to 21.6), Snack Kiosk (Z = 21.6 to 31.8), Faculty Offices (Z = 31.8 to 41.8)
                BuildStudentServiceCounter(floorRoot.transform, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, BuildingSpec.RoomBoundsZ[0], BuildingSpec.RoomBoundsZ[1]);
                BuildSnackKiosk(floorRoot.transform, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, BuildingSpec.RoomBoundsZ[1], BuildingSpec.RoomBoundsZ[2]);
                BuildRoom(floorRoot.transform, floor, false, 2, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, BuildingSpec.RoomBoundsZ[2], BuildingSpec.RoomBoundsZ[3]);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    float zStart = BuildingSpec.RoomBoundsZ[i];
                    float zEnd = BuildingSpec.RoomBoundsZ[i + 1];

                    BuildRoom(floorRoot.transform, floor, true, i, fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, zStart, zEnd);
                    BuildRoom(floorRoot.transform, floor, false, i, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, zStart, zEnd);
                }
            }

            BuildRearBathrooms(floorRoot.transform, floor, fy, wallLimitX);
        }

        private void BuildGroundRecessedExteriorWalls(Transform parent, float fy, float wallLimitX)
        {
            GameObject extWalls = MeshHelper.CreateGroup("GroundRecessedExtWalls", parent);
            float zStart = BuildingSpec.ClassZoneStartZ; // 11.4m
            float zEnd = BuildingSpec.ClassZoneEndZ;     // 41.8m
            float len = zEnd - zStart;
            float midZ = (zStart + zEnd) * 0.5f;

            // Left side exterior wall along colonnade (Library + Server Room)
            MeshHelper.CreateBox("GroundExtWall_L_Low", extWalls.transform,
                new Vector3(-wallLimitX, fy + 0.55f, midZ), new Vector3(0.20f, 1.10f, len), _mats.WarmWall);
            MeshHelper.CreateBox("GroundExtWall_L_Top", extWalls.transform,
                new Vector3(-wallLimitX, fy + _clearHeight - 0.28f, midZ), new Vector3(0.20f, 0.56f, len), _mats.WarmWall);

            // Large exterior windows for Library & Server Room
            for (float z = zStart + 2.4f; z <= zEnd - 2.4f; z += 3.8f)
            {
                MeshHelper.CreateBox($"GroundWin_L_{z:0}", extWalls.transform,
                    new Vector3(-wallLimitX, fy + 1.95f, z), new Vector3(0.06f, 1.70f, 3.20f), _mats.ClearGlass, false);
                MeshHelper.CreateBox($"GroundMullion_L_{z:0}", extWalls.transform,
                    new Vector3(-wallLimitX, fy + 1.95f, z), new Vector3(0.08f, 1.70f, 0.08f), _mats.AluminumMetal, false);
            }

            // Right side exterior wall along colonnade (Service Counter + Snack + Offices)
            MeshHelper.CreateBox("GroundExtWall_R_Low", extWalls.transform,
                new Vector3(wallLimitX, fy + 0.55f, midZ), new Vector3(0.20f, 1.10f, len), _mats.WarmWall);
            MeshHelper.CreateBox("GroundExtWall_R_Top", extWalls.transform,
                new Vector3(wallLimitX, fy + _clearHeight - 0.28f, midZ), new Vector3(0.20f, 0.56f, len), _mats.WarmWall);

            for (float z = zStart + 2.4f; z <= zEnd - 2.4f; z += 3.8f)
            {
                MeshHelper.CreateBox($"GroundWin_R_{z:0}", extWalls.transform,
                    new Vector3(wallLimitX, fy + 1.95f, z), new Vector3(0.06f, 1.70f, 3.20f), _mats.ClearGlass, false);
                MeshHelper.CreateBox($"GroundMullion_R_{z:0}", extWalls.transform,
                    new Vector3(wallLimitX, fy + 1.95f, z), new Vector3(0.08f, 1.70f, 0.08f), _mats.AluminumMetal, false);
            }
        }

        private void BuildGroundPartitionWalls(Transform parent, float fy, float wallLimitX)
        {
            GameObject parts = MeshHelper.CreateGroup("GroundPartitions", parent);
            float thick = BuildingSpec.WallThickness;
            float leftW = wallLimitX - BuildingSpec.CorridorHalfWidth;
            float rightW = wallLimitX - BuildingSpec.CorridorHalfWidth;
            float leftMidX = (-wallLimitX - BuildingSpec.CorridorHalfWidth) * 0.5f;
            float rightMidX = (BuildingSpec.CorridorHalfWidth + wallLimitX) * 0.5f;

            // Z = 11.4m: Front wall of Library (left) and Service Counter (right)
            MeshHelper.CreateBox("Part_Z11_L", parts.transform,
                new Vector3(leftMidX, fy + _clearHeight * 0.5f, 11.4f), new Vector3(leftW, _clearHeight, thick), _mats.WarmWall);
            MeshHelper.CreateBox("Part_Z11_R", parts.transform,
                new Vector3(rightMidX, fy + _clearHeight * 0.5f, 11.4f), new Vector3(rightW, _clearHeight, thick), _mats.WarmWall);

            // Z = 21.6m: Wall between Service Counter and Snack Kiosk (right)
            MeshHelper.CreateBox("Part_Z21_R", parts.transform,
                new Vector3(rightMidX, fy + _clearHeight * 0.5f, 21.6f), new Vector3(rightW, _clearHeight, thick), _mats.WarmWall);

            // Z = 31.8m: Wall between Library and Server Room (left), and Snack and Offices (right)
            MeshHelper.CreateBox("Part_Z31_L", parts.transform,
                new Vector3(leftMidX, fy + _clearHeight * 0.5f, 31.8f), new Vector3(leftW, _clearHeight, thick), _mats.WarmWall);
            MeshHelper.CreateBox("Part_Z31_R", parts.transform,
                new Vector3(rightMidX, fy + _clearHeight * 0.5f, 31.8f), new Vector3(rightW, _clearHeight, thick), _mats.WarmWall);

            // Z = 41.8m: Rear wall of Server Room (left) and Offices (right)
            MeshHelper.CreateBox("Part_Z41_L", parts.transform,
                new Vector3(leftMidX, fy + _clearHeight * 0.5f, 41.8f), new Vector3(leftW, _clearHeight, thick), _mats.WarmWall);
            MeshHelper.CreateBox("Part_Z41_R", parts.transform,
                new Vector3(rightMidX, fy + _clearHeight * 0.5f, 41.8f), new Vector3(rightW, _clearHeight, thick), _mats.WarmWall);
        }

        private void BuildLobbyAndFrontBoundary(Transform parent, int floor, float fy)
        {
            GameObject lobby = MeshHelper.CreateGroup("FrontLobby", parent);
            float frontZ = BuildingSpec.CoreStartZ; // 3.8m

            if (floor == 1)
            {
                // Floor 1: Glazed portal connecting to open front balcony (photos 15, 16)
                MeshHelper.CreateBox("FrontWall_L", lobby.transform,
                    new Vector3(-5.8f, fy + _clearHeight * 0.5f, frontZ),
                    new Vector3(7.2f, _clearHeight, 0.16f), _mats.ClearGlass);
                MeshHelper.CreateBox("FrontWall_R", lobby.transform,
                    new Vector3(5.8f, fy + _clearHeight * 0.5f, frontZ),
                    new Vector3(7.2f, _clearHeight, 0.16f), _mats.ClearGlass);
                MeshHelper.CreateBox("FrontDoorHeader", lobby.transform,
                    new Vector3(0f, fy + 2.95f, frontZ),
                    new Vector3(4.4f, 1.02f, 0.16f), _mats.WarmWall);

                GameObject balcDoorPivot = MeshHelper.CreateGroup("BalconyDoorPivot", lobby.transform, new Vector3(-1.12f, fy, frontZ));
                balcDoorPivot.AddComponent<DoorController>().Configure(-88f);
                MeshHelper.CreateBox("BalconyGlassDoor", balcDoorPivot.transform,
                    new Vector3(1.12f, 1.15f, 0f), new Vector3(2.20f, 2.30f, 0.06f), _mats.ClearGlass);

                BuildStudentBench(lobby.transform, new Vector3(-4.5f, fy, 2.2f), 0f);
                BuildStudentBench(lobby.transform, new Vector3(4.5f, fy, 2.2f), 0f);
            }
            else if (floor == 0)
            {
                // Planta Baja (PB): Main entrance wall with double interactive glass doors (photos 02, 32, 33, 35)
                MeshHelper.CreateBox("FrontWall_L", lobby.transform,
                    new Vector3(-5.8f, fy + _clearHeight * 0.5f, frontZ),
                    new Vector3(7.2f, _clearHeight, 0.16f), _mats.WarmWall);
                MeshHelper.CreateBox("FrontWall_R", lobby.transform,
                    new Vector3(5.8f, fy + _clearHeight * 0.5f, frontZ),
                    new Vector3(7.2f, _clearHeight, 0.16f), _mats.WarmWall);
                MeshHelper.CreateBox("FrontDoorHeader", lobby.transform,
                    new Vector3(0f, fy + 2.95f, frontZ),
                    new Vector3(4.4f, 1.02f, 0.16f), _mats.WarmWall);

                // Glazed sidelights & aluminum mullions
                MeshHelper.CreateBox("PortalSidelight_L", lobby.transform,
                    new Vector3(-1.7f, fy + 1.2f, frontZ), new Vector3(1.0f, 2.4f, 0.06f), _mats.ClearGlass);
                MeshHelper.CreateBox("PortalSidelight_R", lobby.transform,
                    new Vector3(1.7f, fy + 1.2f, frontZ), new Vector3(1.0f, 2.4f, 0.06f), _mats.ClearGlass);
                MeshHelper.CreateBox("PortalMullion_L", lobby.transform,
                    new Vector3(-1.18f, fy + 1.2f, frontZ), new Vector3(0.08f, 2.4f, 0.10f), _mats.AluminumMetal);
                MeshHelper.CreateBox("PortalMullion_R", lobby.transform,
                    new Vector3(1.18f, fy + 1.2f, frontZ), new Vector3(0.08f, 2.4f, 0.10f), _mats.AluminumMetal);

                // Double interactive glass entrance doors
                GameObject mainDoorL = MeshHelper.CreateGroup("MainDoorPivot_L", lobby.transform, new Vector3(-1.15f, fy, frontZ));
                mainDoorL.AddComponent<DoorController>().Configure(-85f);
                MeshHelper.CreateBox("MainGlassDoor_L", mainDoorL.transform,
                    new Vector3(0.55f, 1.15f, 0f), new Vector3(1.10f, 2.30f, 0.06f), _mats.ClearGlass);
                MeshHelper.CreateBox("MainGlassDoorFrame_L", mainDoorL.transform,
                    new Vector3(0.55f, 1.15f, 0f), new Vector3(1.12f, 2.30f, 0.08f), _mats.AluminumMetal);

                GameObject mainDoorR = MeshHelper.CreateGroup("MainDoorPivot_R", lobby.transform, new Vector3(1.15f, fy, frontZ));
                mainDoorR.AddComponent<DoorController>().Configure(85f);
                MeshHelper.CreateBox("MainGlassDoor_R", mainDoorR.transform,
                    new Vector3(-0.55f, 1.15f, 0f), new Vector3(1.10f, 2.30f, 0.06f), _mats.ClearGlass);
                MeshHelper.CreateBox("MainGlassDoorFrame_R", mainDoorR.transform,
                    new Vector3(-0.55f, 1.15f, 0f), new Vector3(1.12f, 2.30f, 0.08f), _mats.AluminumMetal);

                // PB Atrium Lobby square columns with commemorative bronze plaques (photos 32, 35)
                Vector3[] colPositions = {
                    new Vector3(-1.8f, fy, 6.0f),
                    new Vector3(1.8f, fy, 6.0f),
                    new Vector3(-1.8f, fy, 9.2f),
                    new Vector3(1.8f, fy, 9.2f)
                };

                for (int c = 0; c < colPositions.Length; c++)
                {
                    Vector3 cp = colPositions[c];
                    MeshHelper.CreateBox($"LobbyCol_{c}", lobby.transform,
                        new Vector3(cp.x, fy + _clearHeight * 0.5f, cp.z),
                        new Vector3(0.65f, _clearHeight, 0.65f), _mats.WhiteConcrete);

                    MeshHelper.CreateBox($"BronzePlaque_{c}", lobby.transform,
                        new Vector3(cp.x, fy + 1.65f, cp.z - 0.34f),
                        new Vector3(0.48f, 0.60f, 0.04f), _mats.BronzePlaque, false);
                }

                // Student benches placed cleanly in lobby atrium (never clipping elevator or stair walls)
                BuildStudentBench(lobby.transform, new Vector3(-1.8f, fy, 7.6f), 0f);
                BuildStudentBench(lobby.transform, new Vector3(1.8f, fy, 7.6f), 0f);

                // Galvanized metal roll-up security shutter at lobby partition (photo 33)
                MeshHelper.CreateBox("LobbyMetalShutter", lobby.transform,
                    new Vector3(0.0f, fy + 2.85f, 11.2f),
                    new Vector3(3.20f, 0.40f, 0.08f), _mats.MetalGrate, false);
                MeshHelper.CreateBox("LobbyShutterBox", lobby.transform,
                    new Vector3(0.0f, fy + 3.15f, 11.2f),
                    new Vector3(3.30f, 0.25f, 0.25f), _mats.CharcoalGray, false);

                // Large cork bulletin notice board with flyers (photo 38)
                MeshHelper.CreateBox("LobbyCorkBoard", lobby.transform,
                    new Vector3(-BuildingSpec.GroundColonnadeWallX + 0.10f, fy + 1.65f, 6.5f),
                    new Vector3(0.04f, 1.20f, 2.80f), _mats.CorkBoard, false);

                // Side colonnade walls
                MeshHelper.CreateBox("GroundSideWall_L", lobby.transform,
                    new Vector3(-BuildingSpec.GroundColonnadeWallX, fy + _clearHeight * 0.5f, 7.6f),
                    new Vector3(0.16f, _clearHeight, 7.6f), _mats.WarmWall);
                MeshHelper.CreateBox("GroundSideWall_R", lobby.transform,
                    new Vector3(BuildingSpec.GroundColonnadeWallX, fy + _clearHeight * 0.5f, 7.6f),
                    new Vector3(0.16f, _clearHeight, 7.6f), _mats.WarmWall);
            }
            else
            {
                // Floors 2, 3, 4: Open study/lounge overlook area connecting directly to front facade windows
                // Eliminates fake wooden doors and dark sealed voids
                BuildStudentBench(lobby.transform, new Vector3(-3.2f, fy, 2.2f), 0f);
                BuildStudentBench(lobby.transform, new Vector3(3.2f, fy, 2.2f), 0f);

                MeshHelper.CreateBox("FrontOverlookRail_L", lobby.transform,
                    new Vector3(-3.2f, fy + 0.52f, 0.90f), new Vector3(5.4f, 1.05f, 0.08f), _mats.AluminumMetal, true);
                MeshHelper.CreateBox("FrontOverlookRail_R", lobby.transform,
                    new Vector3(3.2f, fy + 0.52f, 0.90f), new Vector3(5.4f, 1.05f, 0.08f), _mats.AluminumMetal, true);
            }

            AddCeilingLight(lobby.transform, new Vector3(0f, fy + _clearHeight - 0.03f, 7.2f), true);
        }

        private void BuildStudentBench(Transform parent, Vector3 pos, float rotY)
        {
            GameObject bench = MeshHelper.CreateGroup("StudentBench", parent, pos);
            bench.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            MeshHelper.CreateBox("Seat", bench.transform,
                new Vector3(0f, 0.44f, 0f), new Vector3(1.80f, 0.06f, 0.55f), _mats.WoodBrown);
            MeshHelper.CreateBox("LegL", bench.transform,
                new Vector3(-0.75f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.50f), _mats.CharcoalGray);
            MeshHelper.CreateBox("LegR", bench.transform,
                new Vector3(0.75f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.50f), _mats.CharcoalGray);
        }

        private void BuildCorridor(Transform parent, int floor, float fy)
        {
            GameObject corr = MeshHelper.CreateGroup("Corridor", parent);

            // Ceiling fluorescent light fixtures along corridor (photos 5 & 6)
            for (float z = 13.0f; z <= 41.0f; z += 4.6f)
            {
                bool withPointLight = Mathf.Approximately(z, 17.6f) || Mathf.Approximately(z, 31.4f);
                AddCeilingLight(corr.transform, new Vector3(0f, fy + _clearHeight - 0.03f, z), withPointLight);
            }

            // Floor 4 Entrance portal with double glass doors & sign (photo 49)
            if (floor == 4)
            {
                MeshHelper.CreateBox("Floor4PortalHeader", corr.transform,
                    new Vector3(0f, fy + 2.95f, 11.4f), new Vector3(BuildingSpec.CorridorHalfWidth * 2f, 0.95f, 0.16f), _mats.WarmWall);
                MeshHelper.CreateBox("Floor4GlassDoor_L", corr.transform,
                    new Vector3(-0.70f, fy + 1.15f, 11.4f), new Vector3(1.20f, 2.30f, 0.06f), _mats.ClearGlass);
                MeshHelper.CreateBox("Floor4GlassDoor_R", corr.transform,
                    new Vector3(0.70f, fy + 1.15f, 11.4f), new Vector3(1.20f, 2.30f, 0.06f), _mats.ClearGlass);
                MeshHelper.CreateTextSign("Floor4Sign", corr.transform,
                    new Vector3(0f, fy + 2.65f, 11.32f), new Vector3(0f, 0f, 0f),
                    "PISO #4 - LABS", _mats, new Color(0.10f, 0.28f, 0.66f), Color.white, 2.2f, 0.42f);
            }

            // Lime green accent study zone with built-in wooden study desk and bench (photos 27, 28)
            // Exclusively on classroom floors 1..3 (never on Planta Baja where Snack Kiosk stands)
            if (floor >= 1 && floor <= 3)
            {
                float studyZ = 28.5f;
                MeshHelper.CreateBox("LimeAccentWall", corr.transform,
                    new Vector3(1.68f, fy + _clearHeight * 0.5f, studyZ),
                    new Vector3(0.02f, _clearHeight - 0.08f, 4.2f), _mats.LimeGreen, false);
                MeshHelper.CreateBox("StudyDesk", corr.transform,
                    new Vector3(1.25f, fy + 0.74f, studyZ),
                    new Vector3(0.68f, 0.05f, 3.20f), _mats.WoodBrown);
                MeshHelper.CreateBox("StudyDeskLeg1", corr.transform,
                    new Vector3(0.95f, fy + 0.36f, studyZ - 1.4f),
                    new Vector3(0.06f, 0.72f, 0.55f), _mats.CharcoalGray);
                MeshHelper.CreateBox("StudyDeskLeg2", corr.transform,
                    new Vector3(0.95f, fy + 0.36f, studyZ + 1.4f),
                    new Vector3(0.06f, 0.72f, 0.55f), _mats.CharcoalGray);
                BuildStudentBench(corr.transform, new Vector3(0.70f, fy, studyZ), -90f);
            }

            // Recessed stainless steel refrigerated drinking water fountain (photos 20, 25)
            BuildWaterFountain(corr.transform, new Vector3(-1.64f, fy, 24.0f), 90f);

            // Recessed red fire hose cabinet with glass window (photos 24, 39)
            BuildFireCabinet(corr.transform, new Vector3(-1.64f, fy, 36.0f), 90f);

            // Waste & recycling bins placed neatly against corridor wall
            float binZ = floor == 0 ? 12.2f : 20.5f;
            MeshHelper.CreateBox("TrashBin_Blue", corr.transform,
                new Vector3(-1.45f, fy + 0.36f, binZ), new Vector3(0.36f, 0.72f, 0.36f), _mats.RoyalBlue);
            MeshHelper.CreateBox("TrashBin_Green", corr.transform,
                new Vector3(-1.45f, fy + 0.36f, binZ + 0.5f), new Vector3(0.36f, 0.72f, 0.36f), _mats.BolivianGreen);

            MeshHelper.CreateBox("CorridorEndHeader", corr.transform,
                new Vector3(0f, fy + _clearHeight - 0.25f, BuildingSpec.RearZoneStartZ),
                new Vector3(BuildingSpec.CorridorHalfWidth * 2f, 0.50f, 0.16f), _mats.WarmWall);
        }

        private void BuildWaterFountain(Transform parent, Vector3 pos, float rotY)
        {
            GameObject fountain = MeshHelper.CreateGroup("WaterFountain", parent, pos);
            fountain.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            MeshHelper.CreateBox("Cabinet", fountain.transform,
                new Vector3(0f, 0.85f, 0f), new Vector3(0.48f, 0.80f, 0.32f), _mats.WaterFountainSteel, false);
            MeshHelper.CreateBox("BasinUpper", fountain.transform,
                new Vector3(0f, 1.05f, 0.12f), new Vector3(0.42f, 0.12f, 0.36f), _mats.WaterFountainSteel, false);
            MeshHelper.CreateBox("BasinLower", fountain.transform,
                new Vector3(0f, 0.80f, 0.12f), new Vector3(0.40f, 0.10f, 0.34f), _mats.WaterFountainSteel, false);
            MeshHelper.CreateCylinder("SpoutUpper", fountain.transform,
                new Vector3(0f, 1.14f, 0.20f), new Vector3(0.04f, 0.08f, 0.04f), _mats.AluminumMetal, false);
            MeshHelper.CreateCylinder("SpoutLower", fountain.transform,
                new Vector3(0f, 0.88f, 0.20f), new Vector3(0.04f, 0.08f, 0.04f), _mats.AluminumMetal, false);
        }

        private void BuildFireCabinet(Transform parent, Vector3 pos, float rotY)
        {
            GameObject cabinet = MeshHelper.CreateGroup("FireCabinet", parent, pos);
            cabinet.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            MeshHelper.CreateBox("RedHousing", cabinet.transform,
                new Vector3(0f, 1.25f, 0f), new Vector3(0.12f, 0.95f, 0.75f), _mats.FireCabinet, false);
        }

        private void BuildLibrary(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject lib = MeshHelper.CreateGroup("Biblioteca_MarioGomber", parent);
            float wallX = maxX; // -1.70f (corridor wall)
            float clearH = _clearHeight;

            // Exterior corridor wall
            MeshHelper.CreateBox("LibraryExtWall", lib.transform,
                new Vector3(wallX, fy + clearH * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, clearH, zEnd - zStart), _mats.WarmWall);

            // 3D Silver lettering sign above library entrance (photo 61)
            MeshHelper.CreateBox("LibrarySignBoard", lib.transform,
                new Vector3(wallX + 0.11f, fy + 2.75f, 16.5f),
                new Vector3(0.04f, 0.65f, 4.2f), _mats.LibrarySign, false);

            // Folding accordion steel security grille (photo 62)
            MeshHelper.CreateBox("AccordionGrille", lib.transform,
                new Vector3(wallX + 0.10f, fy + 1.20f, 14.2f),
                new Vector3(0.05f, 2.30f, 1.60f), _mats.AccordionGrille, false);

            // Double glass entrance door with blue frame (photos 56, 57, 60)
            GameObject pivot = MeshHelper.CreateGroup("LibDoorPivot", lib.transform, new Vector3(wallX, fy, 16.0f));
            pivot.AddComponent<DoorController>().Configure(-85f);
            MeshHelper.CreateBox("LibDoorLeaf", pivot.transform,
                new Vector3(0f, 1.12f, 0.85f), new Vector3(0.06f, 2.25f, 1.70f), _mats.ClearGlass);
            MeshHelper.CreateBox("LibDoorFrame", pivot.transform,
                new Vector3(0f, 1.12f, 0.85f), new Vector3(0.08f, 2.25f, 0.08f), _mats.RoyalBlue);

            // Electronic anti-theft security sensor gates (photo 57)
            MeshHelper.CreateBox("SecurityGate1", lib.transform,
                new Vector3(wallX - 0.70f, fy + 0.75f, 15.4f), new Vector3(0.08f, 1.50f, 0.38f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("SecurityGate2", lib.transform,
                new Vector3(wallX - 0.70f, fy + 0.75f, 16.6f), new Vector3(0.08f, 1.50f, 0.38f), _mats.AluminumMetal, false);

            // Librarian circulation counter & PC
            MeshHelper.CreateBox("LibrarianCounter", lib.transform,
                new Vector3(wallX - 1.8f, fy + 0.55f, 14.5f), new Vector3(1.6f, 1.05f, 0.75f), _mats.WoodBrown, true);
            MeshHelper.CreateBox("LibMonitor", lib.transform,
                new Vector3(wallX - 1.8f, fy + 1.25f, 14.5f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);

            // Reading & study tables (photo 60)
            for (int t = 0; t < 3; t++)
            {
                float tz = 19.5f + t * 3.4f;
                MeshHelper.CreateBox($"StudyTable_{t}", lib.transform,
                    new Vector3(-4.6f, fy + 0.38f, tz), new Vector3(2.40f, 0.75f, 1.20f), _mats.WoodBrown, true);

                MeshHelper.CreateBox($"Chair_1_{t}", lib.transform, new Vector3(-5.3f, fy + 0.23f, tz - 0.85f), new Vector3(0.42f, 0.46f, 0.42f), _mats.RoyalBlue, true);
                MeshHelper.CreateBox($"Chair_2_{t}", lib.transform, new Vector3(-3.9f, fy + 0.23f, tz - 0.85f), new Vector3(0.42f, 0.46f, 0.42f), _mats.RoyalBlue, true);
                MeshHelper.CreateBox($"Chair_3_{t}", lib.transform, new Vector3(-5.3f, fy + 0.23f, tz + 0.85f), new Vector3(0.42f, 0.46f, 0.42f), _mats.RoyalBlue, true);
                MeshHelper.CreateBox($"Chair_4_{t}", lib.transform, new Vector3(-3.9f, fy + 0.23f, tz + 0.85f), new Vector3(0.42f, 0.46f, 0.42f), _mats.RoyalBlue, true);
            }

            // Metal book stack shelving filled with books (photo 60)
            for (int s = 0; s < 4; s++)
            {
                float sz = 19.0f + s * 3.2f;
                float sx = -6.4f;
                MeshHelper.CreateBox($"BookStack_{s}", lib.transform,
                    new Vector3(sx, fy + 1.15f, sz), new Vector3(0.65f, 2.25f, 2.60f), _mats.DarkMetal, true);

                Color[] bookColors = { Color.red, Color.blue, Color.green, new Color(0.8f, 0.6f, 0.1f), Color.black };
                for (int b = 0; b < 5; b++)
                {
                    MeshHelper.CreateBox($"Books_{s}_{b}", lib.transform,
                        new Vector3(sx, fy + 0.35f + b * 0.42f, sz),
                        new Vector3(0.55f, 0.30f, 2.45f), _mats.GetSignMaterial($"LIB_{s}_{b}", bookColors[b % bookColors.Length], Color.white), false);
                }
            }

            AddCeilingLight(lib.transform, new Vector3(-4.5f, fy + clearH - 0.03f, 16.0f), true);
            AddCeilingLight(lib.transform, new Vector3(-4.5f, fy + clearH - 0.03f, 24.0f), false);
        }

        private void BuildStudentServiceCounter(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject srv = MeshHelper.CreateGroup("StudentServiceCounter", parent);
            float wallX = minX; // 1.70f (corridor wall)
            float clearH = _clearHeight;

            float openZ0 = 14.0f;
            float openZ1 = 18.0f;
            float openMidZ = (openZ0 + openZ1) * 0.5f;

            MeshHelper.CreateBox("SrvWallPre", srv.transform,
                new Vector3(wallX, fy + clearH * 0.5f, (zStart + openZ0) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, clearH, openZ0 - zStart), _mats.WarmWall);
            MeshHelper.CreateBox("SrvWallPost", srv.transform,
                new Vector3(wallX, fy + clearH * 0.5f, (openZ1 + zEnd) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, clearH, zEnd - openZ1), _mats.WarmWall);
            MeshHelper.CreateBox("SrvWallLow", srv.transform,
                new Vector3(wallX, fy + 0.52f, openMidZ),
                new Vector3(BuildingSpec.WallThickness, 1.05f, openZ1 - openZ0), _mats.WarmWall);
            MeshHelper.CreateBox("SrvWallTop", srv.transform,
                new Vector3(wallX, fy + 2.85f, openMidZ),
                new Vector3(BuildingSpec.WallThickness, clearH - 2.45f, openZ1 - openZ0), _mats.WarmWall);

            // Polished service counter ledge (photo 37)
            MeshHelper.CreateBox("CounterLedge", srv.transform,
                new Vector3(wallX, fy + 1.05f, openMidZ),
                new Vector3(0.55f, 0.06f, openZ1 - openZ0 + 0.2f), _mats.WoodBrown);

            // Aluminum glass partition with document pass slot
            MeshHelper.CreateBox("GlassWindow", srv.transform,
                new Vector3(wallX, fy + 1.75f, openMidZ),
                new Vector3(0.06f, 1.35f, openZ1 - openZ0), _mats.ClearGlass, false);
            MeshHelper.CreateBox("PassSlot", srv.transform,
                new Vector3(wallX, fy + 1.15f, openMidZ),
                new Vector3(0.08f, 0.14f, 0.65f), _mats.AluminumMetal, false);

            // Queue management flat-screen TV mounted on wall above (photo 37)
            GameObject tv = MeshHelper.CreateBox("QueueTv", srv.transform,
                new Vector3(wallX - 0.12f, fy + 2.65f, openMidZ),
                new Vector3(0.06f, 0.75f, 1.30f), _mats.StudentTv, false);
            tv.transform.localEulerAngles = new Vector3(0f, 0f, 12f);

            MeshHelper.CreateTextSign("ServiceSign", srv.transform,
                new Vector3(wallX - 0.11f, fy + 3.15f, openMidZ), new Vector3(0f, 90f, 0f),
                "ATENCION AL ESTUDIANTE", _mats, new Color(0.10f, 0.28f, 0.66f), Color.white, 2.4f, 0.35f);

            // Waiting benches for students
            BuildStudentBench(srv.transform, new Vector3(0.75f, fy, 14.5f), 90f);
            BuildStudentBench(srv.transform, new Vector3(0.75f, fy, 17.5f), 90f);

            // Inside office desk & PCs
            MeshHelper.CreateBox("InsideDesk1", srv.transform,
                new Vector3(3.2f, fy + 0.38f, 15.0f), new Vector3(1.4f, 0.75f, 0.8f), _mats.DeskWhite);
            MeshHelper.CreateBox("InsideDesk2", srv.transform,
                new Vector3(3.2f, fy + 0.38f, 17.0f), new Vector3(1.4f, 0.75f, 0.8f), _mats.DeskWhite);
            MeshHelper.CreateBox("InsideMon1", srv.transform,
                new Vector3(2.8f, fy + 0.98f, 15.0f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);
            MeshHelper.CreateBox("InsideMon2", srv.transform,
                new Vector3(2.8f, fy + 0.98f, 17.0f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);

            AddCeilingLight(srv.transform, new Vector3(3.2f, fy + clearH - 0.03f, 16.0f), true);
        }

        private void BuildSnackKiosk(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject kiosk = MeshHelper.CreateGroup("SnackKioskPB", parent);
            float wallX = minX; // 1.70f (corridor wall)
            float clearH = _clearHeight;

            float openZ0 = 23.5f;
            float openZ1 = 28.5f;
            float openMidZ = (openZ0 + openZ1) * 0.5f;

            MeshHelper.CreateBox("KioskWallPre", kiosk.transform,
                new Vector3(wallX, fy + clearH * 0.5f, (zStart + openZ0) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, clearH, openZ0 - zStart), _mats.WarmWall);
            MeshHelper.CreateBox("KioskWallPost", kiosk.transform,
                new Vector3(wallX, fy + clearH * 0.5f, (openZ1 + zEnd) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, clearH, zEnd - openZ1), _mats.WarmWall);
            MeshHelper.CreateBox("KioskWallLow", kiosk.transform,
                new Vector3(wallX, fy + 0.50f, openMidZ),
                new Vector3(BuildingSpec.WallThickness, 1.0f, openZ1 - openZ0), _mats.WarmWall);
            MeshHelper.CreateBox("KioskWallTop", kiosk.transform,
                new Vector3(wallX, fy + 2.85f, openMidZ),
                new Vector3(BuildingSpec.WallThickness, clearH - 2.45f, openZ1 - openZ0), _mats.WarmWall);

            MeshHelper.CreateBox("KioskCounterLedge", kiosk.transform,
                new Vector3(wallX, fy + 1.0f, openMidZ),
                new Vector3(0.60f, 0.06f, openZ1 - openZ0 + 0.2f), _mats.WoodBrown);

            // Glass refrigerated drink cooler (photo 63)
            MeshHelper.CreateBox("DrinkCooler", kiosk.transform,
                new Vector3(3.4f, fy + 1.05f, 24.5f),
                new Vector3(0.70f, 2.10f, 0.90f), _mats.DrinkCooler, false);

            // Multi-tiered snack display shelves (photo 63)
            MeshHelper.CreateBox("SnackShelfRack", kiosk.transform,
                new Vector3(3.4f, fy + 0.90f, 27.0f),
                new Vector3(0.50f, 1.80f, 1.40f), _mats.DarkMetal, false);
            for (int s = 0; s < 4; s++)
            {
                MeshHelper.CreateBox($"SnackTier_{s}", kiosk.transform,
                    new Vector3(3.2f, fy + 0.40f + s * 0.38f, 27.0f),
                    new Vector3(0.40f, 0.18f, 1.30f), _mats.GetSignMaterial($"SNACK_{s}", Color.yellow, Color.red), false);
            }

            MeshHelper.CreateTextSign("KioskSign", kiosk.transform,
                new Vector3(wallX - 0.11f, fy + 2.85f, openMidZ), new Vector3(0f, 90f, 0f),
                "SNACK FICCT", _mats, new Color(0.85f, 0.15f, 0.15f), Color.white, 2.4f, 0.35f);

            AddCeilingLight(kiosk.transform, new Vector3(3.2f, fy + clearH - 0.03f, 26.0f), true);
        }

        private void BuildServerHallwayInterior(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject srv = MeshHelper.CreateGroup("ServerRoom_PB", parent);
            float wallX = maxX; // -1.70f (corridor wall)
            float clearH = _clearHeight;

            // Clear glass aluminum partition along corridor (photo 69)
            MeshHelper.CreateBox("GlassWall", srv.transform,
                new Vector3(wallX, fy + clearH * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(0.06f, clearH, zEnd - zStart), _mats.ClearGlass, false);
            MeshHelper.CreateBox("GlassWallMullion1", srv.transform,
                new Vector3(wallX, fy + clearH * 0.5f, zStart + 3.4f),
                new Vector3(0.10f, clearH, 0.10f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("GlassWallMullion2", srv.transform,
                new Vector3(wallX, fy + clearH * 0.5f, zStart + 6.8f),
                new Vector3(0.10f, clearH, 0.10f), _mats.AluminumMetal, false);

            // 4 Server racks with blinking indicator LEDs (photo 69)
            float midX = (minX + maxX) * 0.5f;
            for (int r = 0; r < 4; r++)
            {
                float rz = zStart + 2.0f + r * 1.8f;
                MeshHelper.CreateBox($"ServerRack_{r}", srv.transform,
                    new Vector3(midX, fy + 1.05f, rz), new Vector3(0.85f, 2.10f, 0.90f), _mats.DarkMetal);
                MeshHelper.CreateBox($"PatchLED_{r}", srv.transform,
                    new Vector3(midX + 0.44f, fy + 1.45f, rz),
                    new Vector3(0.04f, 0.20f, 0.65f), _mats.FluorescentGlow, false);
            }
        }

        private void BuildRoom(
            Transform parent,
            int floor,
            bool leftSide,
            int roomIndex,
            float fy,
            float minX,
            float maxX,
            float zStart,
            float zEnd)
        {
            string code = BuildingSpec.GetRoomCode(floor, leftSide, roomIndex);
            GameObject room = MeshHelper.CreateGroup($"Room_{code}", parent);

            float dir = leftSide ? -1f : 1f;
            float wallX = leftSide ? -BuildingSpec.CorridorHalfWidth : BuildingSpec.CorridorHalfWidth;

            if (floor == 0)
            {
                float extX = leftSide ? minX : maxX;
                MeshHelper.CreateBox("GroundExtWall", room.transform,
                    new Vector3(extX, fy + _clearHeight * 0.5f, (zStart + zEnd) * 0.5f),
                    new Vector3(0.18f, _clearHeight, zEnd - zStart), _mats.WarmWall);
            }

            MeshHelper.CreateBox("PartitionFront", room.transform,
                new Vector3((minX + maxX) * 0.5f, fy + _clearHeight * 0.5f, zStart),
                new Vector3(maxX - minX, _clearHeight, BuildingSpec.WallThickness), _mats.WarmWall);

            if (roomIndex == 2)
            {
                MeshHelper.CreateBox("PartitionRear", room.transform,
                    new Vector3((minX + maxX) * 0.5f, fy + _clearHeight * 0.5f, zEnd),
                    new Vector3(maxX - minX, _clearHeight, BuildingSpec.WallThickness), _mats.WarmWall);
            }

            float doorCenterZ = zStart + 1.65f;
            BuildCorridorWallWithAlcove(room.transform, fy, wallX, dir, zStart, zEnd, doorCenterZ, code);

            float innerMinX = Mathf.Min(minX, maxX) + 0.25f;
            float innerMaxX = Mathf.Max(minX, maxX) - 0.25f;

            if (floor == 4)
            {
                BuildComputerLabInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
            }
            else if (floor == 1 && !leftSide && roomIndex == 1)
            {
                BuildAuditoriumInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd);
            }
            else if (floor == 0)
            {
                BuildFacultyOfficesInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd);
            }
            else
            {
                BuildStandardClassroomInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
            }
        }

        private void BuildFacultyOfficesInterior(
            Transform parent,
            float fy,
            float minX,
            float maxX,
            float zStart,
            float zEnd)
        {
            GameObject office = MeshHelper.CreateGroup("FacultyOffices_PB", parent);
            float midX = (minX + maxX) * 0.5f;

            // Administrative wooden desks with computers (photo 41)
            MeshHelper.CreateBox("AdminDesk1", office.transform,
                new Vector3(minX + 1.6f, fy + 0.38f, zStart + 3.2f), new Vector3(1.6f, 0.75f, 0.85f), _mats.WoodBrown, true);
            MeshHelper.CreateBox("AdminDesk2", office.transform,
                new Vector3(maxX - 1.6f, fy + 0.38f, zStart + 3.2f), new Vector3(1.6f, 0.75f, 0.85f), _mats.WoodBrown, true);

            MeshHelper.CreateBox("DeskPC1", office.transform,
                new Vector3(minX + 1.6f, fy + 0.95f, zStart + 3.2f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);
            MeshHelper.CreateBox("DeskPC2", office.transform,
                new Vector3(maxX - 1.6f, fy + 0.95f, zStart + 3.2f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);

            // Metal filing cabinets (photo 41)
            MeshHelper.CreateBox("FileCabinet1", office.transform,
                new Vector3(minX + 0.55f, fy + 0.75f, zEnd - 1.4f), new Vector3(0.55f, 1.50f, 0.65f), _mats.DarkMetal, true);
            MeshHelper.CreateBox("FileCabinet2", office.transform,
                new Vector3(minX + 1.15f, fy + 0.75f, zEnd - 1.4f), new Vector3(0.55f, 1.50f, 0.65f), _mats.DarkMetal, true);

            // Meeting table with chairs
            MeshHelper.CreateBox("OfficeMeetingTable", office.transform,
                new Vector3(midX, fy + 0.38f, zStart + 7.2f), new Vector3(2.40f, 0.75f, 1.10f), _mats.WoodBrown, true);

            for (int i = -1; i <= 1; i += 2)
            {
                MeshHelper.CreateBox($"OfficeChair_{i}_A", office.transform,
                    new Vector3(midX + i * 0.8f, fy + 0.44f, zStart + 6.3f), new Vector3(0.45f, 0.45f, 0.45f), _mats.RoyalBlue, true);
                MeshHelper.CreateBox($"OfficeChair_{i}_B", office.transform,
                    new Vector3(midX + i * 0.8f, fy + 0.44f, zStart + 8.1f), new Vector3(0.45f, 0.45f, 0.45f), _mats.RoyalBlue, true);
            }

            // Blue mailbox & bulletin board on wall (photo 41)
            MeshHelper.CreateBox("BlueMailbox", office.transform,
                new Vector3(minX + 0.08f, fy + 1.45f, zStart + 1.5f), new Vector3(0.08f, 0.45f, 0.35f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("OfficeNoticeBoard", office.transform,
                new Vector3(maxX - 0.08f, fy + 1.65f, zStart + 5.5f), new Vector3(0.04f, 1.10f, 2.20f), _mats.CorkBoard, false);

            AddCeilingLight(office.transform, new Vector3(midX, fy + _clearHeight - 0.03f, zStart + 3.5f), true);
            AddCeilingLight(office.transform, new Vector3(midX, fy + _clearHeight - 0.03f, zEnd - 2.5f), false);
        }

        private void BuildCorridorWallWithAlcove(
            Transform parent,
            float fy,
            float wallX,
            float intoRoomDir,
            float zStart,
            float zEnd,
            float doorZ,
            string roomCode)
        {
            float alcoveHalf = BuildingSpec.DoorWidth * 0.5f + 0.14f;
            float alcoveZ0 = doorZ - alcoveHalf;
            float alcoveZ1 = doorZ + alcoveHalf;
            float alcoveWallX = wallX + intoRoomDir * BuildingSpec.AlcoveDepth;

            if (alcoveZ0 - zStart > 0.05f)
            {
                MeshHelper.CreateBox("CorrWall_Pre", parent,
                    new Vector3(wallX, fy + _clearHeight * 0.5f, (zStart + alcoveZ0) * 0.5f),
                    new Vector3(BuildingSpec.WallThickness, _clearHeight, alcoveZ0 - zStart), _mats.WarmWall);
            }

            float postLen = zEnd - alcoveZ1;
            float postMidZ = (alcoveZ1 + zEnd) * 0.5f;
            float winW = Mathf.Min(1.85f, postLen - 1.4f);
            float winZ0 = postMidZ - winW * 0.5f;
            float winZ1 = postMidZ + winW * 0.5f;

            MeshHelper.CreateBox("CorrWall_PostLow", parent,
                new Vector3(wallX, fy + 1.18f, postMidZ),
                new Vector3(BuildingSpec.WallThickness, 2.36f, postLen), _mats.WarmWall);

            MeshHelper.CreateBox("CorrWall_PostTop", parent,
                new Vector3(wallX, fy + 3.20f, postMidZ),
                new Vector3(BuildingSpec.WallThickness, 0.52f, postLen), _mats.WarmWall);

            MeshHelper.CreateBox("CorrWall_WinSideA", parent,
                new Vector3(wallX, fy + 2.65f, (alcoveZ1 + winZ0) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, 0.58f, winZ0 - alcoveZ1), _mats.WarmWall);

            MeshHelper.CreateBox("CorrWall_WinSideB", parent,
                new Vector3(wallX, fy + 2.65f, (winZ1 + zEnd) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, 0.58f, zEnd - winZ1), _mats.WarmWall);

            MeshHelper.CreateBox("ClerestoryGlass", parent,
                new Vector3(wallX, fy + 2.65f, postMidZ),
                new Vector3(0.04f, 0.55f, winW), _mats.ClearGlass, false);
            MeshHelper.CreateBox("ClerestoryMullionA", parent,
                new Vector3(wallX, fy + 2.65f, postMidZ - winW * 0.16f),
                new Vector3(0.06f, 0.56f, 0.04f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("ClerestoryMullionB", parent,
                new Vector3(wallX, fy + 2.65f, postMidZ + winW * 0.16f),
                new Vector3(0.06f, 0.56f, 0.04f), _mats.AluminumMetal, false);

            float cheekCenterX = wallX + intoRoomDir * (BuildingSpec.AlcoveDepth * 0.5f);
            MeshHelper.CreateBox("AlcoveCheek_A", parent,
                new Vector3(cheekCenterX, fy + _clearHeight * 0.5f, alcoveZ0),
                new Vector3(BuildingSpec.AlcoveDepth, _clearHeight, 0.14f), _mats.WarmWall);
            MeshHelper.CreateBox("AlcoveCheek_B", parent,
                new Vector3(cheekCenterX, fy + _clearHeight * 0.5f, alcoveZ1),
                new Vector3(BuildingSpec.AlcoveDepth, _clearHeight, 0.14f), _mats.WarmWall);
            MeshHelper.CreateBox("AlcoveHeader", parent,
                new Vector3(alcoveWallX, fy + BuildingSpec.DoorHeight + (_clearHeight - BuildingSpec.DoorHeight) * 0.5f, doorZ),
                new Vector3(BuildingSpec.WallThickness, _clearHeight - BuildingSpec.DoorHeight, alcoveHalf * 2f), _mats.WarmWall);

            // Interactive wooden door
            GameObject pivot = MeshHelper.CreateGroup("DoorPivot", parent,
                new Vector3(alcoveWallX, fy, doorZ - BuildingSpec.DoorWidth * 0.5f));
            pivot.AddComponent<DoorController>().Configure(intoRoomDir < 0 ? -88f : 88f);

            MeshHelper.CreateBox("DoorLeaf", pivot.transform,
                new Vector3(0f, BuildingSpec.DoorHeight * 0.5f, BuildingSpec.DoorWidth * 0.5f),
                new Vector3(0.06f, BuildingSpec.DoorHeight, BuildingSpec.DoorWidth), _mats.DarkWoodDoor);

            // Blue room plaque & schedule holder (photos 5 & 6)
            float signX = wallX - intoRoomDir * 0.105f;
            float signRotY = intoRoomDir < 0 ? -90f : 90f;
            MeshHelper.CreateTextSign("RoomPlaque", parent,
                new Vector3(signX, fy + 2.65f, alcoveZ0 - 0.25f),
                new Vector3(0f, signRotY, 0f),
                roomCode, _mats, new Color(0.10f, 0.28f, 0.66f), Color.white, 0.42f, 0.24f);

            MeshHelper.CreateBox("ScheduleHolder", parent,
                new Vector3(signX, fy + 1.55f, alcoveZ1 + 0.38f),
                new Vector3(0.03f, 0.72f, 0.38f), _mats.RoyalBlue, false);
        }

        private void BuildStandardClassroomInterior(
            Transform parent,
            float fy,
            float minX,
            float maxX,
            float zStart,
            float zEnd,
            bool leftSide)
        {
            GameObject room = MeshHelper.CreateGroup("ClassroomInterior", parent);
            float midX = (minX + maxX) * 0.5f;

            // Front acrylic whiteboard with marker diagrams (photos 09, 44)
            MeshHelper.CreateBox("Whiteboard", room.transform,
                new Vector3(midX, fy + 1.65f, zStart + 0.14f),
                new Vector3(3.6f, 1.30f, 0.05f), _mats.WhiteboardDrawn, false);
            MeshHelper.CreateBox("MarkerTray", room.transform,
                new Vector3(midX, fy + 0.98f, zStart + 0.18f),
                new Vector3(3.6f, 0.04f, 0.10f), _mats.AluminumMetal, false);

            // Ceiling drop projection screen at front
            MeshHelper.CreateBox("ScreenHousing", room.transform,
                new Vector3(midX, fy + _clearHeight - 0.15f, zStart + 0.35f),
                new Vector3(3.2f, 0.12f, 0.12f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("DropScreen", room.transform,
                new Vector3(midX, fy + _clearHeight - 1.10f, zStart + 0.35f),
                new Vector3(2.9f, 1.80f, 0.02f), _mats.DeskWhite, false);

            // Ceiling video projector on drop tube (photo 08)
            BuildVideoProjector(room.transform, new Vector3(midX, fy + _clearHeight - 0.55f, zStart + 4.8f));

            // Teacher desk & chair
            MeshHelper.CreateBox("TeacherDesk", room.transform,
                new Vector3(midX + (leftSide ? 1.6f : -1.6f), fy + 0.38f, zStart + 1.25f),
                new Vector3(1.3f, 0.76f, 0.70f), _mats.WoodBrown);

            // Student seating: rows of blue student arm-desks (pupitres universitarios) (photos 08, 09, 44)
            float startX = minX + 0.9f;
            float stepX = (maxX - minX - 1.8f) / 3f;
            for (int row = 0; row < 5; row++)
            {
                float rz = zStart + 2.8f + row * 1.35f;
                if (rz > zEnd - 0.8f) break;
                for (int col = 0; col < 4; col++)
                {
                    float rx = startX + col * stepX;
                    BuildPupitreArmDesk(room.transform, new Vector3(rx, fy, rz));
                }
            }

            // Split AC unit on side wall (photo 10)
            MeshHelper.CreateBox("SplitAC_Indoor", room.transform,
                new Vector3(leftSide ? minX + 0.14f : maxX - 0.14f, fy + 2.85f, zStart + 3.0f),
                new Vector3(0.24f, 0.30f, 1.15f), _mats.DeskWhite, false);

            // Pleated royal blue curtains on window wall (photos 10, 44)
            float windowWallX = leftSide ? minX + 0.04f : maxX - 0.04f;
            MeshHelper.CreateBox("RoyalBlueCurtain", room.transform,
                new Vector3(windowWallX, fy + _clearHeight * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(0.10f, _clearHeight - 0.02f, zEnd - zStart - 0.25f), _mats.RoyalBlueCurtain, false);

            AddCeilingLight(room.transform, new Vector3(midX, fy + _clearHeight - 0.03f, zStart + 3.4f), false);
            AddCeilingLight(room.transform, new Vector3(midX, fy + _clearHeight - 0.03f, zEnd - 2.6f), false);
        }

        private void BuildPupitreArmDesk(Transform parent, Vector3 basePos)
        {
            GameObject desk = MeshHelper.CreateGroup("Pupitre", parent, basePos);

            MeshHelper.CreateBox("Seat", desk.transform,
                new Vector3(0f, 0.44f, 0f), new Vector3(0.44f, 0.05f, 0.42f), _mats.RoyalBlue, true);
            MeshHelper.CreateBox("Backrest", desk.transform,
                new Vector3(0f, 0.72f, 0.22f), new Vector3(0.44f, 0.32f, 0.05f), _mats.RoyalBlue, true);
            MeshHelper.CreateBox("ArmPalette", desk.transform,
                new Vector3(0.26f, 0.68f, -0.08f), new Vector3(0.32f, 0.04f, 0.52f), _mats.WoodBrown, true);
            MeshHelper.CreateBox("LegFrame", desk.transform,
                new Vector3(0f, 0.22f, 0f), new Vector3(0.48f, 0.44f, 0.48f), _mats.CharcoalGray, false);
        }

        private void BuildAuditoriumInterior(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject aud = MeshHelper.CreateGroup("Auditorium_FICCT", parent);
            float midX = (minX + maxX) * 0.5f;

            // Raised wooden stage platform (0.42m high) (photo 46)
            float stageZ = zStart + 2.4f;
            MeshHelper.CreateBox("StagePlatform", aud.transform,
                new Vector3(midX, fy + 0.21f, stageZ),
                new Vector3(maxX - minX - 0.6f, 0.42f, 3.8f), _mats.WoodBrown);

            MeshHelper.CreateBox("StageStep1_L", aud.transform,
                new Vector3(minX + 0.6f, fy + 0.10f, stageZ + 2.1f), new Vector3(0.9f, 0.20f, 0.45f), _mats.WoodBrown);
            MeshHelper.CreateBox("StageStep2_L", aud.transform,
                new Vector3(minX + 0.6f, fy + 0.20f, stageZ + 1.8f), new Vector3(0.9f, 0.20f, 0.45f), _mats.WoodBrown);

            // Speaker podium / lectern with microphone (photo 46)
            GameObject podium = MeshHelper.CreateBox("Podium", aud.transform,
                new Vector3(midX, fy + 0.42f + 0.55f, zStart + 2.2f),
                new Vector3(0.70f, 1.10f, 0.55f), _mats.DarkWoodDoor);
            MeshHelper.CreateCylinder("Microphone", podium.transform,
                new Vector3(0f, 0.62f, 0.15f), new Vector3(0.02f, 0.22f, 0.02f), _mats.DarkMetal, false);

            // Ceremonial flags on pedestals: Bolivia (Left) and Santa Cruz (Right) (photo 46)
            BuildCeremonialFlag(aud.transform, new Vector3(midX - 1.8f, fy + 0.42f, zStart + 1.5f), true);
            BuildCeremonialFlag(aud.transform, new Vector3(midX + 1.8f, fy + 0.42f, zStart + 1.5f), false);

            // Large projection screen hanging over stage center (photo 46)
            MeshHelper.CreateBox("ScreenHousing", aud.transform,
                new Vector3(midX, fy + _clearHeight - 0.15f, zStart + 0.6f),
                new Vector3(3.8f, 0.15f, 0.15f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("ProjectionScreen", aud.transform,
                new Vector3(midX, fy + _clearHeight - 1.25f, zStart + 0.6f),
                new Vector3(3.5f, 2.10f, 0.02f), _mats.DeskWhite, false);

            BuildVideoProjector(aud.transform, new Vector3(midX, fy + _clearHeight - 0.55f, zStart + 5.5f));

            // Audience seating: 4 rows of auditorium seats
            for (int r = 0; r < 4; r++)
            {
                float rz = zStart + 5.2f + r * 1.35f;
                for (int c = 0; c < 5; c++)
                {
                    float cx = minX + 1.2f + c * 1.15f;
                    MeshHelper.CreateBox($"AudSeat_{r}_{c}", aud.transform,
                        new Vector3(cx, fy + 0.38f, rz), new Vector3(0.55f, 0.45f, 0.45f), _mats.RoyalBlue, true);
                    MeshHelper.CreateBox($"AudBack_{r}_{c}", aud.transform,
                        new Vector3(cx, fy + 0.68f, rz + 0.22f), new Vector3(0.55f, 0.45f, 0.08f), _mats.RoyalBlue, true);
                }
            }

            AddCeilingLight(aud.transform, new Vector3(midX, fy + _clearHeight - 0.03f, zStart + 3.0f), true);
            AddCeilingLight(aud.transform, new Vector3(midX, fy + _clearHeight - 0.03f, zEnd - 2.5f), false);
        }

        private void BuildCeremonialFlag(Transform parent, Vector3 basePos, bool isBolivia)
        {
            GameObject flag = MeshHelper.CreateGroup(isBolivia ? "Flag_Bolivia" : "Flag_SantaCruz", parent, basePos);

            MeshHelper.CreateCylinder("BasePedestal", flag.transform,
                new Vector3(0f, 0.08f, 0f), new Vector3(0.35f, 0.08f, 0.35f), _mats.BronzePlaque, false);
            MeshHelper.CreateCylinder("Staff", flag.transform,
                new Vector3(0f, 1.25f, 0f), new Vector3(0.04f, 1.25f, 0.04f), _mats.BronzePlaque, false);
            MeshHelper.CreateCylinder("Finial", flag.transform,
                new Vector3(0f, 2.52f, 0f), new Vector3(0.06f, 0.06f, 0.06f), _mats.BronzePlaque, false);

            if (isBolivia)
            {
                MeshHelper.CreateBox("StripeRed", flag.transform, new Vector3(0.32f, 2.15f, 0f), new Vector3(0.60f, 0.25f, 0.02f), _mats.BolivianRed, false);
                MeshHelper.CreateBox("StripeYellow", flag.transform, new Vector3(0.32f, 1.90f, 0f), new Vector3(0.60f, 0.25f, 0.02f), _mats.BolivianYellow, false);
                MeshHelper.CreateBox("StripeGreen", flag.transform, new Vector3(0.32f, 1.65f, 0f), new Vector3(0.60f, 0.25f, 0.02f), _mats.BolivianGreen, false);
            }
            else
            {
                MeshHelper.CreateBox("StripeGreen1", flag.transform, new Vector3(0.32f, 2.15f, 0f), new Vector3(0.60f, 0.25f, 0.02f), _mats.SantaCruzGreen, false);
                MeshHelper.CreateBox("StripeWhite", flag.transform, new Vector3(0.32f, 1.90f, 0f), new Vector3(0.60f, 0.25f, 0.02f), _mats.DeskWhite, false);
                MeshHelper.CreateBox("StripeGreen2", flag.transform, new Vector3(0.32f, 1.65f, 0f), new Vector3(0.60f, 0.25f, 0.02f), _mats.SantaCruzGreen, false);
            }
        }

        private void BuildVideoProjector(Transform parent, Vector3 pos)
        {
            GameObject proj = MeshHelper.CreateGroup("CeilingProjector", parent, pos);
            MeshHelper.CreateCylinder("DropTube", proj.transform,
                new Vector3(0f, 0.35f, 0f), new Vector3(0.04f, 0.35f, 0.04f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("ProjectorBody", proj.transform,
                new Vector3(0f, 0f, 0f), new Vector3(0.36f, 0.12f, 0.28f), _mats.DeskWhite, false);
            MeshHelper.CreateCylinder("Lens", proj.transform,
                new Vector3(0.08f, -0.01f, -0.15f), new Vector3(0.07f, 0.04f, 0.07f), _mats.ClearGlass, false);
        }

        private void BuildComputerLabInterior(
            Transform parent,
            float fy,
            float minX,
            float maxX,
            float zStart,
            float zEnd,
            bool leftSide)
        {
            GameObject lab = MeshHelper.CreateGroup("ComputerLabInterior", parent);
            float midX = (minX + maxX) * 0.5f;
            float windowWallX = leftSide ? minX + 0.04f : maxX - 0.04f;

            // Pleated royal blue curtains (photo 48)
            MeshHelper.CreateBox("LabCurtain", lab.transform,
                new Vector3(windowWallX, fy + _clearHeight * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(0.10f, _clearHeight - 0.02f, zEnd - zStart - 0.25f), _mats.RoyalBlueCurtain, false);

            // Front Whiteboard & projection screen (photo 52)
            MeshHelper.CreateBox("LabWhiteboard", lab.transform,
                new Vector3(midX, fy + 1.65f, zStart + 0.14f),
                new Vector3(3.6f, 1.30f, 0.05f), _mats.WhiteboardDrawn, false);
            MeshHelper.CreateBox("LabProjScreen", lab.transform,
                new Vector3(midX, fy + _clearHeight - 1.10f, zStart + 0.40f),
                new Vector3(3.2f, 1.90f, 0.02f), _mats.DeskWhite, false);
            BuildVideoProjector(lab.transform, new Vector3(midX, fy + _clearHeight - 0.55f, zStart + 4.5f));

            MeshHelper.CreateBox("InstructorDesk", lab.transform,
                new Vector3(midX + (leftSide ? 1.8f : -1.8f), fy + 0.38f, zStart + 1.15f),
                new Vector3(1.4f, 0.76f, 0.70f), _mats.DeskWhite, false);

            // 5 rows of PC workstations in 2 banks (matching photos 47, 48, 52)
            const int rows = 5;
            const int perSideBank = 4;
            float pcSpacing = 0.74f;
            float leftBankStart = midX - 0.55f - (perSideBank - 0.5f) * pcSpacing;
            float rightBankStart = midX + 0.55f + 0.5f * pcSpacing;

            for (int r = 0; r < rows; r++)
            {
                float rz = zStart + 2.35f + r * 1.48f;
                float bankWidth = perSideBank * pcSpacing;
                CreateLabDeskBank(lab.transform, midX - 0.55f - bankWidth * 0.5f, fy, rz, bankWidth);
                CreateLabDeskBank(lab.transform, midX + 0.55f + bankWidth * 0.5f, fy, rz, bankWidth);

                // Plastic cable conduits along floor (photo 48)
                MeshHelper.CreateBox($"CableTrayL_{r}", lab.transform,
                    new Vector3(midX - 0.55f - bankWidth * 0.5f, fy + 0.03f, rz),
                    new Vector3(bankWidth, 0.06f, 0.08f), _mats.DeskWhite, false);
                MeshHelper.CreateBox($"CableTrayR_{r}", lab.transform,
                    new Vector3(midX + 0.55f + bankWidth * 0.5f, fy + 0.03f, rz),
                    new Vector3(bankWidth, 0.06f, 0.08f), _mats.DeskWhite, false);

                for (int c = 0; c < perSideBank; c++)
                {
                    CreateWorkstation(lab.transform, leftBankStart + c * pcSpacing, fy, rz);
                    CreateWorkstation(lab.transform, rightBankStart + c * pcSpacing, fy, rz);
                }
            }

            // Split AC
            MeshHelper.CreateBox("LabAC", lab.transform,
                new Vector3(windowWallX + (leftSide ? 0.14f : -0.14f), fy + 2.95f, zStart + 2.2f),
                new Vector3(0.24f, 0.30f, 1.15f), _mats.DeskWhite, false);

            AddCeilingLight(lab.transform, new Vector3(midX - 1.4f, fy + _clearHeight - 0.03f, zStart + 3.4f), true);
            AddCeilingLight(lab.transform, new Vector3(midX + 1.4f, fy + _clearHeight - 0.03f, zStart + 3.4f), false);
            AddCeilingLight(lab.transform, new Vector3(midX - 1.4f, fy + _clearHeight - 0.03f, zEnd - 2.6f), false);
            AddCeilingLight(lab.transform, new Vector3(midX + 1.4f, fy + _clearHeight - 0.03f, zEnd - 2.6f), false);
        }

        private void CreateLabDeskBank(Transform parent, float centerX, float fy, float rz, float width)
        {
            MeshHelper.CreateBox("DeskTop", parent,
                new Vector3(centerX, fy + 0.74f, rz), new Vector3(width, 0.05f, 0.62f), _mats.DeskWhite, true);
            MeshHelper.CreateBox("DeskBlueEdge", parent,
                new Vector3(centerX, fy + 0.74f, rz + 0.31f), new Vector3(width, 0.05f, 0.03f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("DeskLegL", parent,
                new Vector3(centerX - width * 0.46f, fy + 0.36f, rz), new Vector3(0.05f, 0.72f, 0.54f), _mats.AluminumMetal, true);
            MeshHelper.CreateBox("DeskLegR", parent,
                new Vector3(centerX + width * 0.46f, fy + 0.36f, rz), new Vector3(0.05f, 0.72f, 0.54f), _mats.AluminumMetal, true);
        }

        private void CreateWorkstation(Transform parent, float x, float fy, float rz)
        {
            MeshHelper.CreateBox("MonStand", parent, new Vector3(x, fy + 0.84f, rz - 0.14f), new Vector3(0.14f, 0.14f, 0.10f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Monitor", parent, new Vector3(x, fy + 0.99f, rz - 0.12f), new Vector3(0.48f, 0.30f, 0.04f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Screen", parent, new Vector3(x, fy + 0.99f, rz - 0.098f), new Vector3(0.44f, 0.26f, 0.01f), _mats.MonitorScreen, false);
            MeshHelper.CreateBox("Tower", parent, new Vector3(x + 0.26f, fy + 0.92f, rz - 0.08f), new Vector3(0.15f, 0.34f, 0.32f), _mats.CharcoalGray, true);
            MeshHelper.CreateBox("Keyboard", parent, new Vector3(x - 0.04f, fy + 0.775f, rz + 0.10f), new Vector3(0.36f, 0.02f, 0.13f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("ChairSeat", parent, new Vector3(x, fy + 0.44f, rz + 0.52f), new Vector3(0.38f, 0.04f, 0.38f), _mats.RoyalBlue, true);
            MeshHelper.CreateBox("ChairBack", parent, new Vector3(x, fy + 0.66f, rz + 0.70f), new Vector3(0.38f, 0.36f, 0.04f), _mats.RoyalBlue, true);
        }

        private void BuildRearBathrooms(Transform parent, int floor, float fy, float wallLimitX)
        {
            float z0 = BuildingSpec.RearZoneStartZ;
            float z1 = BuildingSpec.RearZoneEndZ - 0.4f;

            BuildBathroomWing(parent, $"Bathroom_Left_F{floor}", fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, z0, z1, true, floor == 4 ? "BANO" : "DAMAS");

            if (floor <= 3)
            {
                BuildBathroomWing(parent, $"Bathroom_Right_F{floor}", fy, BuildingSpec.CorridorHalfWidth, wallLimitX, z0, z1, false, "VARONES");
            }
            else
            {
                BuildServerRoomWing(parent, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, z0, z1);
            }
        }

        private void BuildBathroomWing(Transform parent, string name, float fy, float minX, float maxX, float z0, float z1, bool leftSide, string label)
        {
            GameObject bath = MeshHelper.CreateGroup(name, parent);
            float dir = leftSide ? -1f : 1f;
            float wallX = leftSide ? -BuildingSpec.CorridorHalfWidth : BuildingSpec.CorridorHalfWidth;
            float doorZ = z0 + 1.4f;

            MeshHelper.CreateBox("BathDoorHeader", bath.transform,
                new Vector3(wallX, fy + 2.85f, doorZ),
                new Vector3(BuildingSpec.WallThickness, _clearHeight - 2.25f, 1.3f), _mats.BathroomTile);
            MeshHelper.CreateBox("BathCorrWall", bath.transform,
                new Vector3(wallX, fy + _clearHeight * 0.5f, (doorZ + 0.65f + z1) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, _clearHeight, z1 - (doorZ + 0.65f)), _mats.BathroomTile);

            MeshHelper.CreateTextSign("BathSign", bath.transform,
                new Vector3(wallX - dir * 0.11f, fy + 2.55f, doorZ),
                new Vector3(0f, dir < 0 ? -90f : 90f, 0f),
                label, _mats, new Color(0.10f, 0.28f, 0.66f), Color.white, 0.58f, 0.26f);

            GameObject pivot = MeshHelper.CreateGroup("BathDoorPivot", bath.transform, new Vector3(wallX, fy, doorZ - 0.55f));
            pivot.AddComponent<DoorController>().Configure(dir < 0 ? -85f : 85f);
            MeshHelper.CreateBox("BathDoor", pivot.transform,
                new Vector3(0f, 1.10f, 0.55f), new Vector3(0.06f, 2.20f, 1.10f), _mats.DarkWoodDoor);

            // Polished speckled granite washbasin vanity counter (photo 22)
            float sinkX = wallX + dir * 0.75f;
            float sinkZ = z0 + 4.2f;
            float counterLen = 3.2f;
            MeshHelper.CreateBox("GraniteVanityCounter", bath.transform,
                new Vector3(sinkX, fy + 0.85f, sinkZ),
                new Vector3(0.65f, 0.08f, counterLen), _mats.GraniteSpeckled);
            MeshHelper.CreateBox("VanityBase", bath.transform,
                new Vector3(sinkX, fy + 0.40f, sinkZ),
                new Vector3(0.60f, 0.80f, counterLen), _mats.WarmWall);

            for (int b = 0; b < 3; b++)
            {
                float bz = sinkZ - 1.0f + b * 1.0f;
                MeshHelper.CreateBox($"PorcelainBasin_{b}", bath.transform,
                    new Vector3(sinkX, fy + 0.86f, bz), new Vector3(0.42f, 0.04f, 0.55f), _mats.CeramicWhite, false);
                MeshHelper.CreateCylinder($"Faucet_{b}", bath.transform,
                    new Vector3(sinkX - dir * 0.18f, fy + 0.96f, bz), new Vector3(0.03f, 0.14f, 0.03f), _mats.AluminumMetal, false);
            }

            // Large continuous mirror (photo 22)
            MeshHelper.CreateBox("VanityMirror", bath.transform,
                new Vector3(wallX + dir * 0.08f, fy + 1.55f, sinkZ),
                new Vector3(0.04f, 0.95f, counterLen), _mats.ClearGlass, false);
            MeshHelper.CreateBox("MirrorFrame", bath.transform,
                new Vector3(wallX + dir * 0.08f, fy + 1.55f, sinkZ),
                new Vector3(0.06f, 1.02f, counterLen + 0.08f), _mats.AluminumMetal, false);

            // Wall-mounted ceramic urinals with chrome flush valves (photo 22)
            if (label == "VARONES")
            {
                float urinalX = minX + 0.25f;
                for (int u = 0; u < 3; u++)
                {
                    float uz = z0 + 2.5f + u * 1.1f;
                    MeshHelper.CreateBox($"UrinalBody_{u}", bath.transform,
                        new Vector3(urinalX, fy + 0.65f, uz), new Vector3(0.35f, 0.65f, 0.35f), _mats.CeramicWhite, true);
                    MeshHelper.CreateCylinder($"UrinalPipe_{u}", bath.transform,
                        new Vector3(urinalX, fy + 1.15f, uz), new Vector3(0.03f, 0.25f, 0.03f), _mats.AluminumMetal, false);
                }
            }

            // Private toilet cubicles with white laminated doors (photos 23, 26)
            float outerX = leftSide ? minX + 0.9f : maxX - 0.9f;
            for (int c = 0; c < 3; c++)
            {
                float cz = z0 + 2.4f + c * 1.45f;
                MeshHelper.CreateBox($"CubicleDiv_{c}", bath.transform,
                    new Vector3(outerX, fy + 1.05f, cz + 0.70f), new Vector3(1.6f, 2.05f, 0.05f), _mats.Whiteboard, true);
                MeshHelper.CreateBox($"CubicleDoor_{c}", bath.transform,
                    new Vector3(outerX - (leftSide ? -0.75f : 0.75f), fy + 1.05f, cz), new Vector3(0.04f, 1.95f, 0.85f), _mats.Whiteboard, true);

                MeshHelper.CreateBox($"ToiletBowl_{c}", bath.transform,
                    new Vector3(outerX + (leftSide ? -0.4f : 0.4f), fy + 0.22f, cz), new Vector3(0.45f, 0.44f, 0.38f), _mats.CeramicWhite, true);
                MeshHelper.CreateBox($"ToiletTank_{c}", bath.transform,
                    new Vector3(outerX + (leftSide ? -0.65f : 0.65f), fy + 0.55f, cz), new Vector3(0.22f, 0.45f, 0.38f), _mats.CeramicWhite, true);
            }

            AddCeilingLight(bath.transform, new Vector3(sinkX, fy + _clearHeight - 0.03f, sinkZ), true);
            AddCeilingLight(bath.transform, new Vector3((minX + maxX) * 0.5f, fy + _clearHeight - 0.03f, (z0 + z1) * 0.5f), false);
        }

        private void BuildServerRoomWing(Transform parent, float fy, float minX, float maxX, float z0, float z1)
        {
            GameObject srv = MeshHelper.CreateGroup("ServerRoom_F4", parent);
            MeshHelper.CreateBox("ServerWall", srv.transform,
                new Vector3(minX, fy + _clearHeight * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, _clearHeight, z1 - z0), _mats.WarmWall);
            for (int r = 0; r < 4; r++)
            {
                MeshHelper.CreateBox($"Rack_{r}", srv.transform,
                    new Vector3((minX + maxX) * 0.5f, fy + 1.05f, z0 + 1.8f + r * 1.25f),
                    new Vector3(0.95f, 2.10f, 0.80f), _mats.DarkMetal);
            }
        }

        private void AddCeilingLight(Transform parent, Vector3 pos, bool withPointLight)
        {
            MeshHelper.CreateBox("FluorescentTube", parent, pos, new Vector3(0.18f, 0.05f, 1.25f), _mats.FluorescentGlow, false);
            if (withPointLight)
            {
                var lightObj = new GameObject("CeilingPointLight");
                lightObj.transform.SetParent(parent, false);
                lightObj.transform.localPosition = pos - new Vector3(0f, 0.45f, 0f);
                var light = lightObj.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.96f, 0.98f, 1.0f);
                light.intensity = 1.05f;
                light.range = 15f;
            }
        }
    }
}
