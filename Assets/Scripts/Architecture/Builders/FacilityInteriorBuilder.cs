using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Specialized builder responsible for common building facilities and amenities:
    /// Restroom wings (damas/varones with granite vanities, urinals, and cubicles),
    /// Student Service Counter (with queue management TV), Snack Kiosk (with coolers and shelves),
    /// corridor water fountains, fire hose cabinets, and student waiting benches.
    /// </summary>
    public sealed class FacilityInteriorBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly float _clearHeight = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;

        public FacilityInteriorBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public void BuildRearBathrooms(Transform parent, int floor, float fy, float wallLimitX, RoomInteriorBuilder roomBuilder)
        {
            float z0 = BuildingSpec.RearZoneStartZ;
            float z1 = BuildingSpec.RearZoneEndZ - 0.4f;

            // Left = Men's restroom (with urinals), Right = Women's restroom (no urinals); no signs on doors
            BuildBathroomWing(parent, $"Bathroom_Left_F{floor}", fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, z0, z1, true, true);

            if (floor <= 3)
            {
                BuildBathroomWing(parent, $"Bathroom_Right_F{floor}", fy, BuildingSpec.CorridorHalfWidth, wallLimitX, z0, z1, false, false);
            }
            else
            {
                roomBuilder.BuildServerRoomWing(parent, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, z0, z1);
            }
        }

        public void BuildBathroomWing(Transform parent, string name, float fy, float minX, float maxX, float z0, float z1, bool leftSide, bool isMens)
        {
            GameObject bath = MeshHelper.CreateGroup(name, parent);
            float dir = leftSide ? -1f : 1f;
            float wallX = leftSide ? -BuildingSpec.CorridorHalfWidth : BuildingSpec.CorridorHalfWidth;
            float doorZ = z0 + 1.25f;
            float doorHalfW = 0.55f;
            float wingW = Mathf.Abs(maxX - minX);
            float wingMidX = (minX + maxX) * 0.5f;

            // 1. Full perimeter ceramic wall tiling (white square ceramic tile from floor to ceiling, photo 22)
            // Front partition wall against adjacent classroom (Z = z0)
            MeshHelper.CreateBox("BathFrontWall", bath.transform,
                new Vector3(wingMidX, fy + _clearHeight * 0.5f, z0 + 0.02f),
                new Vector3(wingW, _clearHeight, 0.04f), _mats.BathroomTile);

            // Rear exterior wall lining (Z = z1) positioned inside exterior wall (photo 22)
            MeshHelper.CreateBox("BathRearWall", bath.transform,
                new Vector3(wingMidX, fy + _clearHeight * 0.5f, z1 - 0.10f),
                new Vector3(wingW, _clearHeight, 0.04f), _mats.BathroomTile);

            // Exterior jalousie window at rear wall letting daylight into restroom (photo 22)
            float winCenterX = wingMidX;
            MeshHelper.CreateBox("BathJalousieWindow", bath.transform,
                new Vector3(winCenterX, fy + 2.05f, z1 - 0.125f),
                new Vector3(1.60f, 1.40f, 0.03f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("BathJalousieFrame", bath.transform,
                new Vector3(winCenterX, fy + 2.05f, z1 - 0.13f),
                new Vector3(1.68f, 1.48f, 0.05f), _mats.AluminumMetal, false);
            for (int l = 0; l < 4; l++)
            {
                MeshHelper.CreateBox($"BathJalousieLouver_{l}", bath.transform,
                    new Vector3(winCenterX, fy + 1.50f + l * 0.35f, z1 - 0.135f),
                    new Vector3(1.58f, 0.04f, 0.04f), _mats.AluminumMetal, false);
            }

            // Outer building side wall lining
            float outerWallX = leftSide ? minX + 0.02f : maxX - 0.02f;
            MeshHelper.CreateBox("BathOuterWall", bath.transform,
                new Vector3(outerWallX, fy + _clearHeight * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(0.04f, _clearHeight, z1 - z0), _mats.BathroomTile);

            // Complete corridor-side tiled wall (pre-door, header, post-door) so door sits flush in frame
            MeshHelper.CreateBox("BathWallPre", bath.transform,
                new Vector3(wallX, fy + _clearHeight * 0.5f, (z0 + (doorZ - doorHalfW)) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, _clearHeight, (doorZ - doorHalfW) - z0), _mats.BathroomTile);
            MeshHelper.CreateBox("BathDoorHeader", bath.transform,
                new Vector3(wallX, fy + 2.85f, doorZ),
                new Vector3(BuildingSpec.WallThickness, _clearHeight - 2.25f, doorHalfW * 2f), _mats.BathroomTile);
            MeshHelper.CreateBox("BathCorrWall", bath.transform,
                new Vector3(wallX, fy + _clearHeight * 0.5f, ((doorZ + doorHalfW) + z1) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, _clearHeight, z1 - (doorZ + doorHalfW)), _mats.BathroomTile);

            // Flush interior-swinging door (no corridor sign; men's vs women's distinguished by urinals)
            GameObject pivot = MeshHelper.CreateGroup("BathDoorPivot", bath.transform, new Vector3(wallX, fy, doorZ - doorHalfW));
            pivot.AddComponent<DoorHingeAnchor>().openAngle = (dir < 0 ? 85f : -85f);
            MeshHelper.CreateBox("BathDoor", pivot.transform,
                new Vector3(0f, 1.10f, doorHalfW), new Vector3(0.06f, 2.20f, doorHalfW * 2f), _mats.DarkWoodDoor);

            // Floating speckled granite vanity counter along tiled corridor wall (photo 22)
            float sinkX = wallX + dir * 0.42f;
            float sinkZ = z0 + 3.65f;
            float counterLen = 2.85f;
            MeshHelper.CreateBox("GraniteVanityCounter", bath.transform,
                new Vector3(sinkX, fy + 0.85f, sinkZ),
                new Vector3(0.62f, 0.07f, counterLen), _mats.GraniteSpeckled);

            for (int b = 0; b < 3; b++)
            {
                float bz = sinkZ - 0.90f + b * 0.90f;
                MeshHelper.CreateBox($"PorcelainBasin_{b}", bath.transform,
                    new Vector3(sinkX, fy + 0.87f, bz), new Vector3(0.38f, 0.04f, 0.48f), _mats.CeramicWhite, false);
                MeshHelper.CreateCylinder($"Faucet_{b}", bath.transform,
                    new Vector3(sinkX - dir * 0.18f, fy + 0.95f, bz), new Vector3(0.025f, 0.12f, 0.025f), _mats.AluminumMetal, false);
                MeshHelper.CreateCylinder($"DrainPipe_{b}", bath.transform,
                    new Vector3(sinkX, fy + 0.65f, bz), new Vector3(0.04f, 0.35f, 0.04f), _mats.DeskWhite, false);

                // 3 individual aluminum-framed vertical mirrors above each basin (photo 22)
                MeshHelper.CreateBox($"VanityMirror_{b}", bath.transform,
                    new Vector3(wallX + dir * 0.11f, fy + 1.52f, bz),
                    new Vector3(0.02f, 0.92f, 0.64f), _mats.Mirror, false);
                MeshHelper.CreateBox($"MirrorFrame_{b}", bath.transform,
                    new Vector3(wallX + dir * 0.105f, fy + 1.52f, bz),
                    new Vector3(0.02f, 0.96f, 0.68f), _mats.AluminumMetal, false);
            }

            // Floor drain strainer (photo 22)
            MeshHelper.CreateBox("FloorDrain", bath.transform,
                new Vector3(sinkX + dir * 0.80f, fy + 0.005f, sinkZ + 1.20f),
                new Vector3(0.18f, 0.01f, 0.18f), _mats.DarkMetal, false);

            // Local reflection probe so vanity mirrors reflect the tiled bathroom interior
            GameObject probeGo = new GameObject("BathroomReflectionProbe");
            probeGo.transform.SetParent(bath.transform, false);
            probeGo.transform.localPosition = new Vector3(wallX + dir * 1.40f, fy + 1.55f, sinkZ);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            probe.resolution = 128;
            probe.boxProjection = true;
            probe.size = new Vector3(4.5f, 3.6f, 5.5f);
            probe.intensity = 1.0f;

            // Wall-mounted ceramic urinals past the vanity along the same tiled wall with ceramic privacy dividers (Men's left wing only, photo 22)
            if (isMens)
            {
                float urinalX = wallX + dir * 0.28f;
                for (int u = 0; u < 3; u++)
                {
                    float uz = sinkZ + counterLen * 0.5f + 0.48f + u * 0.72f;
                    MeshHelper.CreateBox($"UrinalBody_{u}", bath.transform,
                        new Vector3(urinalX, fy + 0.72f, uz), new Vector3(0.32f, 0.58f, 0.34f), _mats.CeramicWhite, true);
                    MeshHelper.CreateCylinder($"UrinalPipe_{u}", bath.transform,
                        new Vector3(urinalX, fy + 1.12f, uz), new Vector3(0.025f, 0.18f, 0.025f), _mats.AluminumMetal, false);

                    // Privacy dividers flanking urinals (photo 22)
                    MeshHelper.CreateBox($"UrinalDiv_{u}", bath.transform,
                        new Vector3(urinalX + dir * 0.08f, fy + 0.85f, uz + 0.36f),
                        new Vector3(0.40f, 0.72f, 0.04f), _mats.CeramicWhite, true);
                }
                // Initial privacy divider before first urinal
                MeshHelper.CreateBox("UrinalDiv_Front", bath.transform,
                    new Vector3(urinalX + dir * 0.08f, fy + 0.85f, sinkZ + counterLen * 0.5f + 0.12f),
                    new Vector3(0.40f, 0.72f, 0.04f), _mats.CeramicWhite, true);
            }

            // Raised white laminated toilet cubicles with aluminum frames along outer wall (photos 23, 26)
            // Women's bathroom has more cubicles (5) due to no urinals; Men's has 3 cubicles + 3 urinals
            int cubicleCount = isMens ? 3 : 5;
            float cubicleSpacing = isMens ? 1.45f : 0.95f;
            float cubicleDepth = isMens ? 1.50f : 1.35f;
            float outerX = leftSide ? minX + 0.85f : maxX - 0.85f;
            float doorX = outerX - dir * 0.75f;

            for (int c = 0; c < cubicleCount; c++)
            {
                float cz = z0 + 1.80f + c * cubicleSpacing;
                MeshHelper.CreateBox($"CubicleDiv_{c}", bath.transform,
                    new Vector3(outerX, fy + 1.12f, cz + cubicleSpacing * 0.5f),
                    new Vector3(cubicleDepth, 1.90f, 0.04f), _mats.Whiteboard, true);
                MeshHelper.CreateBox($"CubiclePost_{c}", bath.transform,
                    new Vector3(doorX, fy + 1.05f, cz + cubicleSpacing * 0.5f),
                    new Vector3(0.06f, 2.10f, 0.06f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox($"CubicleDoor_{c}", bath.transform,
                    new Vector3(doorX, fy + 1.10f, cz + 0.06f),
                    new Vector3(0.04f, 1.85f, Mathf.Min(0.85f, cubicleSpacing - 0.08f)), _mats.Whiteboard, true);

                // Upper aluminum ventilation louver above cubicle on tiled wall (photo 23)
                MeshHelper.CreateBox($"CubicleVent_{c}", bath.transform,
                    new Vector3(outerWallX, fy + 2.70f, cz + cubicleSpacing * 0.5f),
                    new Vector3(0.05f, 0.38f, 0.65f), _mats.AluminumMetal, false);

                // Flush-valve white ceramic toilet bowl (photo 26)
                MeshHelper.CreateBox($"ToiletBowl_{c}", bath.transform,
                    new Vector3(outerX + dir * 0.42f, fy + 0.22f, cz), new Vector3(0.45f, 0.42f, 0.36f), _mats.CeramicWhite, true);
                MeshHelper.CreateCylinder($"ToiletFlushPipe_{c}", bath.transform,
                    new Vector3(outerX + dir * 0.68f, fy + 0.55f, cz), new Vector3(0.03f, 0.30f, 0.03f), _mats.AluminumMetal, false);
            }

            InteriorLightingHelper.AddCeilingLight(bath.transform, new Vector3(sinkX, fy + _clearHeight - 0.03f, sinkZ), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(bath.transform, new Vector3(wingMidX, fy + _clearHeight - 0.03f, (z0 + z1) * 0.5f), _mats.FluorescentGlow, false);
        }

        public void BuildStudentServiceCounter(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Zona 04: Atención al Estudiante (Z = 13.5 .. 19.0, X = -7.45 .. 7.45).
            // Facing -Z toward open lobby & elevators (photos 30, 32, 35, 37).
            // Structural walls are built by GroundFloorPlanner (Wall_PB_FrontBoundary_Z13.5 and Wall_PB_Interior_Galeria_Divider_X_right).
            GameObject srv = MeshHelper.CreateGroup("StudentServiceCounter", parent);
            float frontZ = zStart;
            float clearH = _clearHeight;
            float wallFaceZ = frontZ - BuildingSpec.WallThickness * 0.5f;

            float winX0 = -1.60f;
            float winX1 = 3.20f;
            float winMidX = (winX0 + winX1) * 0.5f;
            float winW = winX1 - winX0;
            float doorX = 5.80f;

            // 1. Granite Service Ledge / Countertop (1.00m height, 0.50m depth protruding 0.20m toward vestíbulo)
            MeshHelper.CreateBox("CounterLedge_Granite", srv.transform,
                new Vector3(winMidX, fy + 1.00f, wallFaceZ + 0.06f),
                new Vector3(winW + 0.12f, 0.06f, 0.50f), _mats.GraniteSpeckled, true);

            // 2. Laminated Glass Service Window with Aluminum Frame, Horizontal Transom & Vertical Dividers
            // Lower service glass (h = 1.03m to 1.85m)
            MeshHelper.CreateBox("GlassWindow_Lower", srv.transform,
                new Vector3(winMidX, fy + 1.44f, frontZ),
                new Vector3(winW, 0.82f, 0.04f), _mats.ClearGlass, false);
            // Upper fixed transom glass (h = 1.85m to 2.38m)
            MeshHelper.CreateBox("GlassWindow_Upper", srv.transform,
                new Vector3(winMidX, fy + 2.12f, frontZ),
                new Vector3(winW, 0.50f, 0.04f), _mats.ClearGlass, false);

            // Perimeter and horizontal aluminum mullions
            MeshHelper.CreateBox("Mullion_Left", srv.transform,
                new Vector3(winX0 + 0.03f, fy + 1.70f, frontZ),
                new Vector3(0.06f, 1.36f, 0.08f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Mullion_Right", srv.transform,
                new Vector3(winX1 - 0.03f, fy + 1.70f, frontZ),
                new Vector3(0.06f, 1.36f, 0.08f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Mullion_Bottom", srv.transform,
                new Vector3(winMidX, fy + 1.03f, frontZ),
                new Vector3(winW, 0.04f, 0.08f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Mullion_Transom", srv.transform,
                new Vector3(winMidX, fy + 1.85f, frontZ),
                new Vector3(winW, 0.05f, 0.08f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Mullion_Top", srv.transform,
                new Vector3(winMidX, fy + 2.38f, frontZ),
                new Vector3(winW, 0.06f, 0.08f), _mats.AluminumMetal, false);

            // Vertical dividers dividing into 3 teller stations (Photos 35, 37)
            float station1X = winX0 + winW * 0.333f;
            float station2X = winX0 + winW * 0.666f;
            MeshHelper.CreateBox("Mullion_Div1", srv.transform,
                new Vector3(station1X, fy + 1.70f, frontZ),
                new Vector3(0.05f, 1.34f, 0.07f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Mullion_Div2", srv.transform,
                new Vector3(station2X, fy + 1.70f, frontZ),
                new Vector3(0.05f, 1.34f, 0.07f), _mats.AluminumMetal, false);

            // Document pass-through cutout slots and circular intercoms at 3 stations (Photo 37)
            float[] tellerXs = { winX0 + winW * 0.166f, winX0 + winW * 0.50f, winX0 + winW * 0.833f };
            for (int t = 0; t < tellerXs.Length; t++)
            {
                float tx = tellerXs[t];
                // Pass-through slot
                MeshHelper.CreateBox($"PassSlot_{t + 1}", srv.transform,
                    new Vector3(tx, fy + 1.06f, frontZ),
                    new Vector3(0.40f, 0.07f, 0.09f), _mats.AluminumMetal, false);
                // Circular intercom speaker grille on glass
                GameObject intercom = MeshHelper.CreateCylinder($"Intercom_{t + 1}", srv.transform,
                    new Vector3(tx, fy + 1.50f, frontZ - 0.025f),
                    new Vector3(0.10f, 0.015f, 0.10f), _mats.AluminumMetal, false);
                intercom.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            }

            // 3. Blue institutional suggestions / requests mailbox on the wall to the left (photo 41)
            MeshHelper.CreateBox("SrvBlueMailbox", srv.transform,
                new Vector3(winX0 - 1.20f, fy + 1.45f, wallFaceZ - 0.05f),
                new Vector3(0.42f, 0.48f, 0.10f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("MailboxSlot", srv.transform,
                new Vector3(winX0 - 1.20f, fy + 1.58f, wallFaceZ - 0.105f),
                new Vector3(0.25f, 0.03f, 0.02f), _mats.DarkMetal, false);

            // 4. Large corkboard to the right of window (photo 37)
            MeshHelper.CreateBox("SrvCorkBoard", srv.transform,
                new Vector3(4.25f, fy + 1.60f, wallFaceZ - 0.02f),
                new Vector3(1.40f, 1.20f, 0.04f), _mats.CorkBoard, false);

            // 5. Staff wooden door with structural frame, door handle, and aluminum louvers/celosias above door (Photo 30)
            GameObject srvDoorPivot = MeshHelper.CreateGroup("SrvDoorPivot", srv.transform, new Vector3(doorX - 0.55f, fy, frontZ));
            srvDoorPivot.AddComponent<DoorHingeAnchor>().openAngle = -85f;
            MeshHelper.CreateBox("SrvDoorLeaf", srvDoorPivot.transform,
                new Vector3(0.55f, 1.05f, 0f), new Vector3(1.08f, 2.10f, 0.05f), _mats.DarkWoodDoor);
            MeshHelper.CreateBox("DoorHandle_Outer", srvDoorPivot.transform,
                new Vector3(0.98f, 1.00f, -0.04f), new Vector3(0.04f, 0.14f, 0.06f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("DoorHandle_Inner", srvDoorPivot.transform,
                new Vector3(0.98f, 1.00f, 0.04f), new Vector3(0.04f, 0.14f, 0.06f), _mats.AluminumMetal, false);

            // Structural door frame (jambs + lintel header) with recess
            MeshHelper.CreateBox("SrvDoorFrame_JambL", srv.transform,
                new Vector3(doorX - 0.58f, fy + 1.125f, frontZ),
                new Vector3(0.08f, 2.25f, 0.12f), _mats.DarkWoodDoor);
            MeshHelper.CreateBox("SrvDoorFrame_JambR", srv.transform,
                new Vector3(doorX + 0.58f, fy + 1.125f, frontZ),
                new Vector3(0.08f, 2.25f, 0.12f), _mats.DarkWoodDoor);
            MeshHelper.CreateBox("SrvDoorFrame_Header", srv.transform,
                new Vector3(doorX, fy + 2.20f, frontZ),
                new Vector3(1.24f, 0.10f, 0.12f), _mats.DarkWoodDoor);

            // Baseboards along front boundary wall facing lobby
            MeshHelper.CreateBox("Baseboard_Srv_L", srv.transform,
                new Vector3((minX + winX0) * 0.5f, fy + 0.04f, wallFaceZ - 0.02f),
                new Vector3(winX0 - minX, 0.08f, 0.04f), _mats.PorticoGray);
            MeshHelper.CreateBox("Baseboard_Srv_Mid", srv.transform,
                new Vector3((winX1 + (doorX - 0.62f)) * 0.5f, fy + 0.04f, wallFaceZ - 0.02f),
                new Vector3((doorX - 0.62f) - winX1, 0.08f, 0.04f), _mats.PorticoGray);
            MeshHelper.CreateBox("Baseboard_Srv_R", srv.transform,
                new Vector3(((doorX + 0.62f) + maxX) * 0.5f, fy + 0.04f, wallFaceZ - 0.02f),
                new Vector3(maxX - (doorX + 0.62f), 0.08f, 0.04f), _mats.PorticoGray);

            // Upper ventilation louvers (celosía superior) between 2.15m and 2.75m inside door cutout
            GameObject louvers = MeshHelper.CreateGroup("DoorLouvers", srv.transform, new Vector3(doorX, fy + 2.45f, frontZ));
            MeshHelper.CreateBox("LouverFrame", louvers.transform, Vector3.zero, new Vector3(1.10f, 0.60f, 0.06f), _mats.AluminumMetal, false);
            for (int l = -4; l <= 4; l++)
            {
                MeshHelper.CreateBox($"LouverBlade_{l}", louvers.transform,
                    new Vector3(0f, l * 0.06f, 0f), new Vector3(1.04f, 0.02f, 0.04f), _mats.AluminumMetal, false);
            }

            // 6. Queue Management TV (Pantalla de turnos LCD) facing -Z (photos 30, 37)
            // Mounted on metal bracket protruding from wall, with dark casing and high-res screen quad tilted towards students
            GameObject tvGroup = MeshHelper.CreateGroup("QueueTv", srv.transform, new Vector3(winMidX, fy + 2.72f, wallFaceZ - 0.18f));
            tvGroup.transform.localEulerAngles = new Vector3(-8f, 0f, 0f);
            MeshHelper.CreateBox("QueueTv_Mount", tvGroup.transform,
                new Vector3(0f, 0f, 0.10f), new Vector3(0.30f, 0.25f, 0.18f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("QueueTv_Casing", tvGroup.transform,
                Vector3.zero, new Vector3(1.36f, 0.79f, 0.04f), _mats.DarkMetal, false);
            MeshHelper.CreateQuad("QueueTv_Screen", tvGroup.transform,
                new Vector3(0f, 0f, -0.025f), Vector3.zero, new Vector2(1.32f, 0.75f), _mats.StudentTv);

            // Institutional Relief Sign "ATENCIÓN AL ESTUDIANTE"
            MeshHelper.CreateTextSign("ServiceSign", srv.transform,
                new Vector3(winMidX, fy + 3.32f, wallFaceZ - 0.025f), Vector3.zero,
                "ATENCION AL ESTUDIANTE", _mats, new Color(0.10f, 0.28f, 0.66f), Color.white, 3.40f, 0.38f);

            // 7. Interior Office Workstations (behind the counter)
            float deskZ = frontZ + 1.60f;
            float[] deskXPositions = { winX0 + winW * 0.25f, winX0 + winW * 0.75f };
            for (int i = 0; i < deskXPositions.Length; i++)
            {
                float dx = deskXPositions[i];
                MeshHelper.CreateBox($"Desk_{i}", srv.transform,
                    new Vector3(dx, fy + 0.38f, deskZ), new Vector3(1.50f, 0.75f, 0.80f), _mats.DeskWhite);
                MeshHelper.CreateBox($"Monitor_{i}", srv.transform,
                    new Vector3(dx, fy + 0.98f, deskZ - 0.22f), new Vector3(0.50f, 0.32f, 0.04f), _mats.MonitorScreen, false);
                MeshHelper.CreateBox($"Cpu_{i}", srv.transform,
                    new Vector3(dx + 0.60f, fy + 0.25f, deskZ - 0.10f), new Vector3(0.22f, 0.45f, 0.45f), _mats.DarkMetal, false);
                MeshHelper.CreateBox($"Chair_{i}", srv.transform,
                    new Vector3(dx, fy + 0.45f, deskZ + 0.55f), new Vector3(0.48f, 0.85f, 0.48f), _mats.RoyalBlue, false);
            }

            // 4-Drawer Metal Archive Cabinet
            MeshHelper.CreateBox("ArchiveCabinet", srv.transform,
                new Vector3(-4.80f, fy + 0.75f, frontZ + 2.50f),
                new Vector3(0.55f, 1.45f, 0.65f), _mats.AluminumMetal);

            // Printer / Copier credenza
            MeshHelper.CreateBox("PrinterCredenza", srv.transform,
                new Vector3(-4.80f, fy + 0.40f, frontZ + 4.20f),
                new Vector3(0.60f, 0.80f, 1.20f), _mats.DeskWhite);
            MeshHelper.CreateBox("LaserPrinter", srv.transform,
                new Vector3(-4.80f, fy + 0.95f, frontZ + 4.20f),
                new Vector3(0.48f, 0.30f, 0.45f), _mats.CharcoalGray, false);

            InteriorLightingHelper.AddCeilingLight(srv.transform, new Vector3(winMidX, fy + clearH - 0.03f, frontZ + 2.50f), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(srv.transform, new Vector3(-3.50f, fy + clearH - 0.03f, frontZ + 2.50f), _mats.FluorescentGlow, false);
        }

        public void BuildSnackKiosk(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Zona 08: Tienda / Snack FICCT behind Library (Z = 39.0..45.4, X = -1.00..7.45)
            // Facing +Z into rear mini-hallway (photo 63).
            // Structural walls are built by GroundFloorPlanner.
            GameObject kiosk = MeshHelper.CreateGroup("SnackKioskPB", parent);
            float rearZ = zEnd;
            float clearH = _clearHeight;
            float midX = (minX + maxX) * 0.5f;

            // Glass storefront along rear mini-hallway (Z = 45.4, facing +Z, photo 63)
            float glassW = (maxX - minX) - 1.40f;
            float glassCenterX = minX + glassW * 0.5f;

            // Lower counter wall & glass service window facing rear mini-hallway
            MeshHelper.CreateBox("KioskFrontLow", kiosk.transform,
                new Vector3(glassCenterX, fy + 0.50f, rearZ),
                new Vector3(glassW, 1.00f, 0.08f), _mats.Whiteboard);
            MeshHelper.CreateBox("KioskFrontWindow", kiosk.transform,
                new Vector3(glassCenterX, fy + 1.65f, rearZ),
                new Vector3(glassW, 1.30f, 0.06f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("KioskFrontMullion", kiosk.transform,
                new Vector3(glassCenterX, fy + 1.02f, rearZ),
                new Vector3(glassW, 0.06f, 0.10f), _mats.AluminumMetal, false);

            // Service counter ledge
            MeshHelper.CreateBox("KioskCounterLedge", kiosk.transform,
                new Vector3(glassCenterX, fy + 1.02f, rearZ + 0.10f),
                new Vector3(glassW + 0.10f, 0.05f, 0.35f), _mats.GraniteSpeckled, true);

            // Glass entrance door on the right side of storefront
            GameObject kioskDoor = MeshHelper.CreateGroup("KioskDoorPivot", kiosk.transform, new Vector3(maxX - 1.30f, fy, rearZ));
            kioskDoor.AddComponent<DoorHingeAnchor>().openAngle = 85f;
            MeshHelper.CreateBox("KioskGlassDoor", kioskDoor.transform,
                new Vector3(0.60f, 1.15f, 0f), new Vector3(1.20f, 2.30f, 0.06f), _mats.ClearGlass);

            // Interior equipment (photo 63):
            // 1. Vertical Glass Refrigerated Drink Cooler (gaseosas / jugos)
            MeshHelper.CreateBox("DrinkCooler", kiosk.transform,
                new Vector3(minX + 1.20f, fy + 1.05f, zStart + 2.20f),
                new Vector3(0.90f, 2.10f, 0.70f), _mats.DrinkCooler, false);

            // 2. Multi-tier Snack and Pastry Rack (cuñapés, empanadas, papas fritas) along west wall
            MeshHelper.CreateBox("SnackShelfRack", kiosk.transform,
                new Vector3(minX + 0.60f, fy + 0.90f, zStart + 3.60f),
                new Vector3(0.50f, 1.80f, 1.40f), _mats.DarkMetal, false);
            for (int s = 0; s < 4; s++)
            {
                MeshHelper.CreateBox($"SnackTier_{s}", kiosk.transform,
                    new Vector3(minX + 0.75f, fy + 0.40f + s * 0.38f, zStart + 3.60f),
                    new Vector3(0.40f, 0.18f, 1.30f), _mats.GetSignMaterial($"SNACK_{s}", Color.yellow, Color.red), false);
            }

            // 3. Preparation Counter with Microwave & Coffee Maker
            MeshHelper.CreateBox("PrepCounter", kiosk.transform,
                new Vector3(minX + 2.60f, fy + 0.45f, zStart + 1.20f),
                new Vector3(1.80f, 0.90f, 0.65f), _mats.AluminumMetal);
            MeshHelper.CreateBox("Microwave", kiosk.transform,
                new Vector3(minX + 2.20f, fy + 1.05f, zStart + 1.20f),
                new Vector3(0.55f, 0.35f, 0.40f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("CoffeeMaker", kiosk.transform,
                new Vector3(minX + 3.00f, fy + 1.10f, zStart + 1.20f),
                new Vector3(0.35f, 0.45f, 0.35f), _mats.DarkMetal, false);

            // Institutional Sign "SNACK FICCT" facing rear mini-hallway (+Z)
            MeshHelper.CreateTextSign("KioskSign", kiosk.transform,
                new Vector3(midX, fy + 2.85f, rearZ + 0.08f), new Vector3(0f, 180f, 0f),
                "SNACK FICCT", _mats, new Color(0.85f, 0.15f, 0.15f), Color.white, 2.40f, 0.35f);

            InteriorLightingHelper.AddCeilingLight(kiosk.transform, new Vector3(midX, fy + clearH - 0.03f, (zStart + zEnd) * 0.5f), _mats.FluorescentGlow, true);
        }

        public void BuildRightGalleryPB(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Zona 06: Galería Abierta Derecha (Z = 13.5 .. 45.4, X = 7.45 .. 10.95)
            // Exterior covered colonnade open to outside parking & trees (photos 18, 34, 36, 56, 65).
            // Structural facade columns along X = 9.90m (hw - 0.30m) are generated by ExteriorBuilder at bay intervals.
            GameObject gal = MeshHelper.CreateGroup("RightGalleryPB", parent);
            float clearH = _clearHeight;
            float innerWallX = minX; // 7.45m
            float colX = 9.90f;      // Structural column line (hw - 0.30m)
            float outerColX = maxX;  // 10.95m

            // 0. Structural Portal Grid: Transverse tie beams & architrave beam (photos 18, 34, 56)
            // Tie beams connect inner library wall (X = 7.45m) with exterior columns (X = 9.90m) at each bay
            float beamMidX = (innerWallX + colX) * 0.5f;
            float beamLenX = colX - innerWallX;
            for (int b = 4; b <= 11; b++)
            {
                float bz = b * BuildingSpec.BayLength;
                if (bz >= zStart && bz <= zEnd)
                {
                    MeshHelper.CreateBox($"GalleryTieBeam_{b}", gal.transform,
                        new Vector3(beamMidX, fy + clearH - 0.175f, bz),
                        new Vector3(beamLenX, 0.35f, 0.32f), _mats.WhiteConcrete);
                }
            }

            // Continuous longitudinal architrave beam spanning column tops
            MeshHelper.CreateBox("GalleryArchitraveBeam", gal.transform,
                new Vector3(colX, fy + clearH - 0.175f, (zStart + zEnd) * 0.5f),
                new Vector3(0.40f, 0.35f, zEnd - zStart), _mats.WhiteConcrete);

            // Continuous baseboard along inner gallery wall (X = 7.45m)
            MeshHelper.CreateBox("GalleryBaseboard", gal.transform,
                new Vector3(innerWallX + 0.02f, fy + 0.04f, (zStart + zEnd) * 0.5f),
                new Vector3(0.04f, 0.08f, zEnd - zStart), _mats.PorticoGray);

            // 1. Concrete & Wood Student Waiting Benches along inner wall (photos 18, 34, 35)
            for (float bz = zStart + 4.0f; bz < zEnd - 3.0f; bz += 8.0f)
            {
                // White structural support legs
                MeshHelper.CreateBox($"BenchBase_L_{bz:F0}", gal.transform,
                    new Vector3(innerWallX + 0.42f, fy + 0.22f, bz - 0.70f),
                    new Vector3(0.48f, 0.44f, 0.12f), _mats.WhiteConcrete, true);
                MeshHelper.CreateBox($"BenchBase_R_{bz:F0}", gal.transform,
                    new Vector3(innerWallX + 0.42f, fy + 0.22f, bz + 0.70f),
                    new Vector3(0.48f, 0.44f, 0.12f), _mats.WhiteConcrete, true);

                // Hardwood seating planks
                MeshHelper.CreateBox($"BenchWoodPlank_{bz:F0}", gal.transform,
                    new Vector3(innerWallX + 0.42f, fy + 0.46f, bz),
                    new Vector3(0.52f, 0.05f, 1.80f), _mats.WoodBrown, true);
            }

            // 2. Cork Bulletin Boards for Student Announcements along inner wall (photo 36)
            float[] boardZ = { zStart + 8.0f, zStart + 28.0f };
            for (int i = 0; i < boardZ.Length; i++)
            {
                MeshHelper.CreateBox($"GalNoticeBoard_{i}", gal.transform,
                    new Vector3(innerWallX + 0.06f, fy + 1.65f, boardZ[i]),
                    new Vector3(0.04f, 1.20f, 2.00f), _mats.CorkBoard, false);
                MeshHelper.CreateBox($"GalNoticeFrame_{i}", gal.transform,
                    new Vector3(innerWallX + 0.055f, fy + 1.65f, boardZ[i]),
                    new Vector3(0.035f, 1.26f, 2.06f), _mats.AluminumMetal, false);

                // Academic announcement banner above board facing East (+X) into gallery
                MeshHelper.CreateTextSign($"GalNoticeSign_{i}", gal.transform,
                    new Vector3(innerWallX + 0.09f, fy + 2.38f, boardZ[i]), new Vector3(0f, -90f, 0f),
                    "AVISOS ACADEMICOS FICCT", _mats, new Color(0.12f, 0.35f, 0.65f), Color.white, 1.80f, 0.24f);
            }

            // 3. Waste & Recycling Bins (Blue = paper/plastic, Green = organic, Yellow = general)
            MeshHelper.CreateBox("RecycleBin_Paper", gal.transform,
                new Vector3(innerWallX + 0.35f, fy + 0.45f, zStart + 15.0f),
                new Vector3(0.38f, 0.90f, 0.38f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("RecycleBin_Organic", gal.transform,
                new Vector3(innerWallX + 0.35f, fy + 0.45f, zStart + 15.50f),
                new Vector3(0.38f, 0.90f, 0.38f), _mats.BolivianGreen, false);
            MeshHelper.CreateBox("RecycleBin_General", gal.transform,
                new Vector3(innerWallX + 0.35f, fy + 0.45f, zStart + 16.00f),
                new Vector3(0.38f, 0.90f, 0.38f), _mats.BolivianYellow, false);

            // Ceiling Luminaires along the gallery soffit
            for (float lz = zStart + 3.0f; lz < zEnd; lz += 6.0f)
            {
                InteriorLightingHelper.AddCeilingLight(gal.transform,
                    new Vector3((innerWallX + outerColX) * 0.5f, fy + clearH - 0.03f, lz), _mats.FluorescentGlow, false);
            }
        }

        public void BuildRearMiniHallwayPB(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Zona 09: Mini-Pasillo Trasero (Z = 45.4 .. 49.0, X = -7.45 .. 10.95)
            // Rear circulation & emergency egress to the sports plaza (photos 68, 69, 70).
            GameObject hall = MeshHelper.CreateGroup("RearMiniHallwayPB", parent);
            float clearH = _clearHeight;
            float midZ = (zStart + zEnd) * 0.5f;

            // 1. Emergency Exit Door with panic push-bar at west exterior wall (X = -7.45m)
            GameObject exitPivot = MeshHelper.CreateGroup("EmergencyExitPivot", hall.transform, new Vector3(minX, fy, midZ - 0.55f));
            exitPivot.AddComponent<DoorHingeAnchor>().openAngle = -90f;
            MeshHelper.CreateBox("ExitDoorLeaf", exitPivot.transform,
                new Vector3(0f, 1.15f, 0.55f), new Vector3(0.06f, 2.30f, 1.10f), _mats.DarkMetal);
            // Red panic push bar
            MeshHelper.CreateBox("PanicBar", exitPivot.transform,
                new Vector3(0.05f, 1.05f, 0.55f), new Vector3(0.06f, 0.08f, 0.90f), _mats.BolivianRed, false);

            // Structural door frame for emergency exit
            MeshHelper.CreateBox("ExitDoorFrame_JambL", hall.transform,
                new Vector3(minX, fy + 1.15f, midZ - 0.58f),
                new Vector3(0.12f, 2.30f, 0.08f), _mats.DarkMetal);
            MeshHelper.CreateBox("ExitDoorFrame_JambR", hall.transform,
                new Vector3(minX, fy + 1.15f, midZ + 0.58f),
                new Vector3(0.12f, 2.30f, 0.08f), _mats.DarkMetal);
            MeshHelper.CreateBox("ExitDoorFrame_Header", hall.transform,
                new Vector3(minX, fy + 2.30f, midZ),
                new Vector3(0.12f, 0.10f, 1.24f), _mats.DarkMetal);

            // Perimeter baseboard along rear hallway wall
            MeshHelper.CreateBox("RearHallwayBaseboard", hall.transform,
                new Vector3((minX + maxX) * 0.5f, fy + 0.04f, zEnd - 0.02f),
                new Vector3(maxX - minX, 0.08f, 0.04f), _mats.PorticoGray);

            // Upper ventilation louvers above emergency exit (photo 69)
            for (int l = 0; l < 4; l++)
            {
                MeshHelper.CreateBox($"ExitLouver_{l}", hall.transform,
                    new Vector3(minX + 0.03f, fy + 2.45f + l * 0.16f, midZ),
                    new Vector3(0.04f, 0.08f, 1.10f), _mats.AluminumMetal, false);
            }

            // Illuminated "SALIDA DE EMERGENCIA" Sign above door facing East (+X) into hallway
            MeshHelper.CreateTextSign("ExitSign_PB", hall.transform,
                new Vector3(minX + 0.12f, fy + 3.15f, midZ), new Vector3(0f, -90f, 0f),
                "SALIDA DE EMERGENCIA", _mats, new Color(0.10f, 0.65f, 0.25f), Color.white, 1.40f, 0.35f);

            // 2. Fire Protection: Hose Cabinet & 10kg ABC Extinguisher along rear solid wall
            MeshHelper.CreateBox("RearFireCabinet", hall.transform,
                new Vector3(0.0f, fy + 1.35f, zEnd - 0.11f),
                new Vector3(0.85f, 1.05f, 0.20f), _mats.FireCabinet, false);
            MeshHelper.CreateBox("RearExtinguisher", hall.transform,
                new Vector3(1.20f, fy + 1.15f, zEnd - 0.15f),
                new Vector3(0.22f, 0.65f, 0.22f), _mats.BolivianRed, false);

            // 3. Secondary Electrical Distribution Panel (Breaker Board) along rear solid wall
            MeshHelper.CreateBox("ElectricalPanel", hall.transform,
                new Vector3(3.50f, fy + 1.50f, zEnd - 0.08f),
                new Vector3(0.90f, 1.20f, 0.15f), _mats.AluminumMetal, false);

            // 4. Data network rack cabinet in rear hallway (photo 69)
            MeshHelper.CreateBox("RearNetworkRack", hall.transform,
                new Vector3(-1.80f, fy + 1.10f, zStart + 0.45f),
                new Vector3(0.70f, 2.10f, 0.70f), _mats.DarkMetal, true);
            MeshHelper.CreateBox("RearRackPatchPanel", hall.transform,
                new Vector3(-1.80f, fy + 1.50f, zStart + 0.12f),
                new Vector3(0.60f, 0.25f, 0.05f), _mats.FluorescentGlow, false);

            // 5. Wooden Storage Table & Metal Lockers (photo 69)
            MeshHelper.CreateBox("RearWoodTable", hall.transform,
                new Vector3(-4.50f, fy + 0.38f, zStart + 0.90f),
                new Vector3(1.60f, 0.75f, 0.75f), _mats.WoodBrown, true);
            MeshHelper.CreateBox("RearMetalLocker", hall.transform,
                new Vector3(-3.20f, fy + 0.95f, zStart + 2.40f),
                new Vector3(0.95f, 1.90f, 0.65f), _mats.AluminumMetal, true);

            // Ceiling Luminaires
            InteriorLightingHelper.AddCeilingLight(hall.transform, new Vector3(-3.0f, fy + clearH - 0.03f, midZ), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(hall.transform, new Vector3(4.0f, fy + clearH - 0.03f, midZ), _mats.FluorescentGlow, false);
        }

        public void BuildEntranceHall(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject hall = MeshHelper.CreateGroup("EntranceHall_PB01", parent);

            // 1. Entrance Rubber Mat / Runner
            MeshHelper.CreateBox("Tapete_Ingreso", hall.transform,
                new Vector3(0.40f, fy + 0.03f, zStart + 2.0f),
                new Vector3(2.40f, 0.02f, 3.00f), _mats.CharcoalGray, false);

            // 2. Entrance Glass Doors and Steel Frame at zStart + 0.8m
            GameObject glassDoors = MeshHelper.CreateGroup("Puertas_Vidrio_Acceso", hall.transform);
            // Frame posts
            MeshHelper.CreateBox("Marco_Izq", glassDoors.transform,
                new Vector3(-1.20f, fy + 1.25f, zStart + 0.80f),
                new Vector3(0.10f, 2.50f, 0.10f), _mats.DarkMetal);
            MeshHelper.CreateBox("Marco_Der", glassDoors.transform,
                new Vector3(2.00f, fy + 1.25f, zStart + 0.80f),
                new Vector3(0.10f, 2.50f, 0.10f), _mats.DarkMetal);
            MeshHelper.CreateBox("Marco_Dintel", glassDoors.transform,
                new Vector3(0.40f, fy + 2.45f, zStart + 0.80f),
                new Vector3(3.20f, 0.10f, 0.10f), _mats.DarkMetal);
            // Glass Panels
            MeshHelper.CreateBox("Vidrio_Puerta_1", glassDoors.transform,
                new Vector3(-0.35f, fy + 1.20f, zStart + 0.80f),
                new Vector3(1.50f, 2.30f, 0.04f), _mats.GreenGlass);
            MeshHelper.CreateBox("Vidrio_Puerta_2", glassDoors.transform,
                new Vector3(1.15f, fy + 1.20f, zStart + 0.80f),
                new Vector3(1.50f, 2.30f, 0.04f), _mats.GreenGlass);

            // 3. Security Guard Desk & Monitor at X = 2.40m, Z = zStart + 3.20m
            GameObject security = MeshHelper.CreateGroup("Puesto_Seguridad", hall.transform);
            MeshHelper.CreateBox("Escritorio_Guardia", security.transform,
                new Vector3(2.40f, fy + 0.40f, zStart + 3.20f),
                new Vector3(1.20f, 0.80f, 0.70f), _mats.DeskWhite);
            MeshHelper.CreateBox("Monitor_Seguridad", security.transform,
                new Vector3(2.40f, fy + 1.00f, zStart + 3.20f),
                new Vector3(0.50f, 0.35f, 0.08f), _mats.MonitorScreen);
            MeshHelper.CreateBox("Silla_Guardia", security.transform,
                new Vector3(2.40f, fy + 0.30f, zStart + 3.80f),
                new Vector3(0.50f, 0.60f, 0.50f), _mats.DarkMetal);

            // 4. University Information Totem / Directory at X = -1.60m, Z = zStart + 3.00m
            GameObject totem = MeshHelper.CreateGroup("Totem_Informativo_FICCT", hall.transform);
            MeshHelper.CreateBox("Base_Totem", totem.transform,
                new Vector3(-1.60f, fy + 1.10f, zStart + 3.00f),
                new Vector3(0.80f, 2.20f, 0.15f), _mats.DarkMetal);
            MeshHelper.CreateTextSign("Rotulo_Totem", totem.transform,
                new Vector3(-1.60f, fy + 1.70f, zStart + 2.90f),
                new Vector3(0f, 180f, 0f),
                "FICCT - CARRERAS\n- ING. INFORMATICA\n- ING. DE SISTEMAS\n- ING. EN REDES",
                _mats, new Color(0.08f, 0.12f, 0.22f), Color.white, 0.75f, 0.80f);

            // 5. Turnstiles / Access Gates at Z = zStart + 5.00m
            GameObject turnstiles = MeshHelper.CreateGroup("Control_Acceso_Torniquetes", hall.transform);
            float[] turnstileXs = new float[] { -0.60f, 0.40f, 1.40f };
            foreach (float tx in turnstileXs)
            {
                MeshHelper.CreateBox($"Torniquete_{tx:F1}", turnstiles.transform,
                    new Vector3(tx, fy + 0.50f, zStart + 5.00f),
                    new Vector3(0.30f, 1.00f, 0.80f), _mats.AluminumMetal);
            }

            // 6. Student Waiting Benches along walls (in entrance porch area before circulation core)
            BuildStudentBench(hall.transform, new Vector3(-2.10f, fy, zStart + 2.00f), 90f);
            BuildStudentBench(hall.transform, new Vector3(-2.10f, fy, zStart + 3.40f), 90f);
            BuildStudentBench(hall.transform, new Vector3(2.90f, fy, zStart + 2.00f), -90f);

            // 7. Academic Bulletin Boards in entrance waiting area (photo 38, east wall, clear of elevator lobby)
            MeshHelper.CreateBox("Cartelera_Informativa_1", hall.transform,
                new Vector3(3.35f, fy + 1.60f, zStart + 3.60f),
                new Vector3(0.06f, 1.20f, 0.70f), _mats.CorkBoard);
            MeshHelper.CreateBox("Cartelera_Informativa_2", hall.transform,
                new Vector3(3.35f, fy + 1.60f, zStart + 4.40f),
                new Vector3(0.06f, 1.20f, 0.70f), _mats.CorkBoard);

            // 8. Ceiling Strip Fluorescent Lights with Atmosphere
            GameObject lightsGroup = MeshHelper.CreateGroup("Luminarias_Cenitales", hall.transform);
            float[] lightZs = new float[] { zStart + 2.50f, zStart + 6.00f, zStart + 9.50f, zStart + 12.50f };
            for (int i = 0; i < lightZs.Length; i++)
            {
                float lz = lightZs[i];
                MeshHelper.CreateBox($"Tubo_Fluorescente_{i}", lightsGroup.transform,
                    new Vector3(0.40f, fy + _clearHeight - 0.06f, lz),
                    new Vector3(1.60f, 0.08f, 0.20f), _mats.FluorescentGlow);

                var lightObj = new GameObject($"Luz_Cenital_{i}");
                lightObj.transform.SetParent(lightsGroup.transform);
                lightObj.transform.position = new Vector3(0.40f, fy + _clearHeight - 0.20f, lz);
                var l = lightObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 6.0f;
                l.intensity = 1.2f;
                l.color = new Color(0.82f, 0.88f, 0.95f);
                l.shadows = LightShadows.None;
            }
        }

        public void BuildStudentBench(Transform parent, Vector3 pos, float rotY)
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

        public void BuildWaterFountain(Transform parent, Vector3 pos, float rotY)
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

        public void BuildFireCabinet(Transform parent, Vector3 pos, float rotY)
        {
            GameObject cabinet = MeshHelper.CreateGroup("FireCabinet", parent, pos);
            cabinet.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            MeshHelper.CreateBox("RedHousing", cabinet.transform,
                new Vector3(0f, 1.25f, 0f), new Vector3(0.12f, 0.95f, 0.75f), _mats.FireCabinet, false);
        }

        public void BuildStairsAndOfficePB(Transform parent, float fy, float minX, float maxX, float minZ, float maxZ)
        {
            GameObject group = MeshHelper.CreateGroup("StairsAndOfficePB", parent);

            float widthX = maxX - minX;
            float lengthZ = maxZ - minZ;
            float midZ = (minZ + maxZ) * 0.5f;
            float landingDepth = 1.45f;
            float runLength = widthX - landingDepth;
            float midY = fy + BuildingSpec.FloorHeight * 0.5f;
            float officeH = _clearHeight; // 3.88m flush to Floor 1 slab/soffit

            // The structural monolithic staircase (concrete ramps, granite steps, columns, railings)
            // is generated continuously for all floors by CirculationBuilder.BuildStaircases.
            // This zone (PB_02_Escaleras_Y_Oficina) constructs the specialized Ground Floor
            // Administrative Support Office hermetically enclosed underneath Flight 2 and MidLanding (Photo 41).

            float z0 = midZ + 0.04f;
            float z1 = maxZ;
            float officeLenZ = z1 - z0;
            float officeMidZ = (z0 + z1) * 0.5f;
            float landingClearH = midY - 0.14f; // 1.80m flush under MidLanding concrete soffit

            GameObject office = MeshHelper.CreateGroup("Oficina_Apoyo_PB", group.transform);

            // 1. FRONT WOODEN FACADE (X = maxX facing +X towards central hallway, Photo 41)
            GameObject facade = MeshHelper.CreateGroup("Fachada_Madera_Oficina", office.transform);

            float doorW1 = 0.85f;
            float doorW2 = 0.80f;
            float doorH = 2.15f;
            float d1Z = z0 + 0.65f;
            float d2Z = z1 - 0.60f;

            // Continuous top wooden header spanning the full office facade up to Floor 1 soffit (3.88m)
            MeshHelper.CreateBox("Cabecero_Madera_Superior", facade.transform,
                new Vector3(maxX, doorH + (officeH - doorH) * 0.5f, officeMidZ),
                new Vector3(0.12f, officeH - doorH, officeLenZ), _mats.DarkWoodDoor);

            // Vertical wooden piers framing the openings
            float p1Start = z0;
            float p1End = d1Z - doorW1 * 0.5f;
            if (p1End > p1Start + 0.02f)
            {
                MeshHelper.CreateBox("Pilar_Madera_Frontal", facade.transform,
                    new Vector3(maxX, doorH * 0.5f, (p1Start + p1End) * 0.5f),
                    new Vector3(0.12f, doorH, p1End - p1Start), _mats.DarkWoodDoor);
            }

            float p2Start = d1Z + doorW1 * 0.5f;
            float p2End = d2Z - doorW2 * 0.5f;
            if (p2End > p2Start + 0.02f)
            {
                MeshHelper.CreateBox("Pilar_Madera_Central", facade.transform,
                    new Vector3(maxX, doorH * 0.5f, (p2Start + p2End) * 0.5f),
                    new Vector3(0.12f, doorH, p2End - p2Start), _mats.DarkWoodDoor);
            }

            float p3Start = d2Z + doorW2 * 0.5f;
            float p3End = z1;
            if (p3End > p3Start + 0.02f)
            {
                MeshHelper.CreateBox("Pilar_Madera_Posterior", facade.transform,
                    new Vector3(maxX, doorH * 0.5f, (p3Start + p3End) * 0.5f),
                    new Vector3(0.12f, doorH, p3End - p3Start), _mats.DarkWoodDoor);
            }

            // Door Frame Reveals (Rebajes de marco de carpintería)
            MeshHelper.CreateBox("Marco_D1_Dintel", facade.transform,
                new Vector3(maxX + 0.02f, doorH - 0.03f, d1Z),
                new Vector3(0.14f, 0.06f, doorW1 + 0.08f), _mats.WoodBrown);
            MeshHelper.CreateBox("Marco_D2_Dintel", facade.transform,
                new Vector3(maxX + 0.02f, doorH - 0.03f, d2Z),
                new Vector3(0.14f, 0.06f, doorW2 + 0.08f), _mats.WoodBrown);

            // Interactive Swinging Doors with Handles
            GameObject d1Pivot = MeshHelper.CreateGroup("SideStairDoorPivot_1", facade.transform, new Vector3(maxX, 0f, d1Z - doorW1 * 0.5f));
            d1Pivot.AddComponent<DoorHingeAnchor>().openAngle = 80f;
            MeshHelper.CreateBox("SideStairDoor_1", d1Pivot.transform,
                new Vector3(0f, doorH * 0.5f, doorW1 * 0.5f),
                new Vector3(0.05f, doorH - 0.04f, doorW1 - 0.02f), _mats.WoodBrown);
            MeshHelper.CreateBox("Picaporte_D1", d1Pivot.transform,
                new Vector3(0.04f, 1.05f, doorW1 - 0.10f),
                new Vector3(0.05f, 0.12f, 0.04f), _mats.AluminumMetal, false);

            GameObject d2Pivot = MeshHelper.CreateGroup("SideStairDoorPivot_2", facade.transform, new Vector3(maxX, 0f, d2Z - doorW2 * 0.5f));
            d2Pivot.AddComponent<DoorHingeAnchor>().openAngle = 80f;
            MeshHelper.CreateBox("SideStairDoor_2", d2Pivot.transform,
                new Vector3(0f, doorH * 0.5f, doorW2 * 0.5f),
                new Vector3(0.05f, doorH - 0.04f, doorW2 - 0.02f), _mats.WoodBrown);
            MeshHelper.CreateBox("Picaporte_D2", d2Pivot.transform,
                new Vector3(0.04f, 1.05f, doorW2 - 0.10f),
                new Vector3(0.05f, 0.12f, 0.04f), _mats.AluminumMetal, false);

            // Institutional Door Signage
            MeshHelper.CreateTextSign("Letrero_Gabinete_PB", facade.transform,
                new Vector3(maxX + 0.07f, fy + 2.50f, d1Z),
                new Vector3(0f, 90f, 0f),
                "GABINETE DE APOYO PB\nATENCIÓN DOCENTE",
                _mats, new Color(0.12f, 0.18f, 0.32f), Color.white, 1.25f, 0.45f);

            // Blue Institutional Mailbox ("Buzón Azul") embutido en el marco (Photos 37 & 41)
            float buzonZ = (p2Start + p2End) * 0.5f;
            MeshHelper.CreateBox("Buzon_Azul_Institucional", facade.transform,
                new Vector3(maxX + 0.08f, fy + 1.25f, buzonZ),
                new Vector3(0.14f, 0.42f, 0.32f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("Ranura_Buzon", facade.transform,
                new Vector3(maxX + 0.155f, fy + 1.35f, buzonZ),
                new Vector3(0.02f, 0.04f, 0.22f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("Rotulo_Buzon", facade.transform,
                new Vector3(maxX + 0.155f, fy + 1.18f, buzonZ),
                new Vector3(0.02f, 0.08f, 0.20f), _mats.CeramicWhite, false);

            // 2. HERMETIC ENCLOSURE WALLS (Sealed tightly against stair soffit and landing underside)
            GameObject walls = MeshHelper.CreateGroup("Cerramientos_Hermeticos", office.transform);

            // Left wall under MidLanding
            MeshHelper.CreateBox("UnderStairOffice_LeftWall", walls.transform,
                new Vector3(minX, landingClearH * 0.5f, officeMidZ),
                new Vector3(0.14f, landingClearH, officeLenZ), _mats.WarmWall);

            // Divider wall under MidLanding resting slab
            MeshHelper.CreateBox("UnderStairOffice_MidLandWall", walls.transform,
                new Vector3(minX + landingDepth * 0.5f, landingClearH * 0.5f, midZ),
                new Vector3(landingDepth, landingClearH, 0.12f), _mats.WarmWall);

            // Rear wall under MidLanding resting slab
            MeshHelper.CreateBox("UnderStairOffice_RearLandWall", walls.transform,
                new Vector3(minX + landingDepth * 0.5f, landingClearH * 0.5f, maxZ),
                new Vector3(landingDepth, landingClearH, 0.14f), _mats.WarmWall);

            // Sloped walls matching Flight 2 soffit exactly (8 slices for airtight seal)
            const int slopeSlices = 8;
            float sliceW = runLength / slopeSlices;
            for (int s = 0; s < slopeSlices; s++)
            {
                float t0 = (float)s / slopeSlices;
                float sx = (minX + landingDepth) + (s + 0.5f) * sliceW;
                float sh = Mathf.Lerp(landingClearH, officeH - 0.04f, t0);

                MeshHelper.CreateBox($"UnderStairOffice_MidSlope_{s}", walls.transform,
                    new Vector3(sx, sh * 0.5f, midZ),
                    new Vector3(sliceW + 0.02f, sh, 0.12f), _mats.WarmWall);

                MeshHelper.CreateBox($"UnderStairOffice_RearSlope_{s}", walls.transform,
                    new Vector3(sx, sh * 0.5f, maxZ),
                    new Vector3(sliceW + 0.02f, sh, 0.14f), _mats.WarmWall);
            }

            // 3. ADMINISTRATIVE WORKSTATION FURNISHINGS (Photos 41 & 47)
            GameObject furniture = MeshHelper.CreateGroup("Mobiliario_Oficina", office.transform);

            // Workstation desk with drawers
            MeshHelper.CreateBox("Escritorio_Oficina", furniture.transform,
                new Vector3(-4.40f, fy + 0.38f, officeMidZ),
                new Vector3(1.60f, 0.76f, 0.85f), _mats.DeskWhite);

            // PC Station (Monitor, Keyboard, CPU tower)
            MeshHelper.CreateBox("Monitor_PC", furniture.transform,
                new Vector3(-4.40f, fy + 0.88f, officeMidZ + 0.18f),
                new Vector3(0.55f, 0.36f, 0.08f), _mats.MonitorScreen, false);
            MeshHelper.CreateBox("Teclado_PC", furniture.transform,
                new Vector3(-4.40f, fy + 0.78f, officeMidZ - 0.12f),
                new Vector3(0.46f, 0.03f, 0.16f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("Torre_CPU", furniture.transform,
                new Vector3(-3.80f, fy + 0.22f, officeMidZ),
                new Vector3(0.20f, 0.44f, 0.45f), _mats.DarkMetal, false);

            // Ergonomic office swivel chair
            MeshHelper.CreateBox("Silla_Oficina", furniture.transform,
                new Vector3(-4.40f, fy + 0.48f, officeMidZ - 0.55f),
                new Vector3(0.52f, 0.95f, 0.52f), _mats.DarkMetal, false);

            // 4-drawer metal filing cabinet
            MeshHelper.CreateBox("Archivador_Metalico", furniture.transform,
                new Vector3(-3.10f, fy + 0.65f, z0 + 0.50f),
                new Vector3(0.50f, 1.30f, 0.60f), _mats.DarkMetal);

            // Metal bookshelf with binders for student records
            MeshHelper.CreateBox("Estanteria_Archivos", furniture.transform,
                new Vector3(-5.70f, fy + 0.85f, maxZ - 0.22f),
                new Vector3(1.30f, 1.70f, 0.35f), _mats.DarkMetal);
            MeshHelper.CreateBox("Biblioratos_Estanteria", furniture.transform,
                new Vector3(-5.70f, fy + 1.15f, maxZ - 0.22f),
                new Vector3(1.10f, 0.32f, 0.28f), _mats.RoyalBlue, false);

            // Wall first-aid emergency cabinet
            MeshHelper.CreateBox("Botiquin_Emergencia", furniture.transform,
                new Vector3(minX + 0.08f, fy + 1.45f, officeMidZ),
                new Vector3(0.10f, 0.48f, 0.38f), _mats.CeramicWhite, false);

            // 4. FLUORESCENT LIGHTING
            GameObject lights = MeshHelper.CreateGroup("Luminarias_Oficina_PB", office.transform);
            MeshHelper.CreateBox("Tubo_Fluorescente_Oficina", lights.transform,
                new Vector3(-4.40f, fy + 2.30f, officeMidZ),
                new Vector3(1.40f, 0.08f, 0.20f), _mats.FluorescentGlow);

            var lightObj = new GameObject("Luz_Oficina_PB");
            lightObj.transform.SetParent(lights.transform);
            lightObj.transform.position = new Vector3(-4.40f, fy + 2.15f, officeMidZ);
            var l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 5.5f;
            l.intensity = 1.0f;
            l.color = new Color(0.88f, 0.92f, 0.98f);
            l.shadows = LightShadows.None;
        }

        public void BuildElevatorLobbyPB(Transform parent, float fy, float minX, float maxX, float minZ, float maxZ)
        {
            GameObject group = MeshHelper.CreateGroup("ElevatorLobbyPB", parent);

            // 1. Waiting Bench along east wall
            BuildStudentBench(group.transform, new Vector3(maxX - 0.65f, fy, (minZ + maxZ) * 0.5f), -90f);

            // 2. Stainless Steel Water Fountain
            BuildWaterFountain(group.transform, new Vector3(maxX - 0.45f, fy, minZ + 0.90f), -90f);

            // 3. Red Fire Hose Cabinet
            BuildFireCabinet(group.transform, new Vector3(maxX - 0.15f, fy, maxZ - 0.80f), -90f);

            // 4. Building Floor Directory Sign
            MeshHelper.CreateTextSign("Directorio_Pisos_Edificio", group.transform,
                new Vector3(minX + 0.08f, fy + 1.65f, (minZ + maxZ) * 0.5f),
                new Vector3(0f, 90f, 0f),
                "FICCT - MÓDULO 236\nPB: BIBLIOTECA / CAJA\nP1..P3: AULAS 11..36\nP4: LABORATORIOS",
                _mats, new Color(0.10f, 0.25f, 0.50f), Color.white, 2.2f, 0.60f);

            // 5. Fluorescent Lighting
            GameObject lights = MeshHelper.CreateGroup("Luminarias_Zona03", group.transform);
            float[] lightZs = { minZ + 1.5f, minZ + 4.0f };
            for (int i = 0; i < lightZs.Length; i++)
            {
                float lz = lightZs[i];
                MeshHelper.CreateBox($"Tubo_Fluorescente_{i}", lights.transform,
                    new Vector3((minX + maxX) * 0.5f, fy + _clearHeight - 0.06f, lz),
                    new Vector3(1.60f, 0.08f, 0.20f), _mats.FluorescentGlow);

                var lightObj = new GameObject($"Luz_Zona03_{i}");
                lightObj.transform.SetParent(lights.transform);
                lightObj.transform.position = new Vector3((minX + maxX) * 0.5f, fy + _clearHeight - 0.20f, lz);
                var l = lightObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 6.0f;
                l.intensity = 1.1f;
                l.color = new Color(0.85f, 0.90f, 0.96f);
                l.shadows = LightShadows.None;
            }
        }
    }
}
