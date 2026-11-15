using System.Collections.Generic;
using UnityEngine;
using FicctModulo236.Interaction;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Builds all 5 interior floors of Módulo 236 (FICCT - UAGRM):
    /// - Planta Baja (0): entrance hall, green-glass offices, cork board, 2-elevator lobby, ground rooms.
    /// - Floors 1-3: central bright corridor with recessed alcoves and high transom windows,
    ///   6 furnished classrooms (3 left, 3 right), 2 bathrooms at the back, and Floor 1 open front balcony access.
    /// - Floor 4: 6 computer labs with 40 workstations each (blue-trimmed white desks, blue chairs, royal-blue curtains)
    ///   and 1 bathroom at the back + server/network room.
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

            BuildSlabs(root.transform);
            BuildElevators(root.transform);
            BuildStaircases(root.transform);

            for (int f = 0; f < BuildingSpec.FloorCount; f++)
            {
                BuildFloor(root.transform, f);
            }

            return root;
        }

        private void BuildSlabs(Transform parent)
        {
            GameObject slabs = MeshHelper.CreateGroup("FloorSlabs", parent);
            Rect[] openings =
            {
                new Rect(-4.50f, 4.35f, 2.30f, 5.10f), // 2-elevator shaft
                new Rect(BuildingSpec.MainStairMinX, BuildingSpec.MainStairMinZ,
                    BuildingSpec.MainStairMaxX - BuildingSpec.MainStairMinX,
                    BuildingSpec.MainStairMaxZ - BuildingSpec.MainStairMinZ),
                new Rect(BuildingSpec.RearStairMinX, BuildingSpec.RearStairMinZ,
                    BuildingSpec.RearStairMaxX - BuildingSpec.RearStairMinX,
                    BuildingSpec.RearStairMaxZ - BuildingSpec.RearStairMinZ)
            };

            // Ground slab (solid under building + colonnade)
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

                // Floor 1 extends forward across Bay 0 to create the open front balcony floor
                if (f == 1)
                {
                    MeshHelper.CreateBox("Slab_F1_Balcony", slabs.transform,
                        new Vector3(0f, fy - BuildingSpec.SlabThickness * 0.5f, 2.10f),
                        new Vector3(BuildingSpec.BuildingWidth - 0.6f, BuildingSpec.SlabThickness, 3.55f),
                        _mats.TileFloor);
                }
                else
                {
                    // Floors 2..4 cover Bay 0 internally up to front facade wall
                    MeshHelper.CreateBox($"Slab_F{f}_FrontBay", slabs.transform,
                        new Vector3(0f, fy - BuildingSpec.SlabThickness * 0.5f, 2.25f),
                        new Vector3(BuildingSpec.BuildingWidth - 1.5f, BuildingSpec.SlabThickness, 3.15f),
                        _mats.TileFloor);
                }
            }

            // Top ceiling slab (Floor 4 ceiling)
            MeshHelper.CreateSlabWithOpenings("Slab_Ceiling_F4", slabs.transform,
                -BuildingSpec.OuterWindowPlaneX, BuildingSpec.OuterWindowPlaneX,
                0.70f, BuildingSpec.BuildingLength,
                BuildingSpec.FloorY(BuildingSpec.FloorCount), BuildingSpec.SlabThickness,
                _mats.WarmWall, openings[0]);
        }

        private void BuildElevators(Transform parent)
        {
            GameObject elevGroup = MeshHelper.CreateGroup("ElevatorCore", parent);
            float totalH = BuildingSpec.FloorCount * BuildingSpec.FloorHeight;

            // Back & side charcoal enclosure of the 2-elevator shaft
            MeshHelper.CreateBox("ShaftBackWall", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth, totalH * 0.5f, 6.80f),
                new Vector3(0.20f, totalH, 5.15f), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftSideWall_Front", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, 4.30f),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.20f), _mats.CharcoalGray);

            MeshHelper.CreateBox("ShaftSideWall_Rear", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, 9.30f),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.20f), _mats.CharcoalGray);

            // Divider wall between elevator 1 & elevator 2
            MeshHelper.CreateBox("ShaftDivider", elevGroup.transform,
                new Vector3(BuildingSpec.ElevatorWallX - BuildingSpec.ElevatorShaftDepth * 0.5f, totalH * 0.5f, 6.80f),
                new Vector3(BuildingSpec.ElevatorShaftDepth, totalH, 0.16f), _mats.CharcoalGray);

            for (int idx = 0; idx < BuildingSpec.ElevatorCentersZ.Length; idx++)
            {
                float cz = BuildingSpec.ElevatorCentersZ[idx];
                GameObject ctrlObj = MeshHelper.CreateGroup($"Elevator_{idx + 1}", elevGroup.transform);
                var controller = ctrlObj.AddComponent<ElevatorController>();

                // Moving cab
                GameObject cab = MeshHelper.CreateGroup("Cab", ctrlObj.transform,
                    new Vector3(BuildingSpec.ElevatorWallX - 1.05f, 0f, cz));
                MeshHelper.CreateBox("CabFloor", cab.transform, new Vector3(0f, -0.05f, 0f), new Vector3(1.80f, 0.10f, 1.85f), _mats.TileFloor);
                MeshHelper.CreateBox("CabCeiling", cab.transform, new Vector3(0f, 2.55f, 0f), new Vector3(1.80f, 0.10f, 1.85f), _mats.WarmWall);
                MeshHelper.CreateBox("CabLight", cab.transform, new Vector3(0f, 2.48f, 0f), new Vector3(0.80f, 0.04f, 0.80f), _mats.FluorescentGlow, false);
                MeshHelper.CreateBox("CabWallBack", cab.transform, new Vector3(-0.85f, 1.25f, 0f), new Vector3(0.08f, 2.50f, 1.85f), _mats.AluminumMetal);
                MeshHelper.CreateBox("CabWallLeft", cab.transform, new Vector3(0f, 1.25f, -0.88f), new Vector3(1.80f, 2.50f, 0.08f), _mats.AluminumMetal);
                MeshHelper.CreateBox("CabWallRight", cab.transform, new Vector3(0f, 1.25f, 0.88f), new Vector3(1.80f, 2.50f, 0.08f), _mats.AluminumMetal);

                // Cab sliding doors
                GameObject cabDoorL = MeshHelper.CreateBox("CabDoor_L", cab.transform,
                    new Vector3(0.86f, 1.12f, -0.275f), new Vector3(0.05f, 2.20f, 0.54f), _mats.CreamElevatorDoor);
                GameObject cabDoorR = MeshHelper.CreateBox("CabDoor_R", cab.transform,
                    new Vector3(0.86f, 1.12f, 0.275f), new Vector3(0.05f, 2.20f, 0.54f), _mats.CreamElevatorDoor);

                // Interior cab floor indicator & button panel
                GameObject floorTextObj = MeshHelper.CreateTextSign("CabFloorDisplay", cab.transform,
                    new Vector3(0.82f, 2.34f, 0f), new Vector3(0f, 90f, 0f), "PB", Color.green, 0.05f, 36);
                TextMesh cabFloorText = floorTextObj.GetComponent<TextMesh>();

                GameObject cabPanel = MeshHelper.CreateBox("CabButtonPanel", cab.transform,
                    new Vector3(0.75f, 1.20f, 0.78f), new Vector3(0.18f, 0.42f, 0.06f), _mats.DarkMetal);
                cabPanel.AddComponent<ElevatorButtonInteractable>().Configure(controller, 0, true);

                // Per-floor dark charcoal facade wall, sliding shaft doors, and call panels
                var shaftDoors = new List<(Transform, Transform)>();
                for (int f = 0; f < BuildingSpec.FloorCount; f++)
                {
                    float fy = BuildingSpec.FloorY(f);
                    // Charcoal elevator wall frame around each door (matching reference photo 2)
                    BuildElevatorDoorWall(ctrlObj.transform, fy, cz, out Transform sL, out Transform sR);
                    shaftDoors.Add((sL, sR));

                    // Call button panel between the two doors (shared center Z = 6.80, offset slightly per elevator)
                    float panelZ = idx == 0 ? 6.65f : 6.95f;
                    GameObject callBtn = MeshHelper.CreateBox($"CallPanel_F{f}", ctrlObj.transform,
                        new Vector3(BuildingSpec.ElevatorWallX + 0.06f, fy + 1.15f, panelZ),
                        new Vector3(0.05f, 0.24f, 0.16f), _mats.AluminumMetal);
                    callBtn.AddComponent<ElevatorButtonInteractable>().Configure(controller, f, false);

                    if (idx == 0)
                    {
                        // "CUIDEMOS EL ASCENSOR" blue sign between doors like photo 2
                        MeshHelper.CreateBox($"CareSign_F{f}", ctrlObj.transform,
                            new Vector3(BuildingSpec.ElevatorWallX + 0.04f, fy + 1.55f, 6.80f),
                            new Vector3(0.03f, 0.26f, 0.44f), _mats.RoyalBlue, false);
                    }
                }

                controller.Initialize(idx, cab.transform, cabDoorL.transform, cabDoorR.transform, cabFloorText, shaftDoors);
            }

            // Fill charcoal wall gaps at front/middle/back of elevator core per floor
            for (int f = 0; f < BuildingSpec.FloorCount; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                MeshHelper.CreateBox($"CoreGapFront_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 4.62f),
                    new Vector3(0.20f, _clearHeight, 0.56f), _mats.CharcoalGray);
                MeshHelper.CreateBox($"CoreGapMid_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 6.80f),
                    new Vector3(0.20f, _clearHeight, 1.60f), _mats.CharcoalGray);
                MeshHelper.CreateBox($"CoreGapRear_F{f}", elevGroup.transform,
                    new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, 8.98f),
                    new Vector3(0.20f, _clearHeight, 0.56f), _mats.CharcoalGray);
            }
        }

        private void BuildElevatorDoorWall(Transform parent, float fy, float cz, out Transform doorL, out Transform doorR)
        {
            float wx = BuildingSpec.ElevatorWallX;
            float topH = _clearHeight - BuildingSpec.ElevatorDoorHeight;

            // Header above door
            MeshHelper.CreateBox($"ElevHeader_{fy:0}", parent,
                new Vector3(wx, fy + BuildingSpec.ElevatorDoorHeight + topH * 0.5f, cz),
                new Vector3(0.20f, topH, BuildingSpec.ElevatorDoorWidth + 0.10f), _mats.CharcoalGray);

            GameObject dL = MeshHelper.CreateBox($"ShaftDoorL_{fy:0}", parent,
                new Vector3(wx - 0.04f, fy + BuildingSpec.ElevatorDoorHeight * 0.5f, cz - 0.275f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.54f), _mats.CreamElevatorDoor);

            GameObject dR = MeshHelper.CreateBox($"ShaftDoorR_{fy:0}", parent,
                new Vector3(wx - 0.04f, fy + BuildingSpec.ElevatorDoorHeight * 0.5f, cz + 0.275f),
                new Vector3(0.05f, BuildingSpec.ElevatorDoorHeight, 0.54f), _mats.CreamElevatorDoor);

            doorL = dL.transform;
            doorR = dR.transform;
        }

        private void BuildStaircases(Transform parent)
        {
            GameObject stairs = MeshHelper.CreateGroup("Staircases", parent);

            // Main U-shaped staircase (Floors 0 -> 4)
            for (int f = 0; f < BuildingSpec.FloorCount - 1; f++)
            {
                BuildStairFlightPair(stairs.transform, $"MainStair_F{f}",
                    BuildingSpec.FloorY(f),
                    BuildingSpec.MainStairMinX, BuildingSpec.MainStairMaxX,
                    BuildingSpec.MainStairMinZ, BuildingSpec.MainStairMaxZ);
            }

            // Rear secondary staircase (Floors 0 -> 4)
            for (int f = 0; f < BuildingSpec.FloorCount - 1; f++)
            {
                BuildStairFlightPair(stairs.transform, $"RearStair_F{f}",
                    BuildingSpec.FloorY(f),
                    BuildingSpec.RearStairMinX, BuildingSpec.RearStairMaxX,
                    BuildingSpec.RearStairMinZ, BuildingSpec.RearStairMaxZ);
            }
        }

        private void BuildStairFlightPair(Transform parent, string name, float baseY, float minX, float maxX, float minZ, float maxZ)
        {
            GameObject group = MeshHelper.CreateGroup(name, parent);
            float midY = baseY + BuildingSpec.FloorHeight * 0.5f;
            float widthX = maxX - minX;
            float lengthZ = maxZ - minZ;
            float flightW = widthX * 0.45f;
            float landingDepth = 1.45f;
            float runLength = lengthZ - landingDepth;

            // Mid landing at far Z end
            MeshHelper.CreateBox("MidLanding", group.transform,
                new Vector3((minX + maxX) * 0.5f, midY - 0.10f, maxZ - landingDepth * 0.5f),
                new Vector3(widthX, 0.20f, landingDepth), _mats.TileFloor);

            int stepsPerFlight = 10;
            float stepRise = (BuildingSpec.FloorHeight * 0.5f) / stepsPerFlight;
            float stepRun = runLength / stepsPerFlight;

            // Flight 1 (left lane, going up +Z)
            float lane1X = minX + flightW * 0.5f;
            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = baseY + (s + 0.5f) * stepRise;
                float sz = minZ + (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepUp_{s}", group.transform,
                    new Vector3(lane1X, sy, sz), new Vector3(flightW, stepRise, stepRun + 0.04f), _mats.TileFloor);
            }

            // Flight 2 (right lane, going up -Z back to next floor)
            float lane2X = maxX - flightW * 0.5f;
            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = midY + (s + 0.5f) * stepRise;
                float sz = (maxZ - landingDepth) - (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepReturn_{s}", group.transform,
                    new Vector3(lane2X, sy, sz), new Vector3(flightW, stepRise, stepRun + 0.04f), _mats.TileFloor);
            }

            // Handrail divider between flights
            MeshHelper.CreateBox("CenterDividerRail", group.transform,
                new Vector3((minX + maxX) * 0.5f, midY + 0.45f, minZ + runLength * 0.5f),
                new Vector3(0.08f, 1.0f, runLength), _mats.AluminumMetal, false);
        }

        private void BuildFloor(Transform parent, int floor)
        {
            float fy = BuildingSpec.FloorY(floor);
            GameObject floorRoot = MeshHelper.CreateGroup($"Floor_{floor}", parent);

            BuildLobbyAndFrontBoundary(floorRoot.transform, floor, fy);
            BuildCorridor(floorRoot.transform, floor, fy);

            // 6 Classrooms or Computer Labs (3 left, 3 right)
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

            // Front entrance / balcony glazed wall at Z = 3.8m
            if (floor == 0 || floor == 1)
            {
                // Left glazed partition with central opening to portico / balcony
                MeshHelper.CreateBox("FrontWall_L", lobby.transform,
                    new Vector3(-5.8f, fy + _clearHeight * 0.5f, frontZ),
                    new Vector3(7.2f, _clearHeight, 0.16f), floor == 0 ? _mats.WarmWall : _mats.ClearGlass);
                MeshHelper.CreateBox("FrontWall_R", lobby.transform,
                    new Vector3(5.8f, fy + _clearHeight * 0.5f, frontZ),
                    new Vector3(7.2f, _clearHeight, 0.16f), floor == 0 ? _mats.WarmWall : _mats.ClearGlass);
                // Header above central lobby double doorway (X = -2.2 .. +2.2)
                MeshHelper.CreateBox("FrontDoorHeader", lobby.transform,
                    new Vector3(0f, fy + 2.95f, frontZ),
                    new Vector3(4.4f, 1.02f, 0.16f), _mats.WarmWall);

                // Side glazed exit doors on Floor 0/1 near elevators (visible in photo 2 right)
                if (floor == 0)
                {
                    MeshHelper.CreateBox("GroundSideWall_L", lobby.transform,
                        new Vector3(-BuildingSpec.GroundColonnadeWallX, fy + _clearHeight * 0.5f, 7.6f),
                        new Vector3(0.16f, _clearHeight, 7.6f), _mats.WarmWall);
                    MeshHelper.CreateBox("GroundSideWall_R", lobby.transform,
                        new Vector3(BuildingSpec.GroundColonnadeWallX, fy + _clearHeight * 0.5f, 7.6f),
                        new Vector3(0.16f, _clearHeight, 7.6f), _mats.WarmWall);
                }
            }

            // Green-tinted glass office partition & cork notice board next to elevator lobby (photo 2)
            MeshHelper.CreateBox("GlassOfficeWall", lobby.transform,
                new Vector3(-3.8f, fy + _clearHeight * 0.5f, 9.5f),
                new Vector3(3.2f, _clearHeight, 0.08f), _mats.GreenGlass);
            MeshHelper.CreateBox("CorkNoticeBoard", lobby.transform,
                new Vector3(-2.3f, fy + 1.65f, 10.25f),
                new Vector3(0.05f, 1.15f, 1.45f), _mats.CorkBoard, false);

            // Lobby ceiling light
            AddCeilingLight(lobby.transform, new Vector3(0f, fy + _clearHeight - 0.03f, 7.2f), floor % 2 == 0);
        }

        private void BuildCorridor(Transform parent, int floor, float fy)
        {
            GameObject corr = MeshHelper.CreateGroup("Corridor", parent);
            float zMid = (BuildingSpec.ClassZoneStartZ + BuildingSpec.ClassZoneEndZ) * 0.5f;
            float zLen = BuildingSpec.ClassZoneEndZ - BuildingSpec.ClassZoneStartZ;

            // Linear fluorescent ceiling fixtures along the hallway (photos 5 & 6)
            for (float z = 13.0f; z <= 41.0f; z += 4.6f)
            {
                bool withPointLight = Mathf.Approximately(z, 17.6f) || Mathf.Approximately(z, 31.4f);
                AddCeilingLight(corr.transform, new Vector3(0f, fy + _clearHeight - 0.03f, z), withPointLight);
            }

            // Corridor dark-blue trash bins (photos 5 & 6)
            MeshHelper.CreateBox("TrashBin_1", corr.transform,
                new Vector3(-1.45f, fy + 0.36f, 20.5f), new Vector3(0.36f, 0.72f, 0.36f), _mats.RoyalBlue);
            MeshHelper.CreateBox("TrashBin_2", corr.transform,
                new Vector3(1.45f, fy + 0.36f, 34.0f), new Vector3(0.36f, 0.72f, 0.36f), _mats.RoyalBlue);

            // Baseboards along main corridor outer rear zone
            MeshHelper.CreateBox("CorridorEndHeader", corr.transform,
                new Vector3(0f, fy + _clearHeight - 0.25f, BuildingSpec.RearZoneStartZ),
                new Vector3(BuildingSpec.CorridorHalfWidth * 2f, 0.50f, 0.16f), _mats.WarmWall);
            _ = zMid;
            _ = zLen;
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

            float dir = leftSide ? -1f : 1f; // -1 into left wing, +1 into right wing
            float corridorX = leftSide ? -BuildingSpec.CorridorHalfWidth : BuildingSpec.CorridorHalfWidth;
            float wallX = corridorX;

            // Ground floor recessed exterior wall (colonnade)
            if (floor == 0)
            {
                float extX = leftSide ? minX : maxX;
                MeshHelper.CreateBox("GroundExtWall", room.transform,
                    new Vector3(extX, fy + _clearHeight * 0.5f, (zStart + zEnd) * 0.5f),
                    new Vector3(0.18f, _clearHeight, zEnd - zStart), _mats.WarmWall);
            }

            // Cross partition walls between classrooms
            MeshHelper.CreateBox("PartitionFront", room.transform,
                new Vector3((minX + maxX) * 0.5f, fy + _clearHeight * 0.5f, zStart),
                new Vector3(maxX - minX, _clearHeight, BuildingSpec.WallThickness), _mats.WarmWall);

            if (roomIndex == 2)
            {
                MeshHelper.CreateBox("PartitionRear", room.transform,
                    new Vector3((minX + maxX) * 0.5f, fy + _clearHeight * 0.5f, zEnd),
                    new Vector3(maxX - minX, _clearHeight, BuildingSpec.WallThickness), _mats.WarmWall);
            }

            // Corridor wall with deeply recessed doorway alcove (photo 5 & 6) + high transom window
            float doorCenterZ = zStart + 1.65f;
            BuildCorridorWallWithAlcove(room.transform, fy, wallX, dir, zStart, zEnd, doorCenterZ, code);

            // Room interior furnishings
            float innerMinX = Mathf.Min(minX, maxX) + 0.25f;
            float innerMaxX = Mathf.Max(minX, maxX) - 0.25f;

            if (floor == 4)
            {
                BuildComputerLabInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
            }
            else if (floor >= 1)
            {
                BuildStandardClassroomInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
            }
            else
            {
                // Planta Baja offices / academic room
                BuildStandardClassroomInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
            }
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

            // Segment before doorway
            if (alcoveZ0 - zStart > 0.05f)
            {
                MeshHelper.CreateBox("CorrWall_Pre", parent,
                    new Vector3(wallX, fy + _clearHeight * 0.5f, (zStart + alcoveZ0) * 0.5f),
                    new Vector3(BuildingSpec.WallThickness, _clearHeight, alcoveZ0 - zStart), _mats.WarmWall);
            }

            // Segment after doorway with high horizontal clerestory glass window (photos 5 & 6)
            float postLen = zEnd - alcoveZ1;
            float postMidZ = (alcoveZ1 + zEnd) * 0.5f;
            MeshHelper.CreateBox("CorrWall_PostLow", parent,
                new Vector3(wallX, fy + 1.15f, postMidZ),
                new Vector3(BuildingSpec.WallThickness, 2.30f, postLen), _mats.WarmWall);

            MeshHelper.CreateBox("CorrWall_PostTop", parent,
                new Vector3(wallX, fy + 3.22f, postMidZ),
                new Vector3(BuildingSpec.WallThickness, 0.48f, postLen), _mats.WarmWall);

            // Clerestory window band + aluminum frame
            MeshHelper.CreateBox("ClerestoryGlass", parent,
                new Vector3(wallX, fy + 2.64f, postMidZ),
                new Vector3(0.05f, 0.66f, postLen - 1.2f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("ClerestorySideFill", parent,
                new Vector3(wallX, fy + 2.64f, alcoveZ1 + 0.30f),
                new Vector3(BuildingSpec.WallThickness, 0.68f, 0.60f), _mats.WarmWall);
            MeshHelper.CreateBox("ClerestorySideFill2", parent,
                new Vector3(wallX, fy + 2.64f, zEnd - 0.30f),
                new Vector3(BuildingSpec.WallThickness, 0.68f, 0.60f), _mats.WarmWall);

            // Recessed alcove side cheeks + header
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

            // Hinged wooden door inside alcove
            GameObject pivot = MeshHelper.CreateGroup("DoorPivot", parent,
                new Vector3(alcoveWallX, fy, doorZ - BuildingSpec.DoorWidth * 0.5f));
            var doorCtrl = pivot.AddComponent<DoorController>();
            doorCtrl.Configure(intoRoomDir < 0 ? -88f : 88f);

            MeshHelper.CreateBox("DoorLeaf", pivot.transform,
                new Vector3(0f, BuildingSpec.DoorHeight * 0.5f, BuildingSpec.DoorWidth * 0.5f),
                new Vector3(0.06f, BuildingSpec.DoorHeight, BuildingSpec.DoorWidth), _mats.DarkWoodDoor);

            // Blue room plaque above entrance + schedule board beside alcove (photos 5 & 6)
            float signX = wallX - intoRoomDir * 0.11f;
            float signRotY = intoRoomDir < 0 ? -90f : 90f;
            MeshHelper.CreateBox("RoomPlaqueBg", parent,
                new Vector3(signX, fy + 2.65f, alcoveZ0 - 0.25f),
                new Vector3(0.03f, 0.30f, 0.42f), _mats.RoyalBlue, false);
            MeshHelper.CreateTextSign("RoomPlaqueText", parent,
                new Vector3(signX - intoRoomDir * 0.02f, fy + 2.65f, alcoveZ0 - 0.25f),
                new Vector3(0f, signRotY, 0f), roomCode, Color.white, 0.035f, 36);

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

            // Front whiteboard + teacher desk
            MeshHelper.CreateBox("Whiteboard", furniture.transform,
                new Vector3(midX, fy + 1.55f, zStart + 0.14f),
                new Vector3(3.2f, 1.20f, 0.05f), _mats.BlackboardGreen);
            MeshHelper.CreateBox("TeacherDesk", furniture.transform,
                new Vector3(midX + (leftSide ? 1.5f : -1.5f), fy + 0.38f, zStart + 1.25f),
                new Vector3(1.3f, 0.76f, 0.70f), _mats.WoodBrown);

            // 4 columns x 5 rows of student desks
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

            // Combine static furniture geometry for draw-call efficiency
            MeshHelper.CombineStaticChildren(furniture, false);

            // 2 Ceiling fluorescent lights + split AC indoor unit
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
            // Heavy royal-blue curtains along exterior window wall (photo 4)
            float windowWallX = leftSide ? minX + 0.05f : maxX - 0.05f;
            MeshHelper.CreateBox("RoyalBlueCurtain", parent,
                new Vector3(windowWallX, fy + 1.90f, (zStart + zEnd) * 0.5f),
                new Vector3(0.12f, 2.80f, zEnd - zStart - 0.6f), _mats.RoyalBlue, false);

            GameObject labFurniture = MeshHelper.CreateGroup("LabWorkstations_40PCs", parent);
            float midX = (minX + maxX) * 0.5f;

            // Whiteboard + teacher desk at front
            MeshHelper.CreateBox("LabWhiteboard", labFurniture.transform,
                new Vector3(midX, fy + 1.55f, zStart + 0.14f),
                new Vector3(3.4f, 1.25f, 0.05f), _mats.Whiteboard, false);
            MeshHelper.CreateBox("InstructorDesk", labFurniture.transform,
                new Vector3(midX + (leftSide ? 1.8f : -1.8f), fy + 0.38f, zStart + 1.15f),
                new Vector3(1.4f, 0.76f, 0.70f), _mats.DeskWhite, false);

            // 5 rows x 8 PCs = 40 workstations per lab (matching photo 4: white desks with blue trim + blue chairs)
            const int rows = 5;
            const int perSideBank = 4;
            float pcSpacing = 0.74f;
            float leftBankStart = midX - 0.55f - (perSideBank - 0.5f) * pcSpacing;
            float rightBankStart = midX + 0.55f + 0.5f * pcSpacing;

            for (int r = 0; r < rows; r++)
            {
                float rz = zStart + 2.35f + r * 1.48f;

                // Continuous long white desk with blue edge strip per bank
                float bankWidth = perSideBank * pcSpacing;
                CreateLabDeskBank(labFurniture.transform, midX - 0.55f - bankWidth * 0.5f, fy, rz, bankWidth);
                CreateLabDeskBank(labFurniture.transform, midX + 0.55f + bankWidth * 0.5f, fy, rz, bankWidth);

                for (int c = 0; c < perSideBank; c++)
                {
                    CreateWorkstation(labFurniture.transform, leftBankStart + c * pcSpacing, fy, rz);
                    CreateWorkstation(labFurniture.transform, rightBankStart + c * pcSpacing, fy, rz);
                }
            }

            // Combine all 40 PCs & desks into batched meshes per material
            MeshHelper.CombineStaticChildren(labFurniture, false);

            // Ceiling fluorescent panels & indoor AC unit (photo 4)
            AddCeilingLight(parent, new Vector3(midX - 1.4f, fy + _clearHeight - 0.03f, zStart + 3.4f), false);
            AddCeilingLight(parent, new Vector3(midX + 1.4f, fy + _clearHeight - 0.03f, zStart + 3.4f), false);
            AddCeilingLight(parent, new Vector3(midX - 1.4f, fy + _clearHeight - 0.03f, zEnd - 2.6f), false);
            AddCeilingLight(parent, new Vector3(midX + 1.4f, fy + _clearHeight - 0.03f, zEnd - 2.6f), false);

            MeshHelper.CreateBox("LabAC", parent,
                new Vector3(windowWallX + (leftSide ? 0.14f : -0.14f), fy + 2.95f, zStart + 2.2f),
                new Vector3(0.24f, 0.30f, 1.15f), _mats.DeskWhite, false);
        }

        private void CreateLabDeskBank(Transform parent, float centerX, float fy, float rz, float width)
        {
            // White desk top + royal-blue front edge band (photo 4)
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
            // Monitor stand + bezel + screen
            MeshHelper.CreateBox("MonStand", parent, new Vector3(x, fy + 0.84f, rz - 0.14f), new Vector3(0.14f, 0.14f, 0.10f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Monitor", parent, new Vector3(x, fy + 0.99f, rz - 0.12f), new Vector3(0.48f, 0.30f, 0.04f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Screen", parent, new Vector3(x, fy + 0.99f, rz - 0.098f), new Vector3(0.44f, 0.26f, 0.01f), _mats.MonitorScreen, false);
            // PC Tower + Keyboard
            MeshHelper.CreateBox("Tower", parent, new Vector3(x + 0.26f, fy + 0.92f, rz - 0.08f), new Vector3(0.15f, 0.34f, 0.32f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Keyboard", parent, new Vector3(x - 0.04f, fy + 0.775f, rz + 0.10f), new Vector3(0.36f, 0.02f, 0.13f), _mats.CharcoalGray, false);
            // Blue classroom chair (photo 4)
            MeshHelper.CreateBox("ChairSeat", parent, new Vector3(x, fy + 0.44f, rz + 0.52f), new Vector3(0.38f, 0.04f, 0.38f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("ChairBack", parent, new Vector3(x, fy + 0.66f, rz + 0.70f), new Vector3(0.38f, 0.36f, 0.04f), _mats.RoyalBlue, false);
        }

        private void BuildRearBathrooms(Transform parent, int floor, float fy, float wallLimitX)
        {
            float z0 = BuildingSpec.RearZoneStartZ;
            float z1 = BuildingSpec.RearZoneEndZ - 0.4f;

            // Left bathroom present on all floors (PB, 1..3 as 1 of 2, Floor 4 as the 1 bathroom at the end)
            BuildBathroomWing(parent, $"Bathroom_Left_F{floor}", fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, z0, z1, true, floor == 4 ? "BAÑO" : "DAMAS");

            if (floor <= 3)
            {
                // Right bathroom on Floors 0..3 ("2 baños al fondo" on Floors 1..3)
                BuildBathroomWing(parent, $"Bathroom_Right_F{floor}", fy, BuildingSpec.CorridorHalfWidth, wallLimitX, z0, z1, false, "VARONES");
            }
            else
            {
                // Floor 4 right rear: Network / Server Room (only 1 bathroom on Floor 4 per spec)
                BuildServerRoomWing(parent, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, z0, z1);
            }
        }

        private void BuildBathroomWing(Transform parent, string name, float fy, float minX, float maxX, float z0, float z1, bool leftSide, string label)
        {
            GameObject bath = MeshHelper.CreateGroup(name, parent);
            float dir = leftSide ? -1f : 1f;
            float wallX = leftSide ? -BuildingSpec.CorridorHalfWidth : BuildingSpec.CorridorHalfWidth;
            float doorZ = z0 + 1.4f;

            // Partition wall along corridor with doorway
            MeshHelper.CreateBox("BathDoorHeader", bath.transform,
                new Vector3(wallX, fy + 2.85f, doorZ),
                new Vector3(BuildingSpec.WallThickness, _clearHeight - 2.25f, 1.3f), _mats.BathroomTile);
            MeshHelper.CreateBox("BathCorrWall", bath.transform,
                new Vector3(wallX, fy + _clearHeight * 0.5f, (doorZ + 0.65f + z1) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, _clearHeight, z1 - (doorZ + 0.65f)), _mats.BathroomTile);

            MeshHelper.CreateTextSign("BathSign", bath.transform,
                new Vector3(wallX - dir * 0.12f, fy + 2.55f, doorZ),
                new Vector3(0f, dir < 0 ? -90f : 90f, 0f), label, Color.white, 0.035f, 36);
            MeshHelper.CreateBox("BathSignBg", bath.transform,
                new Vector3(wallX - dir * 0.10f, fy + 2.55f, doorZ),
                new Vector3(0.03f, 0.28f, 0.65f), _mats.RoyalBlue, false);

            // Interactive bathroom door
            GameObject pivot = MeshHelper.CreateGroup("BathDoorPivot", bath.transform, new Vector3(wallX, fy, doorZ - 0.55f));
            pivot.AddComponent<DoorController>().Configure(dir < 0 ? -85f : 85f);
            MeshHelper.CreateBox("BathDoor", pivot.transform,
                new Vector3(0f, 1.10f, 0.55f), new Vector3(0.06f, 2.20f, 1.10f), _mats.DarkWoodDoor);

            // 3 Toilet cubicles along the back
            float outerX = leftSide ? minX + 0.9f : maxX - 0.9f;
            for (int c = 0; c < 3; c++)
            {
                float cz = z0 + 2.6f + c * 1.45f;
                MeshHelper.CreateBox($"CubicleDiv_{c}", bath.transform,
                    new Vector3(outerX, fy + 1.0f, cz + 0.70f), new Vector3(1.5f, 2.0f, 0.06f), _mats.BathroomTile);
                MeshHelper.CreateBox($"Toilet_{c}", bath.transform,
                    new Vector3(outerX + (leftSide ? -0.4f : 0.4f), fy + 0.22f, cz), new Vector3(0.45f, 0.44f, 0.40f), _mats.CeramicWhite);
            }

            // Sink counter + mirror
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
                lightObj.transform.localPosition = pos - new Vector3(0f, 0.25f, 0f);
                var light = lightObj.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.96f, 0.98f, 1.0f);
                light.intensity = 1.6f;
                light.range = 12f;
            }
        }
    }
}
