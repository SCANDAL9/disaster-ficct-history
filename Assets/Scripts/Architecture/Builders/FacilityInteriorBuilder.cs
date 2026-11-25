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

            BuildBathroomWing(parent, $"Bathroom_Left_F{floor}", fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, z0, z1, true, floor == 4 ? "BANO" : "DAMAS");

            if (floor <= 3)
            {
                BuildBathroomWing(parent, $"Bathroom_Right_F{floor}", fy, BuildingSpec.CorridorHalfWidth, wallLimitX, z0, z1, false, "VARONES");
            }
            else
            {
                roomBuilder.BuildServerRoomWing(parent, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, z0, z1);
            }
        }

        public void BuildBathroomWing(Transform parent, string name, float fy, float minX, float maxX, float z0, float z1, bool leftSide, string label)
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
            pivot.AddComponent<DoorHingeAnchor>().openAngle = (dir < 0 ? -85f : 85f);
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
                new Vector3(0.04f, 0.95f, counterLen), _mats.Mirror, false);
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

            InteriorLightingHelper.AddCeilingLight(bath.transform, new Vector3(sinkX, fy + _clearHeight - 0.03f, sinkZ), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(bath.transform, new Vector3((minX + maxX) * 0.5f, fy + _clearHeight - 0.03f, (z0 + z1) * 0.5f), _mats.FluorescentGlow, false);
        }

        public void BuildStudentServiceCounter(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject srv = MeshHelper.CreateGroup("StudentServiceCounter", parent);
            float wallX = minX; // 1.70f (corridor wall)
            float clearH = _clearHeight;

            float openZ0 = zStart + 2.6f;
            float openZ1 = zStart + 6.6f;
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
            BuildStudentBench(srv.transform, new Vector3(0.75f, fy, zStart + 3.1f), 90f);
            BuildStudentBench(srv.transform, new Vector3(0.75f, fy, zStart + 6.1f), 90f);

            // Inside office desk & PCs
            MeshHelper.CreateBox("InsideDesk1", srv.transform,
                new Vector3(3.2f, fy + 0.38f, zStart + 3.6f), new Vector3(1.4f, 0.75f, 0.8f), _mats.DeskWhite);
            MeshHelper.CreateBox("InsideDesk2", srv.transform,
                new Vector3(3.2f, fy + 0.38f, zStart + 5.6f), new Vector3(1.4f, 0.75f, 0.8f), _mats.DeskWhite);
            MeshHelper.CreateBox("InsideMon1", srv.transform,
                new Vector3(2.8f, fy + 0.98f, zStart + 3.6f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);
            MeshHelper.CreateBox("InsideMon2", srv.transform,
                new Vector3(2.8f, fy + 0.98f, zStart + 5.6f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);

            InteriorLightingHelper.AddCeilingLight(srv.transform, new Vector3(3.2f, fy + clearH - 0.03f, zStart + 4.6f), _mats.FluorescentGlow, true);
        }

        public void BuildSnackKiosk(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject kiosk = MeshHelper.CreateGroup("SnackKioskPB", parent);
            float wallX = minX; // 1.70f (corridor wall)
            float clearH = _clearHeight;

            float openZ0 = zStart + 1.9f;
            float openZ1 = zStart + 6.9f;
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
                new Vector3(3.4f, fy + 1.05f, zStart + 2.9f),
                new Vector3(0.70f, 2.10f, 0.90f), _mats.DrinkCooler, false);

            // Multi-tiered snack display shelves (photo 63)
            MeshHelper.CreateBox("SnackShelfRack", kiosk.transform,
                new Vector3(3.4f, fy + 0.90f, zStart + 5.4f),
                new Vector3(0.50f, 1.80f, 1.40f), _mats.DarkMetal, false);
            for (int s = 0; s < 4; s++)
            {
                MeshHelper.CreateBox($"SnackTier_{s}", kiosk.transform,
                    new Vector3(3.2f, fy + 0.40f + s * 0.38f, zStart + 5.4f),
                    new Vector3(0.40f, 0.18f, 1.30f), _mats.GetSignMaterial($"SNACK_{s}", Color.yellow, Color.red), false);
            }

            MeshHelper.CreateTextSign("KioskSign", kiosk.transform,
                new Vector3(wallX - 0.11f, fy + 2.85f, openMidZ), new Vector3(0f, 90f, 0f),
                "SNACK FICCT", _mats, new Color(0.85f, 0.15f, 0.15f), Color.white, 2.4f, 0.35f);

            InteriorLightingHelper.AddCeilingLight(kiosk.transform, new Vector3(3.2f, fy + clearH - 0.03f, zStart + 4.4f), _mats.FluorescentGlow, true);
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
