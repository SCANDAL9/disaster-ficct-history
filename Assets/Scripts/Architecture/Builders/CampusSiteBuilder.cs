using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Coordinates the surrounding UAGRM campus site around Módulo 236:
    /// ground planes, covered walkway along east parking lot, open west outdoor study plaza,
    /// battery parking lot, and delegation to CampusPropsBuilder, CampusFoliageBuilder, and SurroundingBuildingsBuilder.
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

            // Campus general ground (lawn / terrain)
            MeshHelper.CreateBox("CampusBaseGround", ground.transform,
                new Vector3(0f, -0.50f, 20f), new Vector3(120f, 0.20f, 110f), _mats.GrassGreen);

            // West Study Plaza: Large open brick paved area (Photos 34, 36, 66, 67)
            MeshHelper.CreateBox("MainBrickPlaza", ground.transform,
                new Vector3(-20.0f, -0.34f, 28.0f), new Vector3(22.0f, 0.14f, 62.0f), _mats.RedBrickPlaza);

            // Dedicated Raised Turf Beds (Photos 66, 68, 71)
            // 1. West Garden Lawn (flanking west edge of study plaza)
            MeshHelper.CreateBox("WestGardenLawn", ground.transform,
                new Vector3(-37.0f, -0.34f, 28.0f), new Vector3(12.0f, 0.14f, 62.0f), _mats.GrassGreen);

            // 2. Rear Building Corridor Lawn Strip (Photo 68, between west facade and study plaza)
            MeshHelper.CreateBox("RearCorridorLawn", ground.transform,
                new Vector3(-10.25f, -0.33f, 28.0f), new Vector3(2.5f, 0.16f, 44.0f), _mats.GrassGreen);

            // 3. Front Entrance Green Lawns (flanking checkered apron)
            MeshHelper.CreateBox("FrontWestLawn", ground.transform,
                new Vector3(-16.0f, -0.34f, -9.5f), new Vector3(16.0f, 0.14f, 5.0f), _mats.GrassGreen);
            MeshHelper.CreateBox("FrontEastLawn", ground.transform,
                new Vector3(16.0f, -0.34f, -9.5f), new Vector3(16.0f, 0.14f, 5.0f), _mats.GrassGreen);

            // 4. East Covered Walkway Green Belt
            MeshHelper.CreateBox("EastWalkwayLawn", ground.transform,
                new Vector3(22.0f, -0.34f, 20.0f), new Vector3(2.5f, 0.14f, 52.0f), _mats.GrassGreen);

            // Front entrance checkered apron (Photos 02, 58)
            MeshHelper.CreateBox("FrontCheckeredApron", ground.transform,
                new Vector3(0f, -0.34f, -7.5f), new Vector3(48.0f, 0.14f, 9.0f), _mats.TileFloor);

            // West & North concrete curbs enclosing the study plaza
            MeshHelper.CreateBox("PlazaWestCurb", ground.transform,
                new Vector3(-31.0f, -0.28f, 25.0f), new Vector3(0.35f, 0.18f, 68.0f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("PlazaNorthCurb", ground.transform,
                new Vector3(-20.0f, -0.28f, 59.0f), new Vector3(22.0f, 0.18f, 0.35f), _mats.LightGreyConcrete);

            // Front drainage ditch and yellow safety curb (Photos 58, 64)
            MeshHelper.CreateBox("StreetDrainDitch", ground.transform,
                new Vector3(0f, -0.42f, -12.4f), new Vector3(76.0f, 0.14f, 0.90f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("FrontYellowCurb", ground.transform,
                new Vector3(0f, -0.26f, -12.9f), new Vector3(68.0f, 0.22f, 0.35f), _mats.YellowCurb);

            // Front Campus Road (Photos 55, 58)
            MeshHelper.CreateBox("FrontCampusRoad", ground.transform,
                new Vector3(0f, -0.40f, -18.0f), new Vector3(96.0f, 0.12f, 9.5f), _mats.AsphaltRoad);

            // East Campus Road (runs north-south past the walkway canopy, Photos 53, 54)
            MeshHelper.CreateBox("EastCampusRoad", ground.transform,
                new Vector3(27.0f, -0.40f, 22.0f), new Vector3(10.0f, 0.12f, 74.0f), _mats.AsphaltRoad);
            MeshHelper.CreateBox("EastRoadCurb", ground.transform,
                new Vector3(21.9f, -0.26f, 22.0f), new Vector3(0.25f, 0.22f, 74.0f), _mats.LightGreyConcrete);

            // Gallery transition concrete curb along PB_06 right arcade
            MeshHelper.CreateBox("GalleryEastCurb", ground.transform,
                new Vector3(10.2f, -0.26f, 28.0f), new Vector3(0.25f, 0.22f, 52.0f), _mats.LightGreyConcrete);

            // Concrete manholes in the plaza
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

        /// <summary>
        /// Builds the real covered walkway ("Tinglado Peatonal") along the East parking lot boundary.
        /// Corresponds to real campus photographs 53, 54, 64:
        /// Gabled corrugated zinc roof, circular tubular steel posts on concrete plinths,
        /// transverse steel trusses, purlins, wood/iron benches, speed limit sign, and recycling bins.
        /// </summary>
        private void BuildCoveredWalkway(Transform parent)
        {
            GameObject walkway = MeshHelper.CreateGroup("EastWalkwayCanopy", parent);
            float centerX = 20.2f;
            float startZ = -5.0f;
            float endZ = 46.0f;
            float width = 3.0f;
            float postRadius = 0.045f;
            float postHeight = 2.45f;

            // Structural bays
            for (float z = startZ; z <= endZ; z += 4.25f)
            {
                float leftX = centerX - width * 0.5f;
                float rightX = centerX + width * 0.5f;

                // Concrete plinths at post bases
                MeshHelper.CreateBox($"Plinth_L_{z:0}", walkway.transform,
                    new Vector3(leftX, -0.06f, z), new Vector3(0.32f, 0.42f, 0.32f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox($"Plinth_R_{z:0}", walkway.transform,
                    new Vector3(rightX, -0.06f, z), new Vector3(0.32f, 0.42f, 0.32f), _mats.LightGreyConcrete);

                // Round tubular steel columns
                MeshHelper.CreateCylinder($"Post_L_{z:0}", walkway.transform,
                    new Vector3(leftX, 1.30f, z), new Vector3(postRadius * 2f, postHeight * 0.5f, postRadius * 2f), _mats.AluminumMetal);
                MeshHelper.CreateCylinder($"Post_R_{z:0}", walkway.transform,
                    new Vector3(rightX, 1.30f, z), new Vector3(postRadius * 2f, postHeight * 0.5f, postRadius * 2f), _mats.AluminumMetal);

                // Transverse tie beam
                MeshHelper.CreateBox($"TieBeam_{z:0}", walkway.transform,
                    new Vector3(centerX, postHeight + 0.05f, z), new Vector3(width, 0.06f, 0.06f), _mats.DarkMetal);

                // Center vertical truss strut
                MeshHelper.CreateBox($"TrussStrut_{z:0}", walkway.transform,
                    new Vector3(centerX, postHeight + 0.28f, z), new Vector3(0.05f, 0.40f, 0.05f), _mats.DarkMetal);

                // Diagonal truss rafters
                MeshHelper.CreateSlopedPanel($"Rafter_L_{z:0}", walkway.transform,
                    new Vector3(centerX - width * 0.25f, postHeight + 0.26f, z),
                    new Vector3(width * 0.52f, 0.05f, 0.05f), new Vector3(0f, 0f, 15f), _mats.DarkMetal);
                MeshHelper.CreateSlopedPanel($"Rafter_R_{z:0}", walkway.transform,
                    new Vector3(centerX + width * 0.25f, postHeight + 0.26f, z),
                    new Vector3(width * 0.52f, 0.05f, 0.05f), new Vector3(0f, 0f, -15f), _mats.DarkMetal);
            }

            float len = endZ - startZ + 1.2f;
            float midZ = (startZ + endZ) * 0.5f;
            float slopeWidth = (width * 0.5f) + 0.20f; // overhang

            // Longitudinal roof purlins (correas)
            MeshHelper.CreateBox("Purlin_Apex", walkway.transform,
                new Vector3(centerX, postHeight + 0.48f, midZ), new Vector3(0.06f, 0.06f, len), _mats.DarkMetal);
            MeshHelper.CreateBox("Purlin_Eaves_L", walkway.transform,
                new Vector3(centerX - width * 0.5f, postHeight + 0.10f, midZ), new Vector3(0.06f, 0.06f, len), _mats.DarkMetal);
            MeshHelper.CreateBox("Purlin_Eaves_R", walkway.transform,
                new Vector3(centerX + width * 0.5f, postHeight + 0.10f, midZ), new Vector3(0.06f, 0.06f, len), _mats.DarkMetal);

            // Gabled Galvanized Corrugated Metal Roof (Fotos 53, 54, 64)
            MeshHelper.CreateSlopedPanel("Roof_Slope_West", walkway.transform,
                new Vector3(centerX - slopeWidth * 0.48f, postHeight + 0.32f, midZ),
                new Vector3(slopeWidth, 0.04f, len), new Vector3(0f, 0f, 15f), _mats.CorrugatedRoof);

            MeshHelper.CreateSlopedPanel("Roof_Slope_East", walkway.transform,
                new Vector3(centerX + slopeWidth * 0.48f, postHeight + 0.32f, midZ),
                new Vector3(slopeWidth, 0.04f, len), new Vector3(0f, 0f, -15f), _mats.CorrugatedRoof);

            MeshHelper.CreateBox("Roof_RidgeCap", walkway.transform,
                new Vector3(centerX, postHeight + 0.52f, midZ), new Vector3(0.32f, 0.03f, len), _mats.CorrugatedRoof);

            // Walkway Benches along the path
            for (float z = startZ + 6.0f; z <= endZ - 6.0f; z += 12.0f)
            {
                _propsBuilder.BuildWroughtIronBench(walkway.transform, new Vector3(centerX + 0.95f, -0.27f, z), -90f);
            }

            // Campus signs and recycling station along the walkway
            _propsBuilder.BuildSpeedSign(walkway.transform, new Vector3(centerX + 1.70f, -0.27f, -3.5f));
            _propsBuilder.BuildRecyclingStation(walkway.transform, new Vector3(centerX + 1.80f, -0.27f, 1.0f));
        }

        /// <summary>
        /// West Outdoor Study Plaza: Open air brick courtyard with 6 monolithic terracotta concrete tables,
        /// raised palm planters, shade trees, and lamps (Photos 34, 36, 66, 67).
        /// </summary>
        private void BuildOutdoorStudyArea(Transform parent)
        {
            GameObject study = MeshHelper.CreateGroup("StudyArea", parent);

            // 6 Heavy monolithic concrete study tables with terracotta tops and benches (Photos 66, 67)
            Vector3[] tablePositions =
            {
                new Vector3(-15.5f, -0.27f, 11.0f),
                new Vector3(-22.0f, -0.27f, 16.0f),
                new Vector3(-15.0f, -0.27f, 23.5f),
                new Vector3(-22.5f, -0.27f, 29.0f),
                new Vector3(-15.5f, -0.27f, 36.5f),
                new Vector3(-22.0f, -0.27f, 43.0f)
            };
            for (int i = 0; i < tablePositions.Length; i++)
            {
                _propsBuilder.BuildHeavyConcreteStudyTable(study.transform, tablePositions[i]);
            }

            // Tall Royal Palm trees in raised square concrete planters (Photos 34, 36, 66)
            Vector3[] palmPositions =
            {
                new Vector3(-18.5f, -0.27f, 10.0f),
                new Vector3(-18.5f, -0.27f, 20.0f),
                new Vector3(-18.5f, -0.27f, 32.5f),
                new Vector3(-18.5f, -0.27f, 44.0f)
            };
            for (int p = 0; p < palmPositions.Length; p++)
            {
                _foliageBuilder.BuildRaisedPalmPlanter(study.transform, palmPositions[p], 9.5f + (p % 2) * 1.0f);
            }

            // Low rectangular perimeter concrete seat walls with terracotta caps (Photo 66)
            MeshHelper.CreateBox("LowSeatWall_1", study.transform,
                new Vector3(-26.0f, -0.10f, 18.0f), new Vector3(0.50f, 0.40f, 3.50f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("LowSeatCap_1", study.transform,
                new Vector3(-26.0f, 0.12f, 18.0f), new Vector3(0.60f, 0.05f, 3.60f), _mats.StudyTableTerracotta);

            MeshHelper.CreateBox("LowSeatWall_2", study.transform,
                new Vector3(-26.0f, -0.10f, 32.0f), new Vector3(0.50f, 0.40f, 3.50f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("LowSeatCap_2", study.transform,
                new Vector3(-26.0f, 0.12f, 32.0f), new Vector3(0.60f, 0.05f, 3.60f), _mats.StudyTableTerracotta);

            // Tropical ornamental garden bushes along the west perimeter
            _foliageBuilder.BuildGardenBush(study.transform, new Vector3(-26.0f, -0.27f, 14.5f), 0.75f, 0.85f, 1); // Variegated Croton
            _foliageBuilder.BuildGardenBush(study.transform, new Vector3(-26.0f, -0.27f, 21.5f), 0.80f, 0.90f, 2); // Flowering Ixora
            _foliageBuilder.BuildGardenBush(study.transform, new Vector3(-26.0f, -0.27f, 28.5f), 0.75f, 0.85f, 1); // Variegated Croton
            _foliageBuilder.BuildGardenBush(study.transform, new Vector3(-26.0f, -0.27f, 35.5f), 0.80f, 0.90f, 2); // Flowering Ixora
        }

        /// <summary>
        /// East Parking Lot: Vehicles parked in battery ("en batería") facing West towards the gallery columns (PB_06),
        /// with yellow wheel stops, demarcation lines, blue handicap stall, and motorcycle parking.
        /// Corresponds to real campus photographs 53, 54, 58, 64, 65, 71.
        /// </summary>
        private void BuildParkingAndVehicles(Transform parent)
        {
            GameObject park = MeshHelper.CreateGroup("ParkingLotEast", parent);

            // Brick paving under parking bays and access aisle
            MeshHelper.CreateBox("ParkingBrickPavers", park.transform,
                new Vector3(15.5f, -0.34f, 23.0f), new Vector3(11.0f, 0.14f, 66.0f), _mats.RedBrickPlaza);

            // Motorcycle Parking Zone at south end of parking lot (Photo 64)
            MeshHelper.CreateBox("MotoBayLine_S", park.transform,
                new Vector3(13.5f, -0.26f, 1.5f), new Vector3(4.8f, 0.015f, 0.12f), _mats.YellowCurb);
            MeshHelper.CreateBox("MotoBayLine_N", park.transform,
                new Vector3(13.5f, -0.26f, 6.0f), new Vector3(4.8f, 0.015f, 0.12f), _mats.YellowCurb);

            _vehicleBuilder.BuildDetailedMotorcycle(park.transform, new Vector3(13.0f, -0.27f, 3.2f), -75f);
            _vehicleBuilder.BuildDetailedMotorcycle(park.transform, new Vector3(14.5f, -0.27f, 4.2f), -85f);

            // Handicap Accessible Blue Bay (Photo 64)
            MeshHelper.CreateBox("HandicapBlueBay", park.transform,
                new Vector3(13.5f, -0.26f, 8.8f), new Vector3(4.8f, 0.02f, 4.2f), _mats.HandicapBlue);

            GameObject icon = MeshHelper.CreateGroup("WheelchairIcon", park.transform, new Vector3(13.5f, -0.245f, 8.8f));
            MeshHelper.CreateBox("Head", icon.transform, new Vector3(0f, 0f, 0.65f), new Vector3(0.28f, 0.01f, 0.28f), _mats.WhiteConcrete, false);
            MeshHelper.CreateBox("Spine", icon.transform, new Vector3(0f, 0f, 0.20f), new Vector3(0.12f, 0.01f, 0.70f), _mats.WhiteConcrete, false);
            MeshHelper.CreateBox("Seat", icon.transform, new Vector3(0f, 0f, -0.15f), new Vector3(0.50f, 0.01f, 0.12f), _mats.WhiteConcrete, false);
            MeshHelper.CreateBox("Wheel", icon.transform, new Vector3(0f, 0f, -0.25f), new Vector3(0.65f, 0.01f, 0.60f), _mats.WhiteConcrete, false);

            MeshHelper.CreateBox("WheelStopYellow_Handicap", park.transform,
                new Vector3(11.2f, -0.19f, 8.8f), new Vector3(0.18f, 0.14f, 2.0f), _mats.YellowCurb);

            // Battery parking stalls with cars facing West (-90f), yellow wheel stops, and stall demarcation lines
            float[] stallZ = { 13.5f, 17.5f, 21.5f, 25.5f, 29.8f, 34.0f, 38.5f, 43.0f };
            int[] carColors = { 0, 1, 2, 4, 3, 0, 1 }; // 0: White, 1: Silver, 2: Red, 3: Navy Blue, 4: Charcoal
            bool[] isSuv = { false, true, false, true, false, false, true };

            // Demarcation yellow stripes between stalls
            float[] lineZ = { 11.2f, 15.5f, 19.5f, 23.5f, 27.6f, 31.9f, 36.2f, 40.8f, 45.4f };
            for (int l = 0; l < lineZ.Length; l++)
            {
                MeshHelper.CreateBox($"StallLine_{l}", park.transform,
                    new Vector3(13.5f, -0.26f, lineZ[l]), new Vector3(4.8f, 0.015f, 0.12f), _mats.YellowCurb);
            }

            // Parked fleet in battery: facing West (-90 degrees) towards PB_06 gallery columns
            for (int s = 0; s < stallZ.Length; s++)
            {
                float z = stallZ[s];

                // Yellow wheel stop in front of each stall
                MeshHelper.CreateBox($"WheelStop_{s}", park.transform,
                    new Vector3(11.2f, -0.19f, z), new Vector3(0.18f, 0.14f, 1.80f), _mats.YellowCurb);

                // Park vehicles in stalls
                if (s < carColors.Length)
                {
                    _vehicleBuilder.BuildDetailedCar(park.transform,
                        new Vector3(13.6f, -0.27f, z), -90f, carColors[s], isSuv[s]);
                }
            }
        }

        private void BuildLandscapingAndTrees(Transform parent)
        {
            GameObject flora = MeshHelper.CreateGroup("TreesAndShade", parent);

            // Botanical Santa Cruz Shade Trees (Photos 55, 66, 67, 71)
            Vector3[] shadeTreePositions =
            {
                new Vector3(-8.5f, -0.3f, -13.5f),
                new Vector3(-19.5f, -0.3f, -5.5f),
                new Vector3(12.5f, -0.3f, -13.5f),
                new Vector3(23.5f, -0.3f, -2.0f),
                new Vector3(23.5f, -0.3f, 18.0f),
                new Vector3(23.5f, -0.3f, 38.0f),
                // West Garden mature campus shade trees framing the study plaza
                new Vector3(-36.0f, -0.3f, 14.0f),
                new Vector3(-37.0f, -0.3f, 30.0f),
                new Vector3(-35.5f, -0.3f, 46.0f)
            };
            float[] treeHeights = { 5.8f, 5.4f, 5.0f, 5.5f, 5.6f, 5.2f, 6.4f, 6.8f, 6.2f };
            float[] crownRadii = { 2.4f, 2.2f, 2.0f, 2.2f, 2.3f, 2.1f, 2.8f, 3.2f, 2.7f };

            for (int t = 0; t < shadeTreePositions.Length; t++)
            {
                _foliageBuilder.BuildCampusShadeTree(flora.transform, shadeTreePositions[t], treeHeights[t], crownRadii[t]);
                // Grass tuft cluster around tree buttress roots
                for (int g = 0; g < 6; g++)
                {
                    float angle = (g * 60f + 15f) * Mathf.Deg2Rad;
                    Vector3 tuftPos = shadeTreePositions[t] + new Vector3(Mathf.Cos(angle) * 1.15f, 0.02f, Mathf.Sin(angle) * 1.15f);
                    _foliageBuilder.BuildGrassTuft(flora.transform, tuftPos, 1.1f);
                }
            }

            // --- 3D LAWN GRASS FIELDS (Photos 68, 71) ---
            // 1. West Garden Lawn (dense 3D grass tufts with natural variation & wildflowers)
            _foliageBuilder.BuildGrassField(flora.transform, new Vector3(-36.5f, -0.27f, 28.0f), new Vector2(10.0f, 54.0f), 130, 0.85f, 1.4f);

            // 2. Rear Building Corridor Lawn Strip (Photo 68)
            _foliageBuilder.BuildGrassField(flora.transform, new Vector3(-10.25f, -0.26f, 28.0f), new Vector2(2.0f, 40.0f), 55, 0.75f, 1.15f);

            // 3. Front Entrance Green Lawns
            _foliageBuilder.BuildGrassField(flora.transform, new Vector3(-16.0f, -0.27f, -9.5f), new Vector2(14.0f, 4.0f), 45, 0.8f, 1.25f);
            _foliageBuilder.BuildGrassField(flora.transform, new Vector3(16.0f, -0.27f, -9.5f), new Vector2(14.0f, 4.0f), 45, 0.8f, 1.25f);

            // 4. East Covered Walkway Green Belt
            _foliageBuilder.BuildGrassField(flora.transform, new Vector3(22.0f, -0.27f, 20.0f), new Vector2(2.0f, 48.0f), 50, 0.75f, 1.2f);

            // --- BRICK SEAM WEED SPROUTS (Photos 55, 68, 71) ---
            // Sprouting naturally along curb transitions and paving joint edges
            _foliageBuilder.BuildBrickSeamWeeds(flora.transform, new Vector3(-30.8f, -0.26f, 6.0f), new Vector3(-30.8f, -0.26f, 56.0f), 36);
            _foliageBuilder.BuildBrickSeamWeeds(flora.transform, new Vector3(-9.2f, -0.26f, 6.0f), new Vector3(-9.2f, -0.26f, 50.0f), 30);
            _foliageBuilder.BuildBrickSeamWeeds(flora.transform, new Vector3(-20.0f, -0.26f, -3.2f), new Vector3(20.0f, -0.26f, -3.2f), 38);

            // Manicured hedges along covered walkway canopy & East road boundary
            _foliageBuilder.BuildGardenHedge(flora.transform,
                new Vector3(22.0f, -0.26f, -4.5f), new Vector3(22.0f, -0.26f, 45.5f), 0.72f, 0.45f);

            // Foundation hedge along Modulo 236 west corridor exterior
            _foliageBuilder.BuildGardenHedge(flora.transform,
                new Vector3(-8.8f, -0.26f, 8.0f), new Vector3(-8.8f, -0.26f, 48.0f), 0.65f, 0.40f);

            // Ornamental garden shrubs on front entrance lawn (Photos 58, 64)
            _foliageBuilder.BuildGardenBush(flora.transform, new Vector3(-4.5f, -0.3f, -11.5f), 0.85f, 1.05f, 1); // Variegated Croton
            _foliageBuilder.BuildGardenBush(flora.transform, new Vector3(-12.5f, -0.3f, -11.5f), 0.90f, 1.10f, 2); // Flowering Ixora
            _foliageBuilder.BuildGardenBush(flora.transform, new Vector3(8.5f, -0.3f, -11.5f), 0.85f, 1.05f, 1);  // Variegated Croton
            _foliageBuilder.BuildGardenBush(flora.transform, new Vector3(15.5f, -0.3f, -11.5f), 0.95f, 1.15f, 2); // Flowering Bougainvillea

            // West study plaza perimeter shrubs
            _foliageBuilder.BuildGardenBush(flora.transform, new Vector3(-31.8f, -0.3f, 12.0f), 0.90f, 1.10f, 0); // Green Ficus
            _foliageBuilder.BuildGardenBush(flora.transform, new Vector3(-31.8f, -0.3f, 24.0f), 0.85f, 1.00f, 1); // Croton
            _foliageBuilder.BuildGardenBush(flora.transform, new Vector3(-31.8f, -0.3f, 36.0f), 0.90f, 1.10f, 2); // Ixora
            _foliageBuilder.BuildGardenBush(flora.transform, new Vector3(-31.8f, -0.3f, 48.0f), 0.85f, 1.00f, 0); // Green Ficus

            // 3D Grass borders along concrete curb lines to soften geometric edges
            _foliageBuilder.BuildGrassBorder(flora.transform,
                new Vector3(-24.0f, -0.26f, -11.8f), new Vector3(24.0f, -0.26f, -11.8f), 28, 0.22f);
            _foliageBuilder.BuildGrassBorder(flora.transform,
                new Vector3(-31.2f, -0.26f, 6.0f), new Vector3(-31.2f, -0.26f, 54.0f), 32, 0.25f);

            // Street lamps
            _propsBuilder.BuildStreetLamp(flora.transform, new Vector3(6.2f, -0.3f, -11.0f));
            _propsBuilder.BuildStreetLamp(flora.transform, new Vector3(-14.5f, -0.3f, -11.0f));
            _propsBuilder.BuildStreetLamp(flora.transform, new Vector3(-26.0f, -0.3f, 14.0f));
            _propsBuilder.BuildStreetLamp(flora.transform, new Vector3(-26.0f, -0.3f, 36.0f));
            _propsBuilder.BuildStreetLamp(flora.transform, new Vector3(22.2f, -0.3f, 8.0f));
            _propsBuilder.BuildStreetLamp(flora.transform, new Vector3(22.2f, -0.3f, 30.0f));
        }
    }
}
