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

            // Wall-mounted ceramic urinals past the vanity along the same tiled wall (Men's left wing only, photo 22)
            if (isMens)
            {
                float urinalX = wallX + dir * 0.28f;
                for (int u = 0; u < 3; u++)
                {
                    float uz = sinkZ + counterLen * 0.5f + 0.48f + u * 0.68f;
                    MeshHelper.CreateBox($"UrinalBody_{u}", bath.transform,
                        new Vector3(urinalX, fy + 0.72f, uz), new Vector3(0.32f, 0.58f, 0.34f), _mats.CeramicWhite, true);
                    MeshHelper.CreateCylinder($"UrinalPipe_{u}", bath.transform,
                        new Vector3(urinalX, fy + 1.12f, uz), new Vector3(0.025f, 0.18f, 0.025f), _mats.AluminumMetal, false);
                }
            }

            // Raised white laminated toilet cubicles with aluminum frames along outer wall (photos 23, 26)
            float outerX = leftSide ? minX + 0.85f : maxX - 0.85f;
            float doorX = outerX - dir * 0.75f;
            for (int c = 0; c < 3; c++)
            {
                float cz = z0 + 2.25f + c * 1.45f;
                MeshHelper.CreateBox($"CubicleDiv_{c}", bath.transform,
                    new Vector3(outerX, fy + 1.12f, cz + 0.72f), new Vector3(1.50f, 1.90f, 0.04f), _mats.Whiteboard, true);
                MeshHelper.CreateBox($"CubiclePost_{c}", bath.transform,
                    new Vector3(doorX, fy + 1.05f, cz + 0.72f), new Vector3(0.06f, 2.10f, 0.06f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox($"CubicleDoor_{c}", bath.transform,
                    new Vector3(doorX, fy + 1.10f, cz + 0.06f), new Vector3(0.04f, 1.85f, 0.85f), _mats.Whiteboard, true);

                // Flush-valve white ceramic toilet bowl (photo 26)
                MeshHelper.CreateBox($"ToiletBowl_{c}", bath.transform,
                    new Vector3(outerX + dir * 0.42f, fy + 0.22f, cz), new Vector3(0.45f, 0.42f, 0.36f), _mats.CeramicWhite, true);
                MeshHelper.CreateCylinder($"ToiletFlushPipe_{c}", bath.transform,
                    new Vector3(outerX + dir * 0.68f, fy + 0.55f, cz), new Vector3(0.03f, 0.30f, 0.03f), _mats.AluminumMetal, false);
            }

            InteriorLightingHelper.AddCeilingLight(bath.transform, new Vector3(sinkX, fy + _clearHeight - 0.03f, sinkZ), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(bath.transform, new Vector3((minX + maxX) * 0.5f, fy + _clearHeight - 0.03f, (z0 + z1) * 0.5f), _mats.FluorescentGlow, false);
        }

        public void BuildStudentServiceCounter(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Transverse in front of the Library (Z = 14.5..19.0), facing -Z toward open lobby & elevators (photo 37)
            GameObject srv = MeshHelper.CreateGroup("StudentServiceCounter", parent);
            float frontZ = zStart;
            float clearH = _clearHeight;

            float winX0 = -1.6f;
            float winX1 = 3.2f;
            float winMidX = (winX0 + winX1) * 0.5f;
            float doorX = 5.8f;

            // Transverse front wall segments around service window & right-side wooden door
            MeshHelper.CreateBox("SrvWallLeft", srv.transform,
                new Vector3((minX + winX0) * 0.5f, fy + clearH * 0.5f, frontZ),
                new Vector3(winX0 - minX, clearH, BuildingSpec.WallThickness), _mats.WarmWall);
            MeshHelper.CreateBox("SrvWallMid", srv.transform,
                new Vector3((winX1 + (doorX - 0.55f)) * 0.5f, fy + clearH * 0.5f, frontZ),
                new Vector3((doorX - 0.55f) - winX1, clearH, BuildingSpec.WallThickness), _mats.WarmWall);
            MeshHelper.CreateBox("SrvWallRight", srv.transform,
                new Vector3(((doorX + 0.55f) + maxX) * 0.5f, fy + clearH * 0.5f, frontZ),
                new Vector3(maxX - (doorX + 0.55f), clearH, BuildingSpec.WallThickness), _mats.WarmWall);
            MeshHelper.CreateBox("SrvDoorHeader", srv.transform,
                new Vector3(doorX, fy + 2.85f, frontZ),
                new Vector3(1.10f, clearH - 2.25f, BuildingSpec.WallThickness), _mats.WarmWall);

            // Service window low/top wall, granite ledge, aluminum mullions & glass
            MeshHelper.CreateBox("SrvWallLow", srv.transform,
                new Vector3(winMidX, fy + 0.52f, frontZ),
                new Vector3(winX1 - winX0, 1.05f, BuildingSpec.WallThickness), _mats.WarmWall);
            MeshHelper.CreateBox("SrvWallTop", srv.transform,
                new Vector3(winMidX, fy + 2.85f, frontZ),
                new Vector3(winX1 - winX0, clearH - 2.45f, BuildingSpec.WallThickness), _mats.WarmWall);
            MeshHelper.CreateBox("CounterLedge", srv.transform,
                new Vector3(winMidX, fy + 1.05f, frontZ),
                new Vector3(winX1 - winX0 + 0.2f, 0.06f, 0.55f), _mats.WoodBrown);
            MeshHelper.CreateBox("GlassWindow", srv.transform,
                new Vector3(winMidX, fy + 1.75f, frontZ),
                new Vector3(winX1 - winX0, 1.35f, 0.06f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("PassSlot", srv.transform,
                new Vector3(winMidX, fy + 1.15f, frontZ),
                new Vector3(0.65f, 0.14f, 0.08f), _mats.AluminumMetal, false);

            // Right side wall separating Atención al Estudiante from right colonnade gallery
            MeshHelper.CreateBox("SrvRightWall", srv.transform,
                new Vector3(maxX, fy + clearH * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, clearH, zEnd - zStart), _mats.WarmWall);

            // Blue mailbox on white wall to the left of the service window (photo 41)
            MeshHelper.CreateBox("SrvBlueMailbox", srv.transform,
                new Vector3(winX0 - 0.85f, fy + 1.45f, frontZ - 0.11f),
                new Vector3(0.42f, 0.48f, 0.08f), _mats.RoyalBlue, false);

            // Corkboard & wooden door to the right of the window (exact match to photo 37)
            MeshHelper.CreateBox("SrvCorkBoard", srv.transform,
                new Vector3(4.25f, fy + 1.55f, frontZ - 0.11f),
                new Vector3(1.35f, 1.25f, 0.04f), _mats.CorkBoard, false);
            GameObject srvDoorPivot = MeshHelper.CreateGroup("SrvDoorPivot", srv.transform, new Vector3(doorX - 0.55f, fy, frontZ));
            srvDoorPivot.AddComponent<DoorHingeAnchor>().openAngle = -85f;
            MeshHelper.CreateBox("SrvDoor", srvDoorPivot.transform,
                new Vector3(0.55f, 1.12f, 0f), new Vector3(1.10f, 2.25f, 0.06f), _mats.DarkWoodDoor);

            // Queue management flat-screen TV mounted above window (photo 37)
            GameObject tv = MeshHelper.CreateBox("QueueTv", srv.transform,
                new Vector3(winMidX, fy + 2.75f, frontZ - 0.12f),
                new Vector3(1.30f, 0.75f, 0.06f), _mats.StudentTv, false);
            tv.transform.localEulerAngles = new Vector3(-12f, 0f, 0f);

            MeshHelper.CreateTextSign("ServiceSign", srv.transform,
                new Vector3(winMidX, fy + 3.22f, frontZ - 0.11f), new Vector3(0f, 0f, 0f),
                "ATENCION AL ESTUDIANTE", _mats, new Color(0.10f, 0.28f, 0.66f), Color.white, 2.4f, 0.35f);

            // Inside office desks & PCs
            float insideZ = (zStart + zEnd) * 0.5f;
            MeshHelper.CreateBox("InsideDesk1", srv.transform,
                new Vector3(-0.4f, fy + 0.38f, insideZ), new Vector3(1.6f, 0.75f, 0.8f), _mats.DeskWhite);
            MeshHelper.CreateBox("InsideDesk2", srv.transform,
                new Vector3(2.2f, fy + 0.38f, insideZ), new Vector3(1.6f, 0.75f, 0.8f), _mats.DeskWhite);
            MeshHelper.CreateBox("InsideMon1", srv.transform,
                new Vector3(-0.4f, fy + 0.98f, insideZ - 0.2f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);
            MeshHelper.CreateBox("InsideMon2", srv.transform,
                new Vector3(2.2f, fy + 0.98f, insideZ - 0.2f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);

            InteriorLightingHelper.AddCeilingLight(srv.transform, new Vector3(0.8f, fy + clearH - 0.03f, insideZ), _mats.FluorescentGlow, true);
        }

        public void BuildSnackKiosk(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Tienda / Snack FICCT behind Library (Z = 39.0..45.4, X = 1.80..7.45), enclosed on all sides with storefront facing +Z into rear mini-hallway (photo 63)
            GameObject kiosk = MeshHelper.CreateGroup("SnackKioskPB", parent);
            float rearZ = zEnd;
            float clearH = _clearHeight;
            float midX = (minX + maxX) * 0.5f;

            // Left wall separating from rear stairs (X = minX) & right wall along colonnade gallery (X = maxX)
            MeshHelper.CreateBox("KioskSideWall_L", kiosk.transform,
                new Vector3(minX, fy + clearH * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, clearH, zEnd - zStart), _mats.WarmWall);
            MeshHelper.CreateBox("KioskSideWall_R", kiosk.transform,
                new Vector3(maxX, fy + clearH * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, clearH, zEnd - zStart), _mats.WarmWall);

            // Glass storefront along rear mini-hallway (Z = 45.4, facing +Z, photo 63)
            float glassW = (maxX - minX) - 1.4f;
            float glassCenterX = minX + glassW * 0.5f;
            MeshHelper.CreateBox("KioskFrontLow", kiosk.transform,
                new Vector3(glassCenterX, fy + 0.50f, rearZ),
                new Vector3(glassW, 1.0f, 0.08f), _mats.Whiteboard);
            MeshHelper.CreateBox("KioskFrontWindow", kiosk.transform,
                new Vector3(glassCenterX, fy + 1.65f, rearZ),
                new Vector3(glassW, 1.30f, 0.06f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("KioskFrontMullion", kiosk.transform,
                new Vector3(glassCenterX, fy + 1.02f, rearZ),
                new Vector3(glassW, 0.06f, 0.10f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("KioskFrontTop", kiosk.transform,
                new Vector3(midX, fy + 2.85f, rearZ),
                new Vector3(maxX - minX, clearH - 2.30f, 0.12f), _mats.WarmWall);

            // Glass entrance door on the right side of storefront
            GameObject kioskDoor = MeshHelper.CreateGroup("KioskDoorPivot", kiosk.transform, new Vector3(maxX - 1.3f, fy, rearZ));
            kioskDoor.AddComponent<DoorHingeAnchor>().openAngle = 85f;
            MeshHelper.CreateBox("KioskGlassDoor", kioskDoor.transform,
                new Vector3(0.60f, 1.15f, 0f), new Vector3(1.20f, 2.30f, 0.06f), _mats.ClearGlass);

            // Glass refrigerated drink cooler & multi-tiered snack shelves inside (photo 63)
            MeshHelper.CreateBox("DrinkCooler", kiosk.transform,
                new Vector3(minX + 1.2f, fy + 1.05f, zStart + 2.2f),
                new Vector3(0.90f, 2.10f, 0.70f), _mats.DrinkCooler, false);

            MeshHelper.CreateBox("SnackShelfRack", kiosk.transform,
                new Vector3(midX + 0.5f, fy + 0.90f, zStart + 3.4f),
                new Vector3(1.40f, 1.80f, 0.50f), _mats.DarkMetal, false);
            for (int s = 0; s < 4; s++)
            {
                MeshHelper.CreateBox($"SnackTier_{s}", kiosk.transform,
                    new Vector3(midX + 0.5f, fy + 0.40f + s * 0.38f, zStart + 3.2f),
                    new Vector3(1.30f, 0.18f, 0.40f), _mats.GetSignMaterial($"SNACK_{s}", Color.yellow, Color.red), false);
            }

            MeshHelper.CreateTextSign("KioskSign", kiosk.transform,
                new Vector3(midX, fy + 2.85f, rearZ + 0.08f), new Vector3(0f, 180f, 0f),
                "SNACK FICCT", _mats, new Color(0.85f, 0.15f, 0.15f), Color.white, 2.4f, 0.35f);

            InteriorLightingHelper.AddCeilingLight(kiosk.transform, new Vector3(midX, fy + clearH - 0.03f, (zStart + zEnd) * 0.5f), _mats.FluorescentGlow, true);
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
    }
}
