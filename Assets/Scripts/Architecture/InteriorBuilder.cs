using System.Collections.Generic;
using UnityEngine;
using FicctModulo236.Interaction;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Builds all 5 interior floors of Módulo 236 (FICCT - UAGRM) matching the interior reference photos:
    /// bright white ceilings, porcelain tiled floors, dark charcoal 2-elevator core with visible call panels,
    /// green-glass offices, bright corridor with recessed classroom alcoves & plaques, and 4th-floor computer labs.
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

            // Back & side charcoal enclosure of the 2-elevator shaft (fully sealed Z = 3.8 to 11.4m)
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

            // Corridor transition walls connecting ElevatorWallX (-2.25) to CorridorWallX (-1.70)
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

                GameObject cab = MeshHelper.CreateGroup("Cab", ctrlObj.transform,
                    new Vector3(BuildingSpec.ElevatorWallX - 1.05f, 0f, cz));
                MeshHelper.CreateBox("CabFloor", cab.transform, new Vector3(0f, -0.05f, 0f), new Vector3(1.80f, 0.10f, 1.85f), _mats.TileFloor);
                MeshHelper.CreateBox("CabCeiling", cab.transform, new Vector3(0f, 2.55f, 0f), new Vector3(1.80f, 0.10f, 1.85f), _mats.CeilingWhite);
                MeshHelper.CreateBox("CabLight", cab.transform, new Vector3(0f, 2.48f, 0f), new Vector3(0.80f, 0.04f, 0.80f), _mats.FluorescentGlow, false);
                MeshHelper.CreateBox("CabWallBack", cab.transform, new Vector3(-0.85f, 1.25f, 0f), new Vector3(0.08f, 2.50f, 1.85f), _mats.AluminumMetal);
                MeshHelper.CreateBox("CabWallLeft", cab.transform, new Vector3(0f, 1.25f, -0.88f), new Vector3(1.80f, 2.50f, 0.08f), _mats.AluminumMetal);
                MeshHelper.CreateBox("CabWallRight", cab.transform, new Vector3(0f, 1.25f, 0.88f), new Vector3(1.80f, 2.50f, 0.08f), _mats.AluminumMetal);

                GameObject cabDoorL = MeshHelper.CreateBox("CabDoor_L", cab.transform,
                    new Vector3(0.86f, 1.12f, -0.275f), new Vector3(0.05f, 2.20f, 0.54f), _mats.CreamElevatorDoor);
                GameObject cabDoorR = MeshHelper.CreateBox("CabDoor_R", cab.transform,
                    new Vector3(0.86f, 1.12f, 0.275f), new Vector3(0.05f, 2.20f, 0.54f), _mats.CreamElevatorDoor);

                GameObject cabPanel = MeshHelper.CreateBox("CabButtonPanel", cab.transform,
                    new Vector3(0.75f, 1.20f, 0.78f), new Vector3(0.18f, 0.42f, 0.06f), _mats.DarkMetal);
                cabPanel.AddComponent<ElevatorButtonInteractable>().Configure(controller, 0, true);

                var shaftDoors = new List<(Transform, Transform)>();
                for (int f = 0; f < BuildingSpec.FloorCount; f++)
                {
                    float fy = BuildingSpec.FloorY(f);
                    BuildElevatorDoorWall(ctrlObj.transform, fy, cz, out Transform sL, out Transform sR);
                    shaftDoors.Add((sL, sR));

                    // Call button panel cleanly proud (+0.12m) of the 0.20m thick dark charcoal wall (photo 2)
                    float panelZ = idx == 0 ? 6.66f : 6.94f;
                    GameObject callBtn = MeshHelper.CreateBox($"CallPanel_F{f}", ctrlObj.transform,
                        new Vector3(BuildingSpec.ElevatorWallX + 0.12f, fy + 1.15f, panelZ),
                        new Vector3(0.04f, 0.26f, 0.16f), _mats.AluminumMetal);
                    callBtn.AddComponent<ElevatorButtonInteractable>().Configure(controller, f, false);

                    if (idx == 0)
                    {
                        // "ASCENSOR" blue/white notice sign clearly visible between the 2 doors (photo 2)
                        MeshHelper.CreateTextSign($"CareSign_F{f}", ctrlObj.transform,
                            new Vector3(BuildingSpec.ElevatorWallX + 0.115f, fy + 1.58f, 6.80f),
                            new Vector3(0f, -90f, 0f),
                            "ASCENSOR", _mats, new Color(0.12f, 0.34f, 0.72f), Color.white, 0.48f, 0.24f);
                    }
                }

                controller.Initialize(idx, cab.transform, cabDoorL.transform, cabDoorR.transform, shaftDoors);
            }

            // Continuous seamless charcoal wall segments sealing between and around elevator doors (3.80m to 11.40m)
            for (int f = 0; f < BuildingSpec.FloorCount; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                // Front gap (from 3.80 to 4.90)
                MeshHelper.CreateBox($"CoreGapFront_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 4.35f),
                    new Vector3(0.20f, _clearHeight, 1.10f), _mats.CharcoalGray);
                // Mid gap between elevators (from 6.00 to 7.60)
                MeshHelper.CreateBox($"CoreGapMid_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 6.80f),
                    new Vector3(0.20f, _clearHeight, 1.60f), _mats.CharcoalGray);
                // Rear gap (from 8.70 to 11.40)
                MeshHelper.CreateBox($"CoreGapRear_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 10.05f),
                    new Vector3(0.20f, _clearHeight, 2.70f), _mats.CharcoalGray);
            }
        }

        private void BuildElevatorDoorWall(Transform parent, float fy, float cz, out Transform doorL, out Transform doorR)
        {
            float wx = BuildingSpec.ElevatorWallX;
            float topH = _clearHeight - BuildingSpec.ElevatorDoorHeight;

            // Exact door opening width = 1.10m (no overlap with CoreGap segments)
            MeshHelper.CreateBox($"ElevHeader_{fy:0}", parent,
                new Vector3(wx, fy + BuildingSpec.ElevatorDoorHeight + topH * 0.5f, cz),
                new Vector3(0.20f, topH, BuildingSpec.ElevatorDoorWidth), _mats.CharcoalGray);

            // Subtle metallic door jamb trim
            MeshHelper.CreateBox($"ElevJambL_{fy:0}", parent,
                new Vector3(wx + 0.08f, fy + BuildingSpec.ElevatorDoorHeight * 0.5f, cz - 0.56f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.04f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox($"ElevJambR_{fy:0}", parent,
                new Vector3(wx + 0.08f, fy + BuildingSpec.ElevatorDoorHeight * 0.5f, cz + 0.56f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.04f), _mats.AluminumMetal, false);

            GameObject dL = MeshHelper.CreateBox($"ShaftDoorL_{fy:0}", parent,
                new Vector3(wx - 0.02f, fy + BuildingSpec.ElevatorDoorHeight * 0.5f, cz - 0.275f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.54f), _mats.CreamElevatorDoor);

            GameObject dR = MeshHelper.CreateBox($"ShaftDoorR_{fy:0}", parent,
                new Vector3(wx - 0.02f, fy + BuildingSpec.ElevatorDoorHeight * 0.5f, cz + 0.275f),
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
            float flightW = widthX * 0.45f;
            float landingDepth = 1.45f;
            float runLength = lengthZ - landingDepth;

            // Enclose the stairwell with perimeter walls to prevent any gaps/voids
            MeshHelper.CreateBox("StairOuterWall", group.transform,
                new Vector3(maxX, baseY + BuildingSpec.FloorHeight * 0.5f, (minZ + maxZ) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, BuildingSpec.FloorHeight, lengthZ), _mats.WarmWall);

            MeshHelper.CreateBox("StairRearWall", group.transform,
                new Vector3((minX + maxX) * 0.5f, baseY + BuildingSpec.FloorHeight * 0.5f, maxZ),
                new Vector3(widthX, BuildingSpec.FloorHeight, BuildingSpec.WallThickness), _mats.WarmWall);

            MeshHelper.CreateBox("StairFrontWall", group.transform,
                new Vector3((minX + maxX) * 0.5f, baseY + BuildingSpec.FloorHeight * 0.5f, minZ),
                new Vector3(widthX, BuildingSpec.FloorHeight, BuildingSpec.WallThickness), _mats.WarmWall);

            // Corridor dividing wall along minX with open portal at minZ..minZ+2.2m for entry/exit
            float portalW = 2.20f;
            float solidWallLen = lengthZ - portalW;
            MeshHelper.CreateBox("StairCorrWall", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight * 0.5f, minZ + portalW + solidWallLen * 0.5f),
                new Vector3(BuildingSpec.WallThickness, BuildingSpec.FloorHeight, solidWallLen), _mats.WarmWall);
            MeshHelper.CreateBox("StairPortalHeader", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight - 0.35f, minZ + portalW * 0.5f),
                new Vector3(BuildingSpec.WallThickness, 0.70f, portalW), _mats.WarmWall);

            // Intermediate mid-flight resting landing
            MeshHelper.CreateBox("MidLanding", group.transform,
                new Vector3((minX + maxX) * 0.5f, midY - 0.10f, maxZ - landingDepth * 0.5f),
                new Vector3(widthX, 0.20f, landingDepth), _mats.TileFloor);

            int stepsPerFlight = 10;
            float stepRise = (BuildingSpec.FloorHeight * 0.5f) / stepsPerFlight;
            float stepRun = runLength / stepsPerFlight;

            // Smooth invisible ramp colliders under flights for fluid character traversal without snagging
            float flightAngle = Mathf.Atan2(BuildingSpec.FloorHeight * 0.5f, runLength) * Mathf.Rad2Deg;
            float flightHyp = Mathf.Sqrt(Mathf.Pow(BuildingSpec.FloorHeight * 0.5f, 2) + runLength * runLength);

            float lane1X = minX + flightW * 0.5f;
            MeshHelper.CreateSlopedPanel("SmoothRampUp", group.transform,
                new Vector3(lane1X, baseY + BuildingSpec.FloorHeight * 0.25f, minZ + runLength * 0.5f),
                new Vector3(flightW, 0.08f, flightHyp),
                new Vector3(flightAngle, 0f, 0f), _mats.TileFloor);

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = baseY + (s + 0.5f) * stepRise;
                float sz = minZ + (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepUp_{s}", group.transform,
                    new Vector3(lane1X, sy, sz), new Vector3(flightW, stepRise, stepRun + 0.04f), _mats.TileFloor, false);
            }

            float lane2X = maxX - flightW * 0.5f;
            MeshHelper.CreateSlopedPanel("SmoothRampReturn", group.transform,
                new Vector3(lane2X, midY + BuildingSpec.FloorHeight * 0.25f, (maxZ - landingDepth) - runLength * 0.5f),
                new Vector3(flightW, 0.08f, flightHyp),
                new Vector3(-flightAngle, 0f, 0f), _mats.TileFloor);

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = midY + (s + 0.5f) * stepRise;
                float sz = (maxZ - landingDepth) - (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepReturn_{s}", group.transform,
                    new Vector3(lane2X, sy, sz), new Vector3(flightW, stepRise, stepRun + 0.04f), _mats.TileFloor, false);
            }

            // Central divider rail with wood top cap (photo 1)
            MeshHelper.CreateBox("CenterDividerRail", group.transform,
                new Vector3((minX + maxX) * 0.5f, midY + 0.45f, minZ + runLength * 0.5f),
                new Vector3(0.08f, 1.0f, runLength), _mats.AluminumMetal, true);
            MeshHelper.CreateBox("CenterWoodCap", group.transform,
                new Vector3((minX + maxX) * 0.5f, midY + 0.98f, minZ + runLength * 0.5f),
                new Vector3(0.14f, 0.06f, runLength), _mats.WoodBrown, false);

            // Safety railing along the upper floor opening edge at minX to protect against falls
            MeshHelper.CreateBox("UpperLandingGuardRail", group.transform,
                new Vector3((minX + maxX) * 0.5f, topY + 0.52f, minZ),
                new Vector3(widthX, 1.05f, 0.08f), _mats.AluminumMetal, true);
        }

        private void BuildFloor(Transform parent, int floor)
        {
            float fy = BuildingSpec.FloorY(floor);
            GameObject floorRoot = MeshHelper.CreateGroup($"Floor_{floor}", parent);

            BuildLobbyAndFrontBoundary(floorRoot.transform, floor, fy);
            BuildCorridor(floorRoot.transform, floor, fy);

            float wallLimitX = floor == 0 ? BuildingSpec.GroundColonnadeWallX : BuildingSpec.OuterWindowPlaneX;
            for (int i = 0; i < 3; i++)
            {
                float zStart = BuildingSpec.RoomBoundsZ[i];
                float zEnd = BuildingSpec.RoomBoundsZ[i + 1];

                BuildRoom(floorRoot.transform, floor, true, i, fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, zStart, zEnd);
                BuildRoom(floorRoot.transform, floor, false, i, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, zStart, zEnd);
            }

            BuildRearBathrooms(floorRoot.transform, floor, fy, wallLimitX);
        }

        private void BuildLobbyAndFrontBoundary(Transform parent, int floor, float fy)
        {
            GameObject lobby = MeshHelper.CreateGroup("FrontLobby", parent);
            float frontZ = BuildingSpec.CoreStartZ; // 3.8m

            // Enclose the front boundary across all floors (prevents holes between Z=0.65m and Z=3.8m)
            Material frontMat = floor == 0 ? _mats.WarmWall : (floor == 1 ? _mats.ClearGlass : _mats.WarmWall);
            MeshHelper.CreateBox("FrontWall_L", lobby.transform,
                new Vector3(-5.8f, fy + _clearHeight * 0.5f, frontZ),
                new Vector3(7.2f, _clearHeight, 0.16f), frontMat);
            MeshHelper.CreateBox("FrontWall_R", lobby.transform,
                new Vector3(5.8f, fy + _clearHeight * 0.5f, frontZ),
                new Vector3(7.2f, _clearHeight, 0.16f), frontMat);
            MeshHelper.CreateBox("FrontDoorHeader", lobby.transform,
                new Vector3(0f, fy + 2.95f, frontZ),
                new Vector3(4.4f, 1.02f, 0.16f), _mats.WarmWall);

            // Framed glazed entrance / balcony portal across central bay
            MeshHelper.CreateBox("PortalSidelight_L", lobby.transform,
                new Vector3(-1.7f, fy + 1.2f, frontZ), new Vector3(1.0f, 2.4f, 0.06f), _mats.ClearGlass);
            MeshHelper.CreateBox("PortalSidelight_R", lobby.transform,
                new Vector3(1.7f, fy + 1.2f, frontZ), new Vector3(1.0f, 2.4f, 0.06f), _mats.ClearGlass);
            MeshHelper.CreateBox("PortalMullion_L", lobby.transform,
                new Vector3(-1.18f, fy + 1.2f, frontZ), new Vector3(0.08f, 2.4f, 0.10f), _mats.AluminumMetal);
            MeshHelper.CreateBox("PortalMullion_R", lobby.transform,
                new Vector3(1.18f, fy + 1.2f, frontZ), new Vector3(0.08f, 2.4f, 0.10f), _mats.AluminumMetal);

            if (floor == 1)
            {
                // Interactive double glass door out onto the Floor 1 balcony
                GameObject balcDoorPivot = MeshHelper.CreateGroup("BalconyDoorPivot", lobby.transform, new Vector3(-1.12f, fy, frontZ));
                balcDoorPivot.AddComponent<DoorController>().Configure(-88f);
                MeshHelper.CreateBox("BalconyGlassDoor", balcDoorPivot.transform,
                    new Vector3(1.12f, 1.15f, 0f), new Vector3(2.20f, 2.30f, 0.06f), _mats.ClearGlass);

                // Student benches on the Floor 1 balcony (photos from WhatsApp)
                BuildStudentBench(lobby.transform, new Vector3(-4.5f, fy, 2.2f), 0f);
                BuildStudentBench(lobby.transform, new Vector3(4.5f, fy, 2.2f), 0f);
            }
            else if (floor == 0)
            {
                // Ground floor side colonnade walls with high vent windows
                MeshHelper.CreateBox("GroundSideWall_L", lobby.transform,
                    new Vector3(-BuildingSpec.GroundColonnadeWallX, fy + _clearHeight * 0.5f, 7.6f),
                    new Vector3(0.16f, _clearHeight, 7.6f), _mats.WarmWall);
                MeshHelper.CreateBox("GroundSideWall_R", lobby.transform,
                    new Vector3(BuildingSpec.GroundColonnadeWallX, fy + _clearHeight * 0.5f, 7.6f),
                    new Vector3(0.16f, _clearHeight, 7.6f), _mats.WarmWall);

                // Ground lobby reception partition (photo 1 & WhatsApp)
                MeshHelper.CreateBox("GroundLobbyDivider_L", lobby.transform,
                    new Vector3(-1.35f, fy + _clearHeight * 0.5f, 11.2f),
                    new Vector3(0.75f, _clearHeight, 0.18f), _mats.WarmWall);
                MeshHelper.CreateBox("GroundLobbyDivider_R", lobby.transform,
                    new Vector3(1.35f, fy + _clearHeight * 0.5f, 11.2f),
                    new Vector3(0.75f, _clearHeight, 0.18f), _mats.WarmWall);
                MeshHelper.CreateBox("GroundLobbyDivider_Top", lobby.transform,
                    new Vector3(0f, fy + 2.95f, 11.2f),
                    new Vector3(2.0f, 1.02f, 0.18f), _mats.WarmWall);

                // Green-tinted glass office partition & cork notice board (photo 2)
                MeshHelper.CreateBox("GlassOfficeWall", lobby.transform,
                    new Vector3(-3.35f, fy + _clearHeight * 0.5f, 9.45f),
                    new Vector3(2.3f, _clearHeight, 0.08f), _mats.GreenGlass);
                MeshHelper.CreateBox("GlassOfficeFrame", lobby.transform,
                    new Vector3(-2.22f, fy + _clearHeight * 0.5f, 9.45f),
                    new Vector3(0.08f, _clearHeight, 0.12f), _mats.AluminumMetal);
                MeshHelper.CreateBox("CorkNoticeBoard", lobby.transform,
                    new Vector3(-2.30f, fy + 1.65f, 10.35f),
                    new Vector3(0.05f, 1.15f, 1.45f), _mats.CorkBoard, false);

                // Ground lobby wooden benches where students congregate (photo 13.24.09)
                BuildStudentBench(lobby.transform, new Vector3(-4.2f, fy, 5.8f), 90f);
                BuildStudentBench(lobby.transform, new Vector3(4.2f, fy, 5.8f), -90f);
            }
            else
            {
                // Floors 2..4: framed double doors leading to front bay
                MeshHelper.CreateBox("FrontPortalDoor_L", lobby.transform,
                    new Vector3(-0.55f, fy + 1.12f, frontZ), new Vector3(1.05f, 2.25f, 0.06f), _mats.DarkWoodDoor);
                MeshHelper.CreateBox("FrontPortalDoor_R", lobby.transform,
                    new Vector3(0.55f, fy + 1.12f, frontZ), new Vector3(1.05f, 2.25f, 0.06f), _mats.DarkWoodDoor);
            }

            AddCeilingLight(lobby.transform, new Vector3(0f, fy + _clearHeight - 0.03f, 7.2f), true);
        }

        private void BuildStudentBench(Transform parent, Vector3 pos, float rotY)
        {
            GameObject bench = MeshHelper.CreateGroup("StudentBench", parent, pos);
            bench.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            // Wood slats seat
            MeshHelper.CreateBox("Seat", bench.transform,
                new Vector3(0f, 0.44f, 0f), new Vector3(1.80f, 0.06f, 0.55f), _mats.WoodBrown);
            // Steel frame legs
            MeshHelper.CreateBox("LegL", bench.transform,
                new Vector3(-0.75f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.50f), _mats.CharcoalGray);
            MeshHelper.CreateBox("LegR", bench.transform,
                new Vector3(0.75f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.50f), _mats.CharcoalGray);
        }

        private void BuildCorridor(Transform parent, int floor, float fy)
        {
            GameObject corr = MeshHelper.CreateGroup("Corridor", parent);

            // Linear fluorescent ceiling fixtures along the bright corridor (photos 5 & 6)
            for (float z = 13.0f; z <= 41.0f; z += 4.6f)
            {
                bool withPointLight = Mathf.Approximately(z, 17.6f) || Mathf.Approximately(z, 31.4f);
                AddCeilingLight(corr.transform, new Vector3(0f, fy + _clearHeight - 0.03f, z), withPointLight);
            }

            // Hallway wooden benches along walls (photos 13.24.03 & 13.24.07)
            BuildStudentBench(corr.transform, new Vector3(1.35f, fy, 24.5f), -90f);
            BuildStudentBench(corr.transform, new Vector3(-1.35f, fy, 32.5f), 90f);

            // Lime green accent wall panel in corridor (photo 13.24.07)
            MeshHelper.CreateBox("LimeAccentWall", corr.transform,
                new Vector3(1.68f, fy + _clearHeight * 0.5f, 28.5f),
                new Vector3(0.02f, _clearHeight - 0.1f, 3.4f), _mats.LimeGreen, false);

            MeshHelper.CreateBox("TrashBin_1", corr.transform,
                new Vector3(-1.45f, fy + 0.36f, 20.5f), new Vector3(0.36f, 0.72f, 0.36f), _mats.RoyalBlue);
            MeshHelper.CreateBox("TrashBin_2", corr.transform,
                new Vector3(1.45f, fy + 0.36f, 34.0f), new Vector3(0.36f, 0.72f, 0.36f), _mats.RoyalBlue);

            MeshHelper.CreateBox("CorridorEndHeader", corr.transform,
                new Vector3(0f, fy + _clearHeight - 0.25f, BuildingSpec.RearZoneStartZ),
                new Vector3(BuildingSpec.CorridorHalfWidth * 2f, 0.50f, 0.16f), _mats.WarmWall);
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
                BuildComputerLabInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
            else
                BuildStandardClassroomInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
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

            // Corridor wall after alcove with compact 1.8m x 0.55m high clerestory window (photos 5 & 6)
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

            // Recessed alcove cheeks + header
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

            // Interactive wooden door inside alcove
            GameObject pivot = MeshHelper.CreateGroup("DoorPivot", parent,
                new Vector3(alcoveWallX, fy, doorZ - BuildingSpec.DoorWidth * 0.5f));
            pivot.AddComponent<DoorController>().Configure(intoRoomDir < 0 ? -88f : 88f);

            MeshHelper.CreateBox("DoorLeaf", pivot.transform,
                new Vector3(0f, BuildingSpec.DoorHeight * 0.5f, BuildingSpec.DoorWidth * 0.5f),
                new Vector3(0.06f, BuildingSpec.DoorHeight, BuildingSpec.DoorWidth), _mats.DarkWoodDoor);

            // Crisp textured blue room plaque & schedule holder cleanly proud of corridor wall (photos 5 & 6)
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
            GameObject furniture = MeshHelper.CreateGroup("ClassroomFurniture", parent);
            float midX = (minX + maxX) * 0.5f;

            MeshHelper.CreateBox("Whiteboard", furniture.transform,
                new Vector3(midX, fy + 1.55f, zStart + 0.14f),
                new Vector3(3.2f, 1.20f, 0.05f), _mats.BlackboardGreen);
            MeshHelper.CreateBox("TeacherDesk", furniture.transform,
                new Vector3(midX + (leftSide ? 1.5f : -1.5f), fy + 0.38f, zStart + 1.25f),
                new Vector3(1.3f, 0.76f, 0.70f), _mats.WoodBrown);

            float startX = minX + 0.9f;
            float stepX = (maxX - minX - 1.8f) / 3f;
            for (int row = 0; row < 5; row++)
            {
                float rz = zStart + 2.8f + row * 1.35f;
                if (rz > zEnd - 0.8f) break;
                for (int col = 0; col < 4; col++)
                {
                    float rx = startX + col * stepX;
                    MeshHelper.CreateBox($"Desk_{row}_{col}", furniture.transform,
                        new Vector3(rx, fy + 0.37f, rz), new Vector3(0.68f, 0.74f, 0.48f), _mats.DeskWhite, false);
                    MeshHelper.CreateBox($"Chair_{row}_{col}", furniture.transform,
                        new Vector3(rx, fy + 0.23f, rz + 0.42f), new Vector3(0.42f, 0.46f, 0.42f), _mats.RoyalBlue, false);
                }
            }

            MeshHelper.CombineStaticChildren(furniture, false);

            AddCeilingLight(parent, new Vector3(midX, fy + _clearHeight - 0.03f, zStart + 3.4f), false);
            AddCeilingLight(parent, new Vector3(midX, fy + _clearHeight - 0.03f, zEnd - 2.6f), false);
            MeshHelper.CreateBox("SplitAC_Indoor", parent,
                new Vector3(leftSide ? minX + 0.14f : maxX - 0.14f, fy + 2.85f, zStart + 3.0f),
                new Vector3(0.24f, 0.30f, 1.05f), _mats.DeskWhite, false);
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
            // Full-height pleated royal-blue curtains along exterior window wall (photo 4)
            float windowWallX = leftSide ? minX + 0.04f : maxX - 0.04f;
            MeshHelper.CreateBox("RoyalBlueCurtain", parent,
                new Vector3(windowWallX, fy + _clearHeight * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(0.10f, _clearHeight - 0.02f, zEnd - zStart - 0.25f), _mats.RoyalBlueCurtain, false);

            GameObject labFurniture = MeshHelper.CreateGroup("LabWorkstations_40PCs", parent);
            float midX = (minX + maxX) * 0.5f;

            MeshHelper.CreateBox("LabWhiteboard", labFurniture.transform,
                new Vector3(midX, fy + 1.55f, zStart + 0.14f),
                new Vector3(3.4f, 1.25f, 0.05f), _mats.Whiteboard, false);
            MeshHelper.CreateBox("InstructorDesk", labFurniture.transform,
                new Vector3(midX + (leftSide ? 1.8f : -1.8f), fy + 0.38f, zStart + 1.15f),
                new Vector3(1.4f, 0.76f, 0.70f), _mats.DeskWhite, false);

            // 5 rows x 8 PCs = 40 workstations per lab (matching photo 4)
            const int rows = 5;
            const int perSideBank = 4;
            float pcSpacing = 0.74f;
            float leftBankStart = midX - 0.55f - (perSideBank - 0.5f) * pcSpacing;
            float rightBankStart = midX + 0.55f + 0.5f * pcSpacing;

            for (int r = 0; r < rows; r++)
            {
                float rz = zStart + 2.35f + r * 1.48f;
                float bankWidth = perSideBank * pcSpacing;
                CreateLabDeskBank(labFurniture.transform, midX - 0.55f - bankWidth * 0.5f, fy, rz, bankWidth);
                CreateLabDeskBank(labFurniture.transform, midX + 0.55f + bankWidth * 0.5f, fy, rz, bankWidth);

                for (int c = 0; c < perSideBank; c++)
                {
                    CreateWorkstation(labFurniture.transform, leftBankStart + c * pcSpacing, fy, rz);
                    CreateWorkstation(labFurniture.transform, rightBankStart + c * pcSpacing, fy, rz);
                }
            }

            MeshHelper.CombineStaticChildren(labFurniture, false);

            AddCeilingLight(parent, new Vector3(midX - 1.4f, fy + _clearHeight - 0.03f, zStart + 3.4f), true);
            AddCeilingLight(parent, new Vector3(midX + 1.4f, fy + _clearHeight - 0.03f, zStart + 3.4f), false);
            AddCeilingLight(parent, new Vector3(midX - 1.4f, fy + _clearHeight - 0.03f, zEnd - 2.6f), false);
            AddCeilingLight(parent, new Vector3(midX + 1.4f, fy + _clearHeight - 0.03f, zEnd - 2.6f), false);

            MeshHelper.CreateBox("LabAC", parent,
                new Vector3(windowWallX + (leftSide ? 0.14f : -0.14f), fy + 2.95f, zStart + 2.2f),
                new Vector3(0.24f, 0.30f, 1.15f), _mats.DeskWhite, false);
        }

        private void CreateLabDeskBank(Transform parent, float centerX, float fy, float rz, float width)
        {
            MeshHelper.CreateBox("DeskTop", parent,
                new Vector3(centerX, fy + 0.74f, rz), new Vector3(width, 0.05f, 0.62f), _mats.DeskWhite, false);
            MeshHelper.CreateBox("DeskBlueEdge", parent,
                new Vector3(centerX, fy + 0.74f, rz + 0.31f), new Vector3(width, 0.05f, 0.03f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("DeskLegL", parent,
                new Vector3(centerX - width * 0.46f, fy + 0.36f, rz), new Vector3(0.05f, 0.72f, 0.54f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("DeskLegR", parent,
                new Vector3(centerX + width * 0.46f, fy + 0.36f, rz), new Vector3(0.05f, 0.72f, 0.54f), _mats.AluminumMetal, false);
        }

        private void CreateWorkstation(Transform parent, float x, float fy, float rz)
        {
            MeshHelper.CreateBox("MonStand", parent, new Vector3(x, fy + 0.84f, rz - 0.14f), new Vector3(0.14f, 0.14f, 0.10f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Monitor", parent, new Vector3(x, fy + 0.99f, rz - 0.12f), new Vector3(0.48f, 0.30f, 0.04f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Screen", parent, new Vector3(x, fy + 0.99f, rz - 0.098f), new Vector3(0.44f, 0.26f, 0.01f), _mats.MonitorScreen, false);
            MeshHelper.CreateBox("Tower", parent, new Vector3(x + 0.26f, fy + 0.92f, rz - 0.08f), new Vector3(0.15f, 0.34f, 0.32f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Keyboard", parent, new Vector3(x - 0.04f, fy + 0.775f, rz + 0.10f), new Vector3(0.36f, 0.02f, 0.13f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("ChairSeat", parent, new Vector3(x, fy + 0.44f, rz + 0.52f), new Vector3(0.38f, 0.04f, 0.38f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("ChairBack", parent, new Vector3(x, fy + 0.66f, rz + 0.70f), new Vector3(0.38f, 0.36f, 0.04f), _mats.RoyalBlue, false);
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

            float outerX = leftSide ? minX + 0.9f : maxX - 0.9f;
            for (int c = 0; c < 3; c++)
            {
                float cz = z0 + 2.6f + c * 1.45f;
                MeshHelper.CreateBox($"CubicleDiv_{c}", bath.transform,
                    new Vector3(outerX, fy + 1.0f, cz + 0.70f), new Vector3(1.5f, 2.0f, 0.06f), _mats.BathroomTile);
                MeshHelper.CreateBox($"Toilet_{c}", bath.transform,
                    new Vector3(outerX + (leftSide ? -0.4f : 0.4f), fy + 0.22f, cz), new Vector3(0.45f, 0.44f, 0.40f), _mats.CeramicWhite);
            }

            float sinkX = wallX + dir * 0.55f;
            MeshHelper.CreateBox("SinkCounter", bath.transform,
                new Vector3(sinkX, fy + 0.44f, z0 + 4.4f), new Vector3(0.65f, 0.88f, 2.8f), _mats.CeramicWhite);
            MeshHelper.CreateBox("Mirror", bath.transform,
                new Vector3(wallX + dir * 0.12f, fy + 1.45f, z0 + 4.4f), new Vector3(0.04f, 0.95f, 2.5f), _mats.ClearGlass, false);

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
