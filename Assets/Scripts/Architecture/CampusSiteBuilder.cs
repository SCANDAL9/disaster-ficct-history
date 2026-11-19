using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Constructs the surrounding UAGRM campus site around Módulo 236:
    /// - Plaza on the -X side with interlocking red-brick pavers, blue-roofed covered walkway, benches, and organic trees.
    /// - Parking lot ("parqueo") on the +X side with parked cars, blue-roofed walkway, yellow street curb, and campus road.
    /// - Front sidewalk, grass islands, yucca/palm cluster, and campus shade trees positioned faithfully to the photos.
    /// </summary>
    public sealed class CampusSiteBuilder
    {
        private readonly MaterialLibrary _mats;

        public CampusSiteBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public GameObject Build(Transform parent)
        {
            GameObject site = MeshHelper.CreateGroup("CampusSite", parent);

            BuildGroundPlanes(site.transform);
            BuildPlazaAndCoveredWalkway(site.transform);
            BuildParkingAndRoad(site.transform);
            BuildLandscapingAndLights(site.transform);

            return site;
        }

        private void BuildGroundPlanes(Transform parent)
        {
            GameObject ground = MeshHelper.CreateGroup("GroundPlanes", parent);

            MeshHelper.CreateBox("CampusGrassBase", ground.transform,
                new Vector3(0f, -0.45f, 22f), new Vector3(95f, 0.20f, 95f), _mats.GrassGreen);

            MeshHelper.CreateBox("RedBrickPlaza", ground.transform,
                new Vector3(-18.5f, -0.34f, 25.0f), new Vector3(17.5f, 0.14f, 62.0f), _mats.RedBrickPlaza);

            MeshHelper.CreateBox("FrontApron", ground.transform,
                new Vector3(0f, -0.34f, -6.5f), new Vector3(26.0f, 0.14f, 12.0f), _mats.TileFloor);

            MeshHelper.CreateBox("FrontRoad", ground.transform,
                new Vector3(0f, -0.40f, -15.5f), new Vector3(72.0f, 0.12f, 7.5f), _mats.AsphaltRoad);

            MeshHelper.CreateBox("FrontYellowCurb", ground.transform,
                new Vector3(0f, -0.28f, -11.8f), new Vector3(44.0f, 0.18f, 0.35f), _mats.YellowCurb);
        }

        private void BuildPlazaAndCoveredWalkway(Transform parent)
        {
            GameObject plaza = MeshHelper.CreateGroup("PlazaSide", parent);

            // Iconic blue-roofed covered pedestrian walkway along the red-brick plaza (photo 9)
            BuildBlueRoofWalkway(plaza.transform, -17.5f, -2.0f, 50.0f);

            for (float z = 4f; z <= 44f; z += 7.5f)
                BuildBench(plaza.transform, new Vector3(-16.1f, -0.27f, z), 90f);

            // Outdoor student study tables with attached benches under trees (photo 13.24.21)
            BuildOutdoorStudyTable(plaza.transform, new Vector3(-13.5f, -0.27f, 12.0f));
            BuildOutdoorStudyTable(plaza.transform, new Vector3(-13.5f, -0.27f, 22.0f));
            BuildOutdoorStudyTable(plaza.transform, new Vector3(-13.5f, -0.27f, 32.0f));

            // Adjacent fenced campus futsal court edge visible in aerial photo 7
            MeshHelper.CreateBox("FutsalCourtFloor", plaza.transform,
                new Vector3(-33.5f, -0.32f, 24.0f), new Vector3(12.0f, 0.12f, 26.0f), _mats.AsphaltRoad);
            for (float z = 11.5f; z <= 36.5f; z += 5.0f)
            {
                MeshHelper.CreateCylinder($"CourtFencePost_{z:0}", plaza.transform,
                    new Vector3(-27.5f, 2.0f, z), new Vector3(0.08f, 2.3f, 0.08f), _mats.AluminumMetal);
            }
        }

        private void BuildOutdoorStudyTable(Transform parent, Vector3 pos)
        {
            GameObject tbl = MeshHelper.CreateGroup("StudyTableGroup", parent, pos);
            MeshHelper.CreateBox("TableTop", tbl.transform,
                new Vector3(0f, 0.74f, 0f), new Vector3(1.80f, 0.10f, 1.00f), _mats.WoodBrown);
            MeshHelper.CreateBox("TableBase", tbl.transform,
                new Vector3(0f, 0.35f, 0f), new Vector3(1.40f, 0.70f, 0.60f), _mats.WhiteConcrete);
            MeshHelper.CreateBox("BenchL", tbl.transform,
                new Vector3(0f, 0.44f, -0.85f), new Vector3(1.80f, 0.08f, 0.38f), _mats.WoodBrown);
            MeshHelper.CreateBox("BenchR", tbl.transform,
                new Vector3(0f, 0.44f, 0.85f), new Vector3(1.80f, 0.08f, 0.38f), _mats.WoodBrown);
        }

        private void BuildParkingAndRoad(Transform parent)
        {
            GameObject park = MeshHelper.CreateGroup("ParkingSide", parent);

            MeshHelper.CreateBox("ParkingLotSurface", park.transform,
                new Vector3(18.2f, -0.34f, 25.0f), new Vector3(12.5f, 0.14f, 44.0f), _mats.DirtParking);

            // Blue handicap parking bay with yellow wheel stop (photo 13.24.20)
            MeshHelper.CreateBox("HandicapBay", park.transform,
                new Vector3(13.2f, -0.26f, 6.0f), new Vector3(3.2f, 0.02f, 4.8f), _mats.HandicapBlue);
            MeshHelper.CreateBox("WheelStopYellow", park.transform,
                new Vector3(12.5f, -0.20f, 4.0f), new Vector3(0.20f, 0.14f, 1.8f), _mats.YellowCurb);

            BuildBlueRoofWalkway(park.transform, 25.6f, 2.0f, 48.0f);

            MeshHelper.CreateBox("SideStreet", park.transform,
                new Vector3(31.5f, -0.40f, 24.0f), new Vector3(8.5f, 0.12f, 70.0f), _mats.AsphaltRoad);
            MeshHelper.CreateBox("SideYellowCurb", park.transform,
                new Vector3(27.2f, -0.28f, 24.0f), new Vector3(0.32f, 0.18f, 62.0f), _mats.YellowCurb);

            int carIdx = 0;
            for (float z = 8.0f; z <= 42.0f; z += 3.4f)
            {
                if (carIdx % 4 == 2) { carIdx++; continue; }
                BuildParkedCar(park.transform, new Vector3(16.8f, -0.27f, z), 90f, carIdx);
                carIdx++;
            }

            BuildParkedCar(park.transform, new Vector3(28.8f, -0.33f, 14.0f), 0f, 2);
            BuildParkedCar(park.transform, new Vector3(28.8f, -0.33f, 22.0f), 0f, 0);
            BuildParkedCar(park.transform, new Vector3(28.8f, -0.33f, 31.0f), 0f, 3);
        }

        private void BuildBlueRoofWalkway(Transform parent, float centerX, float startZ, float endZ)
        {
            GameObject walk = MeshHelper.CreateGroup("BlueRoofWalkway", parent);
            float len = endZ - startZ;
            float midZ = (startZ + endZ) * 0.5f;
            float width = 3.2f;

            MeshHelper.CreateBox("WalkwayPad", walk.transform,
                new Vector3(centerX, -0.29f, midZ), new Vector3(width, 0.10f, len), _mats.RedBrickPlaza);

            for (float z = startZ + 1.0f; z <= endZ - 1.0f; z += 5.0f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float px = centerX + s * (width * 0.45f);
                    MeshHelper.CreateBox($"Plinth_{z:0}_{s}", walk.transform,
                        new Vector3(px, -0.02f, z), new Vector3(0.36f, 0.52f, 0.36f), _mats.RoyalBlue);
                    MeshHelper.CreateCylinder($"Post_{z:0}_{s}", walk.transform,
                        new Vector3(px, 1.35f, z), new Vector3(0.08f, 1.25f, 0.08f), _mats.AluminumMetal);
                }
            }

            float slopeAngle = 14f;
            float halfSpan = width * 0.56f;
            MeshHelper.CreateSlopedPanel("BlueRoof_L", walk.transform,
                new Vector3(centerX - halfSpan * 0.48f, 2.75f, midZ),
                new Vector3(halfSpan, 0.08f, len), new Vector3(0f, 0f, slopeAngle), _mats.CampusBlueRoof);
            MeshHelper.CreateSlopedPanel("BlueRoof_R", walk.transform,
                new Vector3(centerX + halfSpan * 0.48f, 2.75f, midZ),
                new Vector3(halfSpan, 0.08f, len), new Vector3(0f, 0f, -slopeAngle), _mats.CampusBlueRoof);
        }

        private void BuildBench(Transform parent, Vector3 pos, float rotY)
        {
            GameObject bench = MeshHelper.CreateGroup("CampusBench", parent, pos);
            bench.transform.localEulerAngles = new Vector3(0f, rotY, 0f);
            MeshHelper.CreateBox("Seat", bench.transform, new Vector3(0f, 0.44f, 0f), new Vector3(1.65f, 0.06f, 0.46f), _mats.WoodBrown);
            MeshHelper.CreateBox("Back", bench.transform, new Vector3(0f, 0.78f, -0.20f), new Vector3(1.65f, 0.36f, 0.06f), _mats.WoodBrown);
            MeshHelper.CreateBox("LegL", bench.transform, new Vector3(-0.68f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.44f), _mats.DarkMetal);
            MeshHelper.CreateBox("LegR", bench.transform, new Vector3(0.68f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.44f), _mats.DarkMetal);
        }

        private void BuildParkedCar(Transform parent, Vector3 pos, float rotY, int colorIndex)
        {
            GameObject car = MeshHelper.CreateGroup($"ParkedCar_{colorIndex}", parent, pos);
            car.transform.localEulerAngles = new Vector3(0f, rotY, 0f);
            Material paint = _mats.GetCarPaint(colorIndex);

            MeshHelper.CreateBox("Chassis", car.transform, new Vector3(0f, 0.48f, 0f), new Vector3(1.78f, 0.62f, 4.10f), paint);
            MeshHelper.CreateBox("Cabin", car.transform, new Vector3(0f, 1.02f, -0.15f), new Vector3(1.52f, 0.56f, 2.15f), paint);
            MeshHelper.CreateBox("Windshield", car.transform, new Vector3(0f, 1.02f, -0.15f), new Vector3(1.54f, 0.44f, 1.90f), _mats.ClearGlass, false);

            Vector3[] wheelOffsets =
            {
                new Vector3(-0.86f, 0.28f, 1.25f),
                new Vector3(0.86f, 0.28f, 1.25f),
                new Vector3(-0.86f, 0.28f, -1.25f),
                new Vector3(0.86f, 0.28f, -1.25f)
            };
            for (int w = 0; w < wheelOffsets.Length; w++)
            {
                GameObject wheel = MeshHelper.CreateCylinder($"Wheel_{w}", car.transform, wheelOffsets[w],
                    new Vector3(0.56f, 0.12f, 0.56f), _mats.CharcoalGray, false);
                wheel.transform.localEulerAngles = new Vector3(0f, 0f, 90f);
            }
        }

        private void BuildLandscapingAndLights(Transform parent)
        {
            GameObject flora = MeshHelper.CreateGroup("TreesAndStreetlamps", parent);

            // Front-left spiky yucca/palm cluster (photo 0)
            BuildYuccaCluster(flora.transform, new Vector3(-13.8f, -0.3f, -6.2f));

            // Organic multi-canopy campus trees positioned beside the front/sides (not blocking "236" or portico)
            BuildOrganicTree(flora.transform, new Vector3(11.4f, -0.3f, -7.8f), 4.0f, 1.45f);
            BuildOrganicTree(flora.transform, new Vector3(13.6f, -0.3f, -2.5f), 4.2f, 1.55f);
            BuildOrganicTree(flora.transform, new Vector3(-13.8f, -0.3f, 14.0f), 4.8f, 1.80f);
            BuildOrganicTree(flora.transform, new Vector3(-14.2f, -0.3f, 34.0f), 4.5f, 1.70f);

            BuildStreetLamp(flora.transform, new Vector3(6.2f, -0.3f, -10.5f));
            BuildStreetLamp(flora.transform, new Vector3(-12.5f, -0.3f, -10.5f));
            BuildStreetLamp(flora.transform, new Vector3(13.0f, -0.3f, 2.0f));
        }

        private void BuildYuccaCluster(Transform parent, Vector3 basePos)
        {
            GameObject yucca = MeshHelper.CreateGroup("YuccaCluster", parent, basePos);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f * Mathf.Deg2Rad;
                Vector3 stemBase = new Vector3(Mathf.Cos(angle) * 1.1f, 0f, Mathf.Sin(angle) * 1.1f);
                float h = 2.0f + (i % 2) * 0.5f;

                MeshHelper.CreateCylinder($"Stem_{i}", yucca.transform,
                    stemBase + new Vector3(0f, h * 0.5f, 0f),
                    new Vector3(0.22f, h * 0.5f, 0.22f), _mats.TreeTrunk);

                for (int f = 0; f < 6; f++)
                {
                    float fa = f * 60f * Mathf.Deg2Rad;
                    GameObject frond = MeshHelper.CreateBox($"Frond_{i}_{f}", yucca.transform,
                        stemBase + new Vector3(Mathf.Cos(fa) * 0.45f, h + 0.25f, Mathf.Sin(fa) * 0.45f),
                        new Vector3(0.18f, 0.10f, 1.25f), f % 2 == 0 ? _mats.FoliageGreen : _mats.FoliageDark, false);
                    frond.transform.localEulerAngles = new Vector3(-28f, f * 60f, 0f);
                }
            }
        }

        private void BuildOrganicTree(Transform parent, Vector3 basePos, float height, float crownRadius)
        {
            GameObject tree = MeshHelper.CreateGroup("Tree", parent, basePos);
            float trunkH = height * 0.55f;
            MeshHelper.CreateCylinder("Trunk", tree.transform,
                new Vector3(0f, trunkH * 0.5f, 0f), new Vector3(0.26f, trunkH * 0.5f, 0.26f), _mats.TreeTrunk);

            // Multi-cluster asymmetric foliage canopy (avoids single giant sphere look)
            Vector3[] puffOffsets =
            {
                new Vector3(0f, trunkH + crownRadius * 0.65f, 0f),
                new Vector3(crownRadius * 0.55f, trunkH + crownRadius * 0.40f, crownRadius * 0.25f),
                new Vector3(-crownRadius * 0.52f, trunkH + crownRadius * 0.45f, -crownRadius * 0.20f),
                new Vector3(0.15f, trunkH + crownRadius * 0.35f, crownRadius * 0.55f),
                new Vector3(-0.20f, trunkH + crownRadius * 0.38f, -crownRadius * 0.52f),
                new Vector3(0f, trunkH + crownRadius * 1.05f, 0f)
            };
            float[] scales = { 1.15f, 0.85f, 0.88f, 0.82f, 0.80f, 0.78f };

            for (int i = 0; i < puffOffsets.Length; i++)
            {
                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = $"Canopy_{i}";
                puff.transform.SetParent(tree.transform, false);
                puff.transform.localPosition = puffOffsets[i];
                float s = crownRadius * scales[i];
                puff.transform.localScale = new Vector3(s * 1.45f, s * 1.05f, s * 1.45f);
                puff.GetComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? _mats.FoliageGreen : _mats.FoliageDark;
            }
        }

        private void BuildStreetLamp(Transform parent, Vector3 basePos)
        {
            GameObject lamp = MeshHelper.CreateGroup("StreetLamp", parent, basePos);
            MeshHelper.CreateCylinder("Pole", lamp.transform, new Vector3(0f, 3.4f, 0f),
                new Vector3(0.12f, 3.4f, 0.12f), _mats.AluminumMetal);
            MeshHelper.CreateBox("Fixture", lamp.transform, new Vector3(0f, 6.85f, 0.35f),
                new Vector3(0.32f, 0.14f, 0.75f), _mats.CharcoalGray, false);
        }
    }
}
