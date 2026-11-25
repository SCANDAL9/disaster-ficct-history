using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Coordinates the surrounding UAGRM campus site around Módulo 236:
    /// ground planes, covered arched walkway, outdoor study area, parking lot,
    /// and delegation to CampusPropsBuilder, CampusFoliageBuilder, and SurroundingBuildingsBuilder.
    /// </summary>
    public sealed class CampusSiteBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly VehicleModelBuilder _vehicleBuilder;
        private readonly CampusPropsBuilder _propsBuilder;
        private readonly CampusFoliageBuilder _foliageBuilder;
        private readonly SurroundingBuildingsBuilder _buildingsBuilder;

        public CampusSiteBuilder(MaterialLibrary mats)
        {
            _mats = mats;
            _vehicleBuilder = new VehicleModelBuilder(mats);
            _propsBuilder = new CampusPropsBuilder(mats);
            _foliageBuilder = new CampusFoliageBuilder(mats);
            _buildingsBuilder = new SurroundingBuildingsBuilder(mats, _vehicleBuilder);
        }

        public GameObject Build(Transform parent)
        {
            GameObject site = MeshHelper.CreateGroup("CampusSite", parent);

            BuildGroundPlanes(site.transform);
            BuildCoveredWalkway(site.transform);
            BuildOutdoorStudyArea(site.transform);
            _buildingsBuilder.BuildAdjacentOldBuilding(site.transform);
            _buildingsBuilder.BuildRearPlazaAndSportsCourt(site.transform);
            _buildingsBuilder.BuildOppositeBuilding225(site.transform);
            BuildParkingAndVehicles(site.transform);
            BuildLandscapingAndTrees(site.transform);

            return site;
        }

        private void BuildGroundPlanes(Transform parent)
        {
            GameObject ground = MeshHelper.CreateGroup("GroundPlanes", parent);

            MeshHelper.CreateBox("CampusBaseGround", ground.transform,
                new Vector3(0f, -0.48f, 20f), new Vector3(120f, 0.20f, 110f), _mats.GrassGreen);
            MeshHelper.CreateBox("MainBrickPlaza", ground.transform,
                new Vector3(-20.0f, -0.34f, 25.0f), new Vector3(22.0f, 0.14f, 68.0f), _mats.RedBrickPlaza);
            MeshHelper.CreateBox("FrontCheckeredApron", ground.transform,
                new Vector3(0f, -0.34f, -7.5f), new Vector3(48.0f, 0.14f, 9.0f), _mats.TileFloor);

            MeshHelper.CreateBox("PlazaWestCurb", ground.transform,
                new Vector3(-31.0f, -0.28f, 25.0f), new Vector3(0.35f, 0.18f, 68.0f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("PlazaNorthCurb", ground.transform,
                new Vector3(-20.0f, -0.28f, 59.0f), new Vector3(22.0f, 0.18f, 0.35f), _mats.LightGreyConcrete);

            MeshHelper.CreateBox("StreetDrainDitch", ground.transform,
                new Vector3(0f, -0.42f, -12.4f), new Vector3(76.0f, 0.14f, 0.90f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("FrontYellowCurb", ground.transform,
                new Vector3(0f, -0.26f, -12.9f), new Vector3(68.0f, 0.22f, 0.35f), _mats.YellowCurb);

            MeshHelper.CreateBox("FrontCampusRoad", ground.transform,
                new Vector3(0f, -0.40f, -18.0f), new Vector3(96.0f, 0.12f, 9.5f), _mats.AsphaltRoad);

            Vector3[] manholePos =
            {
                new Vector3(-16.0f, -0.265f, 2.0f),
                new Vector3(-8.5f, -0.265f, -5.5f),
                new Vector3(-18.5f, -0.265f, 30.0f)
            };
            for (int i = 0; i < manholePos.Length; i++)
            {
                MeshHelper.CreateBox($"Manhole_{i}", ground.transform,
                    manholePos[i], new Vector3(0.85f, 0.02f, 0.85f), _mats.LightGreyConcrete);
            }

            MeshHelper.CreateBox("StormGrate_Rear", ground.transform,
                new Vector3(-11.5f, -0.265f, 22.0f), new Vector3(0.60f, 0.02f, 0.60f), _mats.MetalGrate);
            MeshHelper.CreateBox("StormGrate_Front", ground.transform,
                new Vector3(-11.5f, -0.265f, 6.0f), new Vector3(0.60f, 0.02f, 0.60f), _mats.MetalGrate);
        }

        private void BuildCoveredWalkway(Transform parent)
        {
            GameObject walkway = MeshHelper.CreateGroup("ArchedWalkwayCanopy", parent);
            float centerX = -22.0f;
            float startZ = -7.0f;
            float endZ = 47.0f;
            float width = 3.0f;
            float postRadius = 0.045f;
            float postHeight = 2.40f;

            for (float z = startZ; z <= endZ; z += 4.5f)
            {
                float leftX = centerX - width * 0.5f;
                float rightX = centerX + width * 0.5f;

                MeshHelper.CreateBox($"Plinth_L_{z:0}", walkway.transform,
                    new Vector3(leftX, -0.06f, z), new Vector3(0.32f, 0.42f, 0.32f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox($"Plinth_R_{z:0}", walkway.transform,
                    new Vector3(rightX, -0.06f, z), new Vector3(0.32f, 0.42f, 0.32f), _mats.LightGreyConcrete);

                MeshHelper.CreateCylinder($"Post_L_{z:0}", walkway.transform,
                    new Vector3(leftX, 1.30f, z), new Vector3(postRadius * 2f, postHeight * 0.5f, postRadius * 2f), _mats.AluminumMetal);
                MeshHelper.CreateCylinder($"Post_R_{z:0}", walkway.transform,
                    new Vector3(rightX, 1.30f, z), new Vector3(postRadius * 2f, postHeight * 0.5f, postRadius * 2f), _mats.AluminumMetal);

                MeshHelper.CreateBox($"TieBeam_{z:0}", walkway.transform,
                    new Vector3(centerX, postHeight + 0.05f, z), new Vector3(width, 0.06f, 0.06f), _mats.WroughtIron);
                MeshHelper.CreateBox($"TrussApex_{z:0}", walkway.transform,
                    new Vector3(centerX, postHeight + 0.38f, z), new Vector3(0.06f, 0.32f, 0.06f), _mats.WroughtIron);
            }

            float len = endZ - startZ + 1.2f;
            float midZ = (startZ + endZ) * 0.5f;
            float segW = width * 0.22f;

            MeshHelper.CreateBox("Roof_Apex", walkway.transform,
                new Vector3(centerX, postHeight + 0.42f, midZ), new Vector3(segW, 0.04f, len), _mats.CampusBlueRoof);
            MeshHelper.CreateSlopedPanel("Roof_MidL", walkway.transform,
                new Vector3(centerX - segW * 0.95f, postHeight + 0.34f, midZ),
                new Vector3(segW, 0.04f, len), new Vector3(0f, 0f, 12f), _mats.CampusBlueRoof);
            MeshHelper.CreateSlopedPanel("Roof_MidR", walkway.transform,
                new Vector3(centerX + segW * 0.95f, postHeight + 0.34f, midZ),
                new Vector3(segW, 0.04f, len), new Vector3(0f, 0f, -12f), _mats.CampusBlueRoof);
            MeshHelper.CreateSlopedPanel("Roof_EavesL", walkway.transform,
                new Vector3(centerX - segW * 1.88f, postHeight + 0.16f, midZ),
                new Vector3(segW * 1.1f, 0.04f, len), new Vector3(0f, 0f, 25f), _mats.CampusBlueRoof);
            MeshHelper.CreateSlopedPanel("Roof_EavesR", walkway.transform,
                new Vector3(centerX + segW * 1.88f, postHeight + 0.16f, midZ),
                new Vector3(segW * 1.1f, 0.04f, len), new Vector3(0f, 0f, -25f), _mats.CampusBlueRoof);

            for (float z = startZ + 5.0f; z <= endZ - 5.0f; z += 9.0f)
            {
                _propsBuilder.BuildWroughtIronBench(walkway.transform, new Vector3(centerX + 0.95f, -0.27f, z), -90f);
            }

            _propsBuilder.BuildSpeedSign(walkway.transform, new Vector3(centerX + 1.65f, -0.27f, -4.5f));
            _propsBuilder.BuildRecyclingStation(walkway.transform, new Vector3(centerX + 1.85f, -0.27f, -2.5f));
        }

        private void BuildOutdoorStudyArea(Transform parent)
        {
            GameObject study = MeshHelper.CreateGroup("StudyArea", parent);

            Vector3[] tablePositions =
            {
                new Vector3(-14.5f, -0.27f, 14.0f),
                new Vector3(-14.5f, -0.27f, 22.0f),
                new Vector3(-17.5f, -0.27f, 30.0f),
                new Vector3(-14.0f, -0.27f, 38.0f)
            };
            for (int i = 0; i < tablePositions.Length; i++)
            {
                _propsBuilder.BuildHeavyConcreteStudyTable(study.transform, tablePositions[i]);
            }

            Vector3[] palmPositions =
            {
                new Vector3(-13.0f, -0.27f, 18.0f),
                new Vector3(-16.0f, -0.27f, 25.5f),
                new Vector3(-12.5f, -0.27f, 34.0f)
            };
            for (int p = 0; p < palmPositions.Length; p++)
            {
                _foliageBuilder.BuildRaisedPalmPlanter(study.transform, palmPositions[p], 8.5f + (p % 2) * 1.0f);
            }
        }

        private void BuildParkingAndVehicles(Transform parent)
        {
            GameObject park = MeshHelper.CreateGroup("ParkingLotEast", parent);

            MeshHelper.CreateBox("ParkingBrickPavers", park.transform,
                new Vector3(18.5f, -0.34f, 25.0f), new Vector3(14.0f, 0.14f, 52.0f), _mats.RedBrickPlaza);
            MeshHelper.CreateBox("HandicapBlueBay", park.transform,
                new Vector3(14.0f, -0.26f, 6.2f), new Vector3(3.6f, 0.02f, 5.0f), _mats.HandicapBlue);

            GameObject icon = MeshHelper.CreateGroup("WheelchairIcon", park.transform, new Vector3(14.0f, -0.245f, 6.2f));
            MeshHelper.CreateBox("Head", icon.transform, new Vector3(0f, 0f, 0.65f), new Vector3(0.28f, 0.01f, 0.28f), _mats.WhiteConcrete, false);
            MeshHelper.CreateBox("Spine", icon.transform, new Vector3(0f, 0f, 0.20f), new Vector3(0.12f, 0.01f, 0.70f), _mats.WhiteConcrete, false);
            MeshHelper.CreateBox("Seat", icon.transform, new Vector3(0f, 0f, -0.15f), new Vector3(0.50f, 0.01f, 0.12f), _mats.WhiteConcrete, false);
            MeshHelper.CreateBox("Wheel", icon.transform, new Vector3(0f, 0f, -0.25f), new Vector3(0.65f, 0.01f, 0.60f), _mats.WhiteConcrete, false);

            MeshHelper.CreateBox("WheelStopYellow", park.transform,
                new Vector3(12.8f, -0.19f, 4.4f), new Vector3(0.22f, 0.14f, 2.2f), _mats.YellowCurb);

            _vehicleBuilder.BuildDetailedCar(park.transform, new Vector3(17.5f, -0.27f, 10.0f), 90f, 2, true);
            _vehicleBuilder.BuildDetailedCar(park.transform, new Vector3(17.5f, -0.27f, 15.0f), 90f, 1, true);

            int[] carColors = { 0, 4, 3, 0 };
            bool[] isSuv = { false, true, false, true };
            float[] carZ = { 20.0f, 25.0f, 30.0f, 35.0f };
            for (int c = 0; c < carZ.Length; c++)
            {
                _vehicleBuilder.BuildDetailedCar(park.transform, new Vector3(17.5f, -0.27f, carZ[c]), 90f, carColors[c], isSuv[c]);
                MeshHelper.CreateBox($"WheelStop_{c}", park.transform,
                    new Vector3(14.8f, -0.20f, carZ[c]), new Vector3(0.20f, 0.14f, 1.8f), _mats.YellowCurb);
            }

            _vehicleBuilder.BuildDetailedMotorcycle(park.transform, new Vector3(13.8f, -0.27f, 1.5f), 35f);
        }

        private void BuildLandscapingAndTrees(Transform parent)
        {
            GameObject flora = MeshHelper.CreateGroup("TreesAndShade", parent);

            _foliageBuilder.BuildCampusShadeTree(flora.transform, new Vector3(-8.5f, -0.3f, -13.5f), 5.5f, 2.2f);
            _foliageBuilder.BuildCampusShadeTree(flora.transform, new Vector3(-19.5f, -0.3f, -5.5f), 5.2f, 2.1f);
            _foliageBuilder.BuildCampusShadeTree(flora.transform, new Vector3(12.5f, -0.3f, -13.5f), 4.8f, 1.8f);
            _foliageBuilder.BuildCampusShadeTree(flora.transform, new Vector3(22.0f, -0.3f, 15.0f), 5.0f, 2.0f);

            _propsBuilder.BuildStreetLamp(flora.transform, new Vector3(6.2f, -0.3f, -11.0f));
            _propsBuilder.BuildStreetLamp(flora.transform, new Vector3(-14.5f, -0.3f, -11.0f));
            _propsBuilder.BuildStreetLamp(flora.transform, new Vector3(-24.5f, -0.3f, 15.0f));
            _propsBuilder.BuildStreetLamp(flora.transform, new Vector3(-24.5f, -0.3f, 35.0f));
        }
    }
}
