using UnityEngine;
using FicctModulo236.Interaction;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Master orchestrator for constructing the 5-story interior of Módulo 236 (FICCT - UAGRM).
    /// Coordinates floor slabs, corridors, and delegates specialized construction to:
    /// - CirculationBuilder: dual elevators and granite staircases.
    /// - RoomInteriorBuilder: library, classrooms, computer labs, auditorium, and faculty offices.
    /// - FacilityInteriorBuilder: restrooms, student service counter, snack kiosk, and amenities.
    /// </summary>
    public sealed class InteriorBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly float _clearHeight = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;

        private readonly CirculationBuilder _circulation;
        private readonly RoomInteriorBuilder _rooms;
        private readonly FacilityInteriorBuilder _facilities;

        public InteriorBuilder(MaterialLibrary mats)
        {
            _mats = mats;
            _circulation = new CirculationBuilder(mats);
            _rooms = new RoomInteriorBuilder(mats);
            _facilities = new FacilityInteriorBuilder(mats);
        }

        public GameObject Build(Transform parent)
        {
            GameObject root = MeshHelper.CreateGroup("InteriorBuilding", parent);

            BuildSlabsAndCeilings(root.transform);
            _circulation.BuildElevators(root.transform);
            _circulation.BuildStaircases(root.transform);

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
                _rooms.BuildLibrary(floorRoot.transform, fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, BuildingSpec.RoomBoundsZ[0], BuildingSpec.RoomBoundsZ[2]);
                _rooms.BuildServerHallwayInterior(floorRoot.transform, fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, BuildingSpec.RoomBoundsZ[2], BuildingSpec.RoomBoundsZ[3]);

                // Right side: Student Service Counter (Z = 11.4 to 21.6), Snack Kiosk (Z = 21.6 to 31.8), Faculty Offices (Z = 31.8 to 41.8)
                _facilities.BuildStudentServiceCounter(floorRoot.transform, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, BuildingSpec.RoomBoundsZ[0], BuildingSpec.RoomBoundsZ[1]);
                _facilities.BuildSnackKiosk(floorRoot.transform, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, BuildingSpec.RoomBoundsZ[1], BuildingSpec.RoomBoundsZ[2]);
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

            _facilities.BuildRearBathrooms(floorRoot.transform, floor, fy, wallLimitX, _rooms);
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

                _facilities.BuildStudentBench(lobby.transform, new Vector3(-4.5f, fy, 2.2f), 0f);
                _facilities.BuildStudentBench(lobby.transform, new Vector3(4.5f, fy, 2.2f), 0f);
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
                _facilities.BuildStudentBench(lobby.transform, new Vector3(-1.8f, fy, 7.6f), 0f);
                _facilities.BuildStudentBench(lobby.transform, new Vector3(1.8f, fy, 7.6f), 0f);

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
                _facilities.BuildStudentBench(lobby.transform, new Vector3(-3.2f, fy, 2.2f), 0f);
                _facilities.BuildStudentBench(lobby.transform, new Vector3(3.2f, fy, 2.2f), 0f);

                MeshHelper.CreateBox("FrontOverlookRail_L", lobby.transform,
                    new Vector3(-3.2f, fy + 0.52f, 0.90f), new Vector3(5.4f, 1.05f, 0.08f), _mats.AluminumMetal, true);
                MeshHelper.CreateBox("FrontOverlookRail_R", lobby.transform,
                    new Vector3(3.2f, fy + 0.52f, 0.90f), new Vector3(5.4f, 1.05f, 0.08f), _mats.AluminumMetal, true);
            }

            InteriorLightingHelper.AddCeilingLight(lobby.transform, new Vector3(0f, fy + _clearHeight - 0.03f, 7.2f), _mats.FluorescentGlow, true);
        }

        private void BuildCorridor(Transform parent, int floor, float fy)
        {
            GameObject corr = MeshHelper.CreateGroup("Corridor", parent);

            // Ceiling fluorescent light fixtures along corridor (photos 5 & 6)
            for (float z = 13.0f; z <= 41.0f; z += 4.6f)
            {
                bool withPointLight = Mathf.Approximately(z, 17.6f) || Mathf.Approximately(z, 31.4f);
                InteriorLightingHelper.AddCeilingLight(corr.transform, new Vector3(0f, fy + _clearHeight - 0.03f, z), _mats.FluorescentGlow, withPointLight);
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
                _facilities.BuildStudentBench(corr.transform, new Vector3(0.70f, fy, studyZ), -90f);
            }

            // Recessed stainless steel refrigerated drinking water fountain (photos 20, 25)
            _facilities.BuildWaterFountain(corr.transform, new Vector3(-1.64f, fy, 24.0f), 90f);

            // Recessed red fire hose cabinet with glass window (photos 24, 39)
            _facilities.BuildFireCabinet(corr.transform, new Vector3(-1.64f, fy, 36.0f), 90f);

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
                _rooms.BuildComputerLabInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
            }
            else if (floor == 1 && !leftSide && roomIndex == 1)
            {
                _rooms.BuildAuditoriumInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd);
            }
            else if (floor == 0)
            {
                _rooms.BuildFacultyOfficesInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd);
            }
            else
            {
                _rooms.BuildStandardClassroomInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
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
    }
}
