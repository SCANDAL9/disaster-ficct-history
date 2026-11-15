using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Constructs the surrounding UAGRM campus site around Módulo 236:
    /// - Plaza on the -X side with red-brick pavers, blue-roofed covered walkway, benches, trees, and futsal court edge.
    /// - Parking lot ("parqueo") on the +X side with parked cars, blue-roofed walkway, yellow street curb, and campus road.
    /// - Front sidewalk, grass islands, yucca cluster, and shade trees matching the reference photos.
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

            // Grass base outside the building
            MeshHelper.CreateBox("CampusGrassBase", ground.transform,
                new Vector3(0f, -0.45f, 22f), new Vector3(95f, 0.20f, 95f), _mats.GrassGreen);

            // Plaza red brick pavers on the left (-X) side (photo 9)
            MeshHelper.CreateBox("RedBrickPlaza", ground.transform,
                new Vector3(-19.5f, -0.34f, 25.0f), new Vector3(19.0f, 0.14f, 62.0f), _mats.RedBrickPlaza);

            // Front concrete plaza apron & curb (photo 0)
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

            // Iconic blue-roofed covered pedestrian walkway along the plaza (photo 9)
            BuildBlueRoofWalkway(plaza.transform, -21.5f, -2.0f, 50.0f, true);

            // Campus benches along the covered walkway
            for (float z = 4f; z <= 44f; z += 8.0f)
            {
                BuildBench(plaza.transform, new Vector3(-20.4f, -0.27f, z), 90f);
            }

            // Adjacent fenced campus futsal court edge visible in aerial photo 7
            MeshHelper.CreateBox("FutsalCourtFloor", plaza.transform,
                new Vector3(-34.0f, -0.32f, 24.0f), new Vector3(12.0f, 0.12f, 26.0f), _mats.AsphaltRoad);
            for (float z = 11.5f; z <= 36.5f; z += 5.0f)
            {
                MeshHelper.CreateCylinder($"CourtFencePost_{z:0}", plaza.transform,
                    new Vector3(-28.0f, 2.0f, z), new Vector3(0.08f, 2.3f, 0.08f), _mats.AluminumMetal);
            }
        }

        private void BuildParkingAndRoad(Transform parent)
        {
            GameObject park = MeshHelper.CreateGroup("ParkingSide", parent);

            // Grass strip right next to building, then dirt/compacted parking lot (photos 7 & 8)
            MeshHelper.CreateBox("ParkingLotSurface", park.transform,
                new Vector3(18.2f, -0.34f, 25.0f), new Vector3(12.5f, 0.14f, 44.0f), _mats.DirtParking);

            // Blue-roofed walkways beside the parking lot & road (photos 7 & 8)
            BuildBlueRoofWalkway(park.transform, 25.6f, 2.0f, 48.0f, false);

            // Campus side street + yellow curb
            MeshHelper.CreateBox("SideStreet", park.transform,
                new Vector3(31.5f, -0.40f, 24.0f), new Vector3(8.5f, 0.12f, 70.0f), _mats.AsphaltRoad);
            MeshHelper.CreateBox("SideYellowCurb", park.transform,
                new Vector3(27.2f, -0.28f, 24.0f), new Vector3(0.32f, 0.18f, 62.0f), _mats.YellowCurb);

            // Parked stylized cars in the exterior parking lot (photos 7 & 8)
            int carIdx = 0;
            for (float z = 8.0f; z <= 42.0f; z += 3.4f)
            {
                if (carIdx % 4 == 2) { carIdx++; continue; } // Leave a couple empty bays
                BuildParkedCar(park.transform, new Vector3(16.8f, -0.27f, z), 90f, carIdx);
                carIdx++;
            }

            // Road-side parked cars as seen in photo 7
            BuildParkedCar(park.transform, new Vector3(28.8f, -0.33f, 14.0f), 0f, 2);
            BuildParkedCar(park.transform, new Vector3(28.8f, -0.33f, 22.0f), 0f, 0);
            BuildParkedCar(park.transform, new Vector3(28.8f, -0.33f, 31.0f), 0f, 3);
        }

        private void BuildBlueRoofWalkway(Transform parent, float centerX, float startZ, float endZ, bool withBenches)
        {
            GameObject walk = MeshHelper.CreateGroup("BlueRoofWalkway", parent);
            float len = endZ - startZ;
            float midZ = (startZ + endZ) * 0.5f;
            float width = 3.2f;

            // Paver path under walkway
            MeshHelper.CreateBox("WalkwayPad", walk.transform,
                new Vector3(centerX, -0.29f, midZ), new Vector3(width, 0.10f, len), _mats.RedBrickPlaza);

            // Support posts with dark-blue concrete plinth bases (photo 9)
            for (float z = startZ + 1.0f; z <= endZ - 1.0f; z += 5.0f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float px = centerX + s * (width * 0.45f);
                    MeshHelper.CreateBox($"Plinth_{z:0}_{s}", walk.transform,
                        new Vector3(px, -0.02f, z), new Vector3(0.36f, 0.52f, 0.36f), _mats.RoyalBlue);
                    MeshHelper.CreateCylinder($"Post_{z:0}_{s}", walk.transform,
                        new Vector3(px, 1.35f, z), new Vector3(0.09f, 1.25f, 0.09f), _mats.AluminumMetal);
                }
            }

            // Gable corrugated blue roof panels
            float slopeAngle = 14f;
            float halfSpan = width * 0.56f;
            MeshHelper.CreateSlopedPanel("BlueRoof_L", walk.transform,
                new Vector3(centerX - halfSpan * 0.48f, 2.75f, midZ),
                new Vector3(halfSpan, 0.08f, len), new Vector3(0f, 0f, slopeAngle), _mats.CampusBlueRoof);
            MeshHelper.CreateSlopedPanel("BlueRoof_R", walk.transform,
                new Vector3(centerX + halfSpan * 0.48f, 2.75f, midZ),
                new Vector3(halfSpan, 0.08f, len), new Vector3(0f, 0f, -slopeAngle), _mats.CampusBlueRoof);

            _ = withBenches;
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

            // 4 wheels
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

            // Front-left yucca/palm cluster (photo 0)
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                Vector3 p = new Vector3(-13.8f + Mathf.Cos(angle) * 1.4f, -0.3f, -5.8f + Mathf.Sin(angle) * 1.4f);
                BuildTree(flora.transform, p, 3.2f, 1.35f);
            }

            // Large front-right campus shade trees (photos 0, 7, 8)
            BuildTree(flora.transform, new Vector3(6.8f, -0.3f, -4.5f), 5.6f, 3.2f);
            BuildTree(flora.transform, new Vector3(9.4f, -0.3f, -2.2f), 4.8f, 2.7f);
            BuildTree(flora.transform, new Vector3(-15.0f, -0.3f, 8.0f), 5.4f, 2.8f);
            BuildTree(flora.transform, new Vector3(-15.5f, -0.3f, 32.0f), 5.2f, 2.7f);

            // Campus streetlamp poles
            BuildStreetLamp(flora.transform, new Vector3(6.2f, -0.3f, -10.5f));
            BuildStreetLamp(flora.transform, new Vector3(-12.5f, -0.3f, -10.5f));
            BuildStreetLamp(flora.transform, new Vector3(13.0f, -0.3f, 2.0f));
        }

        private void BuildTree(Transform parent, Vector3 basePos, float height, float crownRadius)
        {
            GameObject tree = MeshHelper.CreateGroup("Tree", parent, basePos);
            float trunkH = height * 0.55f;
            MeshHelper.CreateCylinder("Trunk", tree.transform,
                new Vector3(0f, trunkH * 0.5f, 0f), new Vector3(0.32f, trunkH * 0.5f, 0.32f), _mats.TreeTrunk);

            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Crown";
            crown.transform.SetParent(tree.transform, false);
            crown.transform.localPosition = new Vector3(0f, trunkH + crownRadius * 0.55f, 0f);
            crown.transform.localScale = new Vector3(crownRadius * 2f, crownRadius * 1.55f, crownRadius * 2f);
            crown.GetComponent<MeshRenderer>().sharedMaterial = _mats.FoliageGreen;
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
