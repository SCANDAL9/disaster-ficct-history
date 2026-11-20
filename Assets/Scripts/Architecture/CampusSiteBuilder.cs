using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Constructs the surrounding UAGRM campus site around Módulo 236 with 1:1 photographic fidelity:
    /// - Red-brick herringbone plaza with grey concrete curbs, inspection manholes, and storm drains (photos 55, 63, 66).
    /// - Iconic arched barrel-vault covered pedestrian walkway with steel trusses, benches, speed sign, and recycling bins (photos 47, 54).
    /// - Concrete study tables with terracotta tops and matching concrete benches (photos 66, 67).
    /// - Raised square concrete planters with tall tropical palm trees (photos 66, 67).
    /// - Adjacent old university building with diagonal exterior staircases and louvered windows (photos 59, 60, 66, 67).
    /// - Rear plaza boundary with lawn strip, blue satellite dish on wall, concrete bench walls, and futsal court fence (photos 61, 68, 70).
    /// - Across-the-street Building 225 with dark grey "225" facade, ribbon windows, and green "INTEGRACION ACADEMICA FUL" banner (photos 48, 55).
    /// - Parking lot on +X side with red brick pavers, blue handicap bay, yellow wheel stops, parked Nissan Pathfinder, Renault Duster, and touring motorcycle (photos 46, 51, 52, 57, 58, 64, 65).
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
            BuildCoveredWalkway(site.transform);
            BuildOutdoorStudyArea(site.transform);
            BuildAdjacentOldBuilding(site.transform);
            BuildRearPlazaAndSportsCourt(site.transform);
            BuildOppositeBuilding225(site.transform);
            BuildParkingAndVehicles(site.transform);
            BuildLandscapingAndTrees(site.transform);

            return site;
        }

        private void BuildGroundPlanes(Transform parent)
        {
            GameObject ground = MeshHelper.CreateGroup("GroundPlanes", parent);

            // Base campus terrain
            MeshHelper.CreateBox("CampusBaseGround", ground.transform,
                new Vector3(0f, -0.48f, 20f), new Vector3(120f, 0.20f, 110f), _mats.GrassGreen);

            // Main West Plaza: Red brick herringbone pavers covering from building out to the walkway
            MeshHelper.CreateBox("MainBrickPlaza", ground.transform,
                new Vector3(-20.0f, -0.34f, 25.0f), new Vector3(22.0f, 0.14f, 68.0f), _mats.RedBrickPlaza);

            // Front Apron: Light-grey checkered square tiles in front of the main entrance portico
            MeshHelper.CreateBox("FrontCheckeredApron", ground.transform,
                new Vector3(0f, -0.34f, -7.5f), new Vector3(48.0f, 0.14f, 9.0f), _mats.TileFloor);

            // Concrete curbs framing the plaza and sidewalk edges
            MeshHelper.CreateBox("PlazaWestCurb", ground.transform,
                new Vector3(-31.0f, -0.28f, 25.0f), new Vector3(0.35f, 0.18f, 68.0f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("PlazaNorthCurb", ground.transform,
                new Vector3(-20.0f, -0.28f, 59.0f), new Vector3(22.0f, 0.18f, 0.35f), _mats.LightGreyConcrete);

            // Street Drainage Ditch & Curbs (visible in photo 55)
            MeshHelper.CreateBox("StreetDrainDitch", ground.transform,
                new Vector3(0f, -0.42f, -12.4f), new Vector3(76.0f, 0.14f, 0.90f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("FrontYellowCurb", ground.transform,
                new Vector3(0f, -0.26f, -12.9f), new Vector3(68.0f, 0.22f, 0.35f), _mats.YellowCurb);

            // Campus 2-lane asphalt road
            MeshHelper.CreateBox("FrontCampusRoad", ground.transform,
                new Vector3(0f, -0.40f, -18.0f), new Vector3(96.0f, 0.12f, 9.5f), _mats.AsphaltRoad);

            // Square concrete manhole / inspection covers flush with paving (photos 55, 66)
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

            // Storm drain grates (photos 68)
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

            // Arched canopy structural bays
            for (float z = startZ; z <= endZ; z += 4.5f)
            {
                float leftX = centerX - width * 0.5f;
                float rightX = centerX + width * 0.5f;

                // Concrete plinth bases (light grey chamfered concrete, photo 54)
                MeshHelper.CreateBox($"Plinth_L_{z:0}", walkway.transform,
                    new Vector3(leftX, -0.06f, z), new Vector3(0.32f, 0.42f, 0.32f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox($"Plinth_R_{z:0}", walkway.transform,
                    new Vector3(rightX, -0.06f, z), new Vector3(0.32f, 0.42f, 0.32f), _mats.LightGreyConcrete);

                // Tubular steel vertical posts
                MeshHelper.CreateCylinder($"Post_L_{z:0}", walkway.transform,
                    new Vector3(leftX, 1.30f, z), new Vector3(postRadius * 2f, postHeight * 0.5f, postRadius * 2f), _mats.AluminumMetal);
                MeshHelper.CreateCylinder($"Post_R_{z:0}", walkway.transform,
                    new Vector3(rightX, 1.30f, z), new Vector3(postRadius * 2f, postHeight * 0.5f, postRadius * 2f), _mats.AluminumMetal);

                // Horizontal tie beam connecting posts
                MeshHelper.CreateBox($"TieBeam_{z:0}", walkway.transform,
                    new Vector3(centerX, postHeight + 0.05f, z), new Vector3(width, 0.06f, 0.06f), _mats.WroughtIron);

                // Arched steel roof truss chord
                MeshHelper.CreateBox($"TrussApex_{z:0}", walkway.transform,
                    new Vector3(centerX, postHeight + 0.38f, z), new Vector3(0.06f, 0.32f, 0.06f), _mats.WroughtIron);
            }

            // Faceted barrel-vault roof surface (5 segments creating a smooth continuous arch)
            float len = endZ - startZ + 1.2f;
            float midZ = (startZ + endZ) * 0.5f;
            float segW = width * 0.22f;

            // Center flat apex
            MeshHelper.CreateBox("Roof_Apex", walkway.transform,
                new Vector3(centerX, postHeight + 0.42f, midZ), new Vector3(segW, 0.04f, len), _mats.CampusBlueRoof);

            // Left & Right slopes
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

            // Benches under canopy with ornate wrought-iron sides (photo 47, 54)
            for (float z = startZ + 5.0f; z <= endZ - 5.0f; z += 9.0f)
            {
                BuildWroughtIronBench(walkway.transform, new Vector3(centerX + 0.95f, -0.27f, z), -90f);
            }

            // Speed limit "20" sign on entrance post (photo 47)
            BuildSpeedSign(walkway.transform, new Vector3(centerX + 1.65f, -0.27f, -4.5f));

            // Recycling bin trio: Blue (Papel), Yellow (Plásticos), Green (Orgánicos) (photo 47)
            BuildRecyclingStation(walkway.transform, new Vector3(centerX + 1.85f, -0.27f, -2.5f));
        }

        private void BuildWroughtIronBench(Transform parent, Vector3 pos, float rotY)
        {
            GameObject bench = MeshHelper.CreateGroup("IronWoodBench", parent, pos);
            bench.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            // Wooden slats
            for (int s = 0; s < 4; s++)
            {
                MeshHelper.CreateBox($"SeatSlat_{s}", bench.transform,
                    new Vector3(0f, 0.44f, -0.15f + s * 0.10f), new Vector3(1.70f, 0.035f, 0.08f), _mats.WoodBrown);
            }
            for (int b = 0; b < 3; b++)
            {
                MeshHelper.CreateBox($"BackSlat_{b}", bench.transform,
                    new Vector3(0f, 0.62f + b * 0.10f, -0.20f), new Vector3(1.70f, 0.08f, 0.035f), _mats.WoodBrown);
            }

            // Curved wrought-iron ends
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.76f;
                MeshHelper.CreateBox($"IronLegA_{side}", bench.transform,
                    new Vector3(x, 0.22f, 0.10f), new Vector3(0.05f, 0.44f, 0.05f), _mats.WroughtIron);
                MeshHelper.CreateBox($"IronLegB_{side}", bench.transform,
                    new Vector3(x, 0.22f, -0.18f), new Vector3(0.05f, 0.44f, 0.05f), _mats.WroughtIron);
                MeshHelper.CreateBox($"IronBackPost_{side}", bench.transform,
                    new Vector3(x, 0.65f, -0.22f), new Vector3(0.05f, 0.48f, 0.05f), _mats.WroughtIron);
                MeshHelper.CreateBox($"IronArmrest_{side}", bench.transform,
                    new Vector3(x, 0.54f, -0.04f), new Vector3(0.05f, 0.04f, 0.36f), _mats.WroughtIron);
            }
        }

        private void BuildSpeedSign(Transform parent, Vector3 pos)
        {
            GameObject sign = MeshHelper.CreateGroup("SpeedLimitSign", parent, pos);
            MeshHelper.CreateCylinder("Post", sign.transform,
                new Vector3(0f, 1.25f, 0f), new Vector3(0.05f, 1.25f, 0.05f), _mats.AluminumMetal);

            GameObject disc = MeshHelper.CreateCylinder("Disc", sign.transform,
                new Vector3(0f, 2.30f, 0f), new Vector3(0.50f, 0.02f, 0.50f), _mats.GetSignMaterial("20", Color.white, Color.black));
            disc.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

            GameObject ring = MeshHelper.CreateCylinder("RedBorder", sign.transform,
                new Vector3(0f, 2.30f, -0.01f), new Vector3(0.54f, 0.015f, 0.54f), _mats.BolivianRed);
            ring.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        }

        private void BuildRecyclingStation(Transform parent, Vector3 pos)
        {
            GameObject station = MeshHelper.CreateGroup("RecyclingStation", parent, pos);
            MeshHelper.CreateBox("BlueBin_Papel", station.transform,
                new Vector3(0f, 0.42f, 0f), new Vector3(0.42f, 0.84f, 0.42f), _mats.RoyalBlue);
            MeshHelper.CreateBox("YellowBin_Plastico", station.transform,
                new Vector3(0f, 0.42f, 0.55f), new Vector3(0.42f, 0.84f, 0.42f), _mats.BolivianYellow);
            MeshHelper.CreateBox("GreenBin_Organico", station.transform,
                new Vector3(0f, 0.42f, 1.10f), new Vector3(0.42f, 0.84f, 0.42f), _mats.BolivianGreen);
        }

        private void BuildOutdoorStudyArea(Transform parent)
        {
            GameObject study = MeshHelper.CreateGroup("StudyArea", parent);

            // 4 sets of heavy concrete study tables with terracotta tops and matching benches (photos 66, 67)
            Vector3[] tablePositions =
            {
                new Vector3(-14.5f, -0.27f, 14.0f),
                new Vector3(-14.5f, -0.27f, 22.0f),
                new Vector3(-17.5f, -0.27f, 30.0f),
                new Vector3(-14.0f, -0.27f, 38.0f)
            };

            for (int i = 0; i < tablePositions.Length; i++)
            {
                BuildHeavyConcreteStudyTable(study.transform, tablePositions[i]);
            }

            // Raised square concrete planters with tall palm trees (photos 66, 67)
            Vector3[] palmPositions =
            {
                new Vector3(-13.0f, -0.27f, 18.0f),
                new Vector3(-16.0f, -0.27f, 25.5f),
                new Vector3(-12.5f, -0.27f, 34.0f)
            };

            for (int p = 0; p < palmPositions.Length; p++)
            {
                BuildRaisedPalmPlanter(study.transform, palmPositions[p], 8.5f + (p % 2) * 1.0f);
            }
        }

        private void BuildHeavyConcreteStudyTable(Transform parent, Vector3 pos)
        {
            GameObject group = MeshHelper.CreateGroup("HeavyStudyTable", parent, pos);

            // Concrete Table Top (terracotta painted concrete slab, 2.0m x 1.05m x 0.12m)
            MeshHelper.CreateBox("TableTop", group.transform,
                new Vector3(0f, 0.75f, 0f), new Vector3(2.05f, 0.12f, 1.05f), _mats.StudyTableTerracotta);

            // Two thick hollow/loop concrete leg pedestals
            MeshHelper.CreateBox("LegPedestal_L", group.transform,
                new Vector3(-0.65f, 0.35f, 0f), new Vector3(0.24f, 0.70f, 0.85f), _mats.StudyTableTerracotta);
            MeshHelper.CreateBox("LegPedestal_R", group.transform,
                new Vector3(0.65f, 0.35f, 0f), new Vector3(0.24f, 0.70f, 0.85f), _mats.StudyTableTerracotta);

            // Left and Right detached concrete benches
            for (int s = -1; s <= 1; s += 2)
            {
                float z = s * 0.90f;
                MeshHelper.CreateBox($"BenchSeat_{s}", group.transform,
                    new Vector3(0f, 0.45f, z), new Vector3(2.05f, 0.10f, 0.42f), _mats.StudyTableTerracotta);
                MeshHelper.CreateBox($"BenchBlock_L_{s}", group.transform,
                    new Vector3(-0.65f, 0.20f, z), new Vector3(0.24f, 0.40f, 0.36f), _mats.StudyTableTerracotta);
                MeshHelper.CreateBox($"BenchBlock_R_{s}", group.transform,
                    new Vector3(0.65f, 0.20f, z), new Vector3(0.24f, 0.40f, 0.36f), _mats.StudyTableTerracotta);
            }
        }

        private void BuildRaisedPalmPlanter(Transform parent, Vector3 pos, float palmHeight)
        {
            GameObject planter = MeshHelper.CreateGroup("PalmPlanter", parent, pos);

            // Raised concrete curb walls (1.6m x 1.6m square, 0.22m high)
            float size = 1.60f;
            float curbThick = 0.16f;
            float curbH = 0.24f;

            MeshHelper.CreateBox("Curb_N", planter.transform,
                new Vector3(0f, curbH * 0.5f, size * 0.5f), new Vector3(size, curbH, curbThick), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("Curb_S", planter.transform,
                new Vector3(0f, curbH * 0.5f, -size * 0.5f), new Vector3(size, curbH, curbThick), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("Curb_W", planter.transform,
                new Vector3(-size * 0.5f, curbH * 0.5f, 0f), new Vector3(curbThick, curbH, size), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("Curb_E", planter.transform,
                new Vector3(size * 0.5f, curbH * 0.5f, 0f), new Vector3(curbThick, curbH, size), _mats.LightGreyConcrete);

            // Soil / lawn bed inside
            MeshHelper.CreateBox("GrassBed", planter.transform,
                new Vector3(0f, curbH * 0.70f, 0f), new Vector3(size - 0.2f, 0.10f, size - 0.2f), _mats.GrassGreen);

            // Tall slender palm tree
            BuildRealisticPalmTree(planter.transform, new Vector3(0f, 0.20f, 0f), palmHeight);
        }

        private void BuildRealisticPalmTree(Transform parent, Vector3 basePos, float height)
        {
            GameObject palm = MeshHelper.CreateGroup("PalmTree", parent, basePos);

            // Slender segmented trunk with slight natural lean
            int segments = 8;
            float segH = height / segments;
            Vector3 currentPos = Vector3.zero;

            for (int s = 0; s < segments; s++)
            {
                float radius = Mathf.Lerp(0.18f, 0.12f, (float)s / segments);
                Vector3 nextPos = currentPos + new Vector3(0.04f * s, segH, 0.02f * s);
                Vector3 center = (currentPos + nextPos) * 0.5f;

                MeshHelper.CreateCylinder($"TrunkSeg_{s}", palm.transform,
                    center, new Vector3(radius * 2f, segH * 0.5f, radius * 2f), _mats.PalmTrunk);

                currentPos = nextPos;
            }

            // Crown of arching palm fronds
            int frondCount = 14;
            for (int f = 0; f < frondCount; f++)
            {
                float angle = f * (360f / frondCount);
                float rad = angle * Mathf.Deg2Rad;
                float droop = 28f + (f % 3) * 8f;

                GameObject frondGroup = MeshHelper.CreateGroup($"Frond_{f}", palm.transform, currentPos);
                frondGroup.transform.localEulerAngles = new Vector3(droop, angle, 0f);

                // Leaf blade
                MeshHelper.CreateBox("Blade", frondGroup.transform,
                    new Vector3(0f, 0.10f, 1.45f), new Vector3(0.48f, 0.03f, 2.90f), _mats.PalmFrond, false);
            }
        }

        private void BuildAdjacentOldBuilding(Transform parent)
        {
            // Old 2-story building with diagonal exterior staircases (photos 59, 60, 66, 67)
            GameObject oldBldg = MeshHelper.CreateGroup("OldCampusBuilding_PlazaWest", parent);
            float wallX = -33.5f;
            float startZ = 8.0f;
            float length = 44.0f;
            float height = 8.5f;
            float depth = 14.0f;

            // Main body
            MeshHelper.CreateBox("MainVolume", oldBldg.transform,
                new Vector3(wallX - depth * 0.5f, height * 0.5f - 0.34f, startZ + length * 0.5f),
                new Vector3(depth, height, length), _mats.OldBuildingWall);

            // Parapet coping
            MeshHelper.CreateBox("Parapet", oldBldg.transform,
                new Vector3(wallX, height - 0.20f, startZ + length * 0.5f),
                new Vector3(0.50f, 0.40f, length + 0.5f), _mats.LightGreyConcrete);

            // Iconic diagonal external staircase volumes projecting from the facade (photos 66, 67)
            float[] stairZ = { 16.0f, 32.0f };
            for (int s = 0; s < stairZ.Length; s++)
            {
                float zCenter = stairZ[s];
                // Diagonal stepped masonry
                MeshHelper.CreateSlopedPanel($"StairDiagonal_{s}", oldBldg.transform,
                    new Vector3(wallX + 1.10f, 4.0f, zCenter),
                    new Vector3(2.20f, 0.40f, 8.5f), new Vector3(32f, 0f, 0f), _mats.OldBuildingWall);

                // Triangular sidewalls
                MeshHelper.CreateBox($"StairWall_{s}", oldBldg.transform,
                    new Vector3(wallX + 1.10f, 3.2f, zCenter),
                    new Vector3(2.20f, 4.2f, 7.5f), _mats.OldBuildingWall);

                // Louvered glass windows on stairwell
                MeshHelper.CreateBox($"StairWindow_{s}", oldBldg.transform,
                    new Vector3(wallX + 2.22f, 3.8f, zCenter),
                    new Vector3(0.06f, 2.8f, 6.2f), _mats.ClearGlass, false);

                // AC compressor units mounted outside (photos 66, 67)
                MeshHelper.CreateBox($"AcCompressor_{s}", oldBldg.transform,
                    new Vector3(wallX + 0.45f, 6.2f, zCenter - 2.8f),
                    new Vector3(0.48f, 0.52f, 0.78f), _mats.WhiteConcrete);
            }
        }

        private void BuildRearPlazaAndSportsCourt(Transform parent)
        {
            GameObject rear = MeshHelper.CreateGroup("RearPlazaAndFutsalCourt", parent);

            // Satellite dish mounted on Módulo 236 exterior west wall (photo 68)
            GameObject dish = MeshHelper.CreateGroup("SatelliteDishGroup", rear.transform,
                new Vector3(-11.55f, 3.40f, 28.0f));
            MeshHelper.CreateBox("WallBracket", dish.transform,
                new Vector3(0f, 0f, 0f), new Vector3(0.35f, 0.08f, 0.08f), _mats.DarkMetal);
            GameObject reflector = MeshHelper.CreateCylinder("Reflector", dish.transform,
                new Vector3(-0.35f, 0.20f, 0f), new Vector3(0.95f, 0.08f, 0.95f), _mats.SatelliteDishBlue, false);
            reflector.transform.localEulerAngles = new Vector3(45f, 90f, 0f);

            // Low concrete bench walls bordering rear plaza (photo 68, 70)
            MeshHelper.CreateBox("LowBenchWall_1", rear.transform,
                new Vector3(-13.5f, 0.12f, 42.0f), new Vector3(1.20f, 0.44f, 0.42f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("LowBenchWall_2", rear.transform,
                new Vector3(-13.5f, 0.12f, 48.0f), new Vector3(1.20f, 0.44f, 0.42f), _mats.LightGreyConcrete);

            // High Chain-link fence for Futsal Court (photos 61, 68, 70)
            float fenceX = -28.0f;
            float fenceStart = 4.0f;
            float fenceEnd = 48.0f;
            float fenceH = 4.5f;

            for (float z = fenceStart; z <= fenceEnd; z += 4.0f)
            {
                MeshHelper.CreateCylinder($"FencePole_{z:0}", rear.transform,
                    new Vector3(fenceX, fenceH * 0.5f - 0.34f, z),
                    new Vector3(0.08f, fenceH * 0.5f, 0.08f), _mats.AluminumMetal);
            }

            // Top, middle and bottom tension cables
            MeshHelper.CreateBox("FenceCable_Top", rear.transform,
                new Vector3(fenceX, fenceH - 0.40f, (fenceStart + fenceEnd) * 0.5f),
                new Vector3(0.04f, 0.04f, fenceEnd - fenceStart), _mats.AluminumMetal);
            MeshHelper.CreateBox("FenceCable_Mid", rear.transform,
                new Vector3(fenceX, fenceH * 0.5f, (fenceStart + fenceEnd) * 0.5f),
                new Vector3(0.04f, 0.04f, fenceEnd - fenceStart), _mats.AluminumMetal);
            MeshHelper.CreateBox("FenceCable_Bot", rear.transform,
                new Vector3(fenceX, 0.10f, (fenceStart + fenceEnd) * 0.5f),
                new Vector3(0.04f, 0.04f, fenceEnd - fenceStart), _mats.AluminumMetal);

            // Futsal court green surface
            MeshHelper.CreateBox("FutsalCourtSurface", rear.transform,
                new Vector3(fenceX - 10.0f, -0.34f, (fenceStart + fenceEnd) * 0.5f),
                new Vector3(18.0f, 0.12f, fenceEnd - fenceStart + 6.0f), _mats.GrassGreen);
        }

        private void BuildOppositeBuilding225(Transform parent)
        {
            // Building 225 across the campus street (photos 48, 55)
            GameObject b225 = MeshHelper.CreateGroup("Building225_AcrossRoad", parent);
            float zPos = -27.0f;
            float height = 13.5f;
            float length = 56.0f;
            float depth = 12.0f;

            // Main body (white concrete)
            MeshHelper.CreateBox("Volume", b225.transform,
                new Vector3(2.0f, height * 0.5f - 0.40f, zPos - depth * 0.5f),
                new Vector3(length, height, depth), _mats.WhiteConcrete);

            // Dark Charcoal/Grey Corner Accent with bold "225" (photo 55)
            MeshHelper.CreateBox("GreyTowerCorner", b225.transform,
                new Vector3(-20.0f, height * 0.5f - 0.40f, zPos + 0.15f),
                new Vector3(10.0f, height + 0.4f, 0.40f), _mats.Building225Grey);

            // White "225" sign numerals on dark grey corner tower
            MeshHelper.CreateBox("Sign_225", b225.transform,
                new Vector3(-20.0f, 10.8f, zPos + 0.40f),
                new Vector3(3.2f, 2.0f, 0.08f), _mats.GetSignMaterial("225", new Color(0.25f, 0.27f, 0.30f), Color.white));

            // Ribbon window bands across upper floors
            for (float y = 5.0f; y <= 11.0f; y += 3.2f)
            {
                MeshHelper.CreateBox($"RibbonWindow_{y:0}", b225.transform,
                    new Vector3(5.0f, y, zPos + 0.10f),
                    new Vector3(length - 16.0f, 1.50f, 0.10f), _mats.ClearGlass, false);
            }

            // Green banner "INTEGRACION ACADEMICA FUL" above ground entrance (photo 48, 55)
            MeshHelper.CreateBox("FulBanner", b225.transform,
                new Vector3(-10.5f, 2.80f, zPos + 0.25f),
                new Vector3(12.0f, 1.40f, 0.10f), _mats.GetSignMaterial("INTEGRACION ACADEMICA FUL", new Color(0.12f, 0.50f, 0.22f), new Color(0.96f, 0.81f, 0.14f)));

            // Parked street vehicles (photo 48, 55)
            BuildParkedCar(b225.transform, new Vector3(-16.0f, -0.34f, -14.5f), 0f, 1); // Dark SUV
            BuildParkedCar(b225.transform, new Vector3(-6.0f, -0.34f, -14.5f), 0f, 4);  // Silver Sedan
            BuildParkedCar(b225.transform, new Vector3(8.0f, -0.34f, -14.5f), 0f, 0);   // White SUV
        }

        private void BuildParkingAndVehicles(Transform parent)
        {
            GameObject park = MeshHelper.CreateGroup("ParkingLotEast", parent);

            // Parking lot is paved with red brick pavers (photos 46, 51, 52, 58)
            MeshHelper.CreateBox("ParkingBrickPavers", park.transform,
                new Vector3(18.5f, -0.34f, 25.0f), new Vector3(14.0f, 0.14f, 52.0f), _mats.RedBrickPlaza);

            // Blue handicap parking bay with yellow wheel stop and white wheelchair icon (photos 58, 65)
            MeshHelper.CreateBox("HandicapBlueBay", park.transform,
                new Vector3(14.0f, -0.26f, 6.2f), new Vector3(3.6f, 0.02f, 5.0f), _mats.HandicapBlue);

            GameObject icon = MeshHelper.CreateGroup("WheelchairIcon", park.transform, new Vector3(14.0f, -0.245f, 6.2f));
            MeshHelper.CreateBox("Head", icon.transform, new Vector3(0f, 0f, 0.65f), new Vector3(0.28f, 0.01f, 0.28f), _mats.WhiteConcrete, false);
            MeshHelper.CreateBox("Spine", icon.transform, new Vector3(0f, 0f, 0.20f), new Vector3(0.12f, 0.01f, 0.70f), _mats.WhiteConcrete, false);
            MeshHelper.CreateBox("Seat", icon.transform, new Vector3(0f, 0f, -0.15f), new Vector3(0.50f, 0.01f, 0.12f), _mats.WhiteConcrete, false);
            MeshHelper.CreateBox("Wheel", icon.transform, new Vector3(0f, 0f, -0.25f), new Vector3(0.65f, 0.01f, 0.60f), _mats.WhiteConcrete, false);

            MeshHelper.CreateBox("WheelStopYellow", park.transform,
                new Vector3(12.8f, -0.19f, 4.4f), new Vector3(0.22f, 0.14f, 2.2f), _mats.YellowCurb);

            // Renault Duster Red (photos 52, 59)
            BuildParkedCar(park.transform, new Vector3(17.5f, -0.27f, 10.0f), 90f, 2);

            // Nissan Pathfinder Maroon / Dark (photos 46, 51, 53)
            BuildParkedCar(park.transform, new Vector3(17.5f, -0.27f, 15.0f), 90f, 1);

            // Other parked cars in stalls with yellow wheel stops
            int[] carColors = { 0, 4, 3, 0 };
            float[] carZ = { 20.0f, 25.0f, 30.0f, 35.0f };
            for (int c = 0; c < carZ.Length; c++)
            {
                BuildParkedCar(park.transform, new Vector3(17.5f, -0.27f, carZ[c]), 90f, carColors[c]);
                MeshHelper.CreateBox($"WheelStop_{c}", park.transform,
                    new Vector3(14.8f, -0.20f, carZ[c]), new Vector3(0.20f, 0.14f, 1.8f), _mats.YellowCurb);
            }

            // Yellow Touring Motorcycle with top box parked on pavers (photos 57, 64)
            BuildTouringMotorcycle(park.transform, new Vector3(13.8f, -0.27f, 1.5f), 35f);
        }

        private void BuildTouringMotorcycle(Transform parent, Vector3 pos, float rotY)
        {
            GameObject moto = MeshHelper.CreateGroup("TouringMotorcycle", parent, pos);
            moto.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            // Yellow fuel tank / fairing
            MeshHelper.CreateBox("TankFairing", moto.transform,
                new Vector3(0f, 0.72f, 0.15f), new Vector3(0.42f, 0.38f, 0.65f), _mats.BolivianYellow);

            // Black frame & engine block
            MeshHelper.CreateBox("EngineFrame", moto.transform,
                new Vector3(0f, 0.45f, 0f), new Vector3(0.35f, 0.40f, 0.85f), _mats.DarkMetal);

            // Seat
            MeshHelper.CreateBox("Seat", moto.transform,
                new Vector3(0f, 0.74f, -0.25f), new Vector3(0.32f, 0.14f, 0.55f), _mats.CharcoalGray);

            // Black top box / luggage carrier (photo 57, 64)
            MeshHelper.CreateBox("TopBox", moto.transform,
                new Vector3(0f, 0.95f, -0.72f), new Vector3(0.46f, 0.34f, 0.44f), _mats.CharcoalGray);

            // Wheels
            GameObject fWheel = MeshHelper.CreateCylinder("FrontWheel", moto.transform,
                new Vector3(0f, 0.30f, 0.75f), new Vector3(0.60f, 0.09f, 0.60f), _mats.CharcoalGray, false);
            fWheel.transform.localEulerAngles = new Vector3(0f, 0f, 90f);

            GameObject rWheel = MeshHelper.CreateCylinder("RearWheel", moto.transform,
                new Vector3(0f, 0.30f, -0.65f), new Vector3(0.60f, 0.12f, 0.60f), _mats.CharcoalGray, false);
            rWheel.transform.localEulerAngles = new Vector3(0f, 0f, 90f);
        }

        private void BuildParkedCar(Transform parent, Vector3 pos, float rotY, int colorIndex)
        {
            GameObject car = MeshHelper.CreateGroup($"ParkedCar_{colorIndex}", parent, pos);
            car.transform.localEulerAngles = new Vector3(0f, rotY, 0f);
            Material paint = _mats.GetCarPaint(colorIndex);

            MeshHelper.CreateBox("Chassis", car.transform,
                new Vector3(0f, 0.48f, 0f), new Vector3(1.82f, 0.62f, 4.20f), paint);
            MeshHelper.CreateBox("Cabin", car.transform,
                new Vector3(0f, 1.05f, -0.15f), new Vector3(1.54f, 0.58f, 2.25f), paint);
            MeshHelper.CreateBox("Windshield", car.transform,
                new Vector3(0f, 1.05f, -0.15f), new Vector3(1.56f, 0.46f, 2.05f), _mats.ClearGlass, false);

            Vector3[] wheelOffsets =
            {
                new Vector3(-0.88f, 0.28f, 1.30f),
                new Vector3(0.88f, 0.28f, 1.30f),
                new Vector3(-0.88f, 0.28f, -1.30f),
                new Vector3(0.88f, 0.28f, -1.30f)
            };
            for (int w = 0; w < wheelOffsets.Length; w++)
            {
                GameObject wheel = MeshHelper.CreateCylinder($"Wheel_{w}", car.transform, wheelOffsets[w],
                    new Vector3(0.58f, 0.14f, 0.58f), _mats.CharcoalGray, false);
                wheel.transform.localEulerAngles = new Vector3(0f, 0f, 90f);
            }
        }

        private void BuildLandscapingAndTrees(Transform parent)
        {
            GameObject flora = MeshHelper.CreateGroup("TreesAndShade", parent);

            // Organic campus shade trees along front road and plaza (photos 48, 54, 55)
            BuildCampusShadeTree(flora.transform, new Vector3(-8.5f, -0.3f, -13.5f), 5.5f, 2.2f);
            BuildCampusShadeTree(flora.transform, new Vector3(-19.5f, -0.3f, -5.5f), 5.2f, 2.1f);
            BuildCampusShadeTree(flora.transform, new Vector3(12.5f, -0.3f, -13.5f), 4.8f, 1.8f);
            BuildCampusShadeTree(flora.transform, new Vector3(22.0f, -0.3f, 15.0f), 5.0f, 2.0f);

            // Street lighting along road and plaza
            BuildStreetLamp(flora.transform, new Vector3(6.2f, -0.3f, -11.0f));
            BuildStreetLamp(flora.transform, new Vector3(-14.5f, -0.3f, -11.0f));
            BuildStreetLamp(flora.transform, new Vector3(-24.5f, -0.3f, 15.0f));
            BuildStreetLamp(flora.transform, new Vector3(-24.5f, -0.3f, 35.0f));
        }

        private void BuildCampusShadeTree(Transform parent, Vector3 basePos, float height, float crownRadius)
        {
            GameObject tree = MeshHelper.CreateGroup("CampusShadeTree", parent, basePos);
            float trunkH = height * 0.45f;

            // Thick natural tree trunk
            MeshHelper.CreateCylinder("Trunk", tree.transform,
                new Vector3(0f, trunkH * 0.5f, 0f), new Vector3(0.42f, trunkH * 0.5f, 0.42f), _mats.TreeTrunk);

            // 3 spreading organic branches
            for (int b = 0; b < 3; b++)
            {
                float bAngle = b * 120f * Mathf.Deg2Rad;
                Vector3 bEnd = new Vector3(Mathf.Cos(bAngle) * crownRadius * 0.6f, trunkH + 0.9f, Mathf.Sin(bAngle) * crownRadius * 0.6f);
                Vector3 bCenter = (new Vector3(0f, trunkH, 0f) + bEnd) * 0.5f;

                GameObject branch = MeshHelper.CreateCylinder($"Branch_{b}", tree.transform,
                    bCenter, new Vector3(0.18f, 0.65f, 0.18f), _mats.TreeTrunk);
                branch.transform.LookAt(tree.transform.position + bEnd);
            }

            // Layered, natural foliage clusters (flatter, wide canopy clusters avoiding single bubble sphere)
            Vector3[] canopyPuffs =
            {
                new Vector3(0f, trunkH + crownRadius * 0.75f, 0f),
                new Vector3(crownRadius * 0.65f, trunkH + crownRadius * 0.50f, crownRadius * 0.35f),
                new Vector3(-crownRadius * 0.60f, trunkH + crownRadius * 0.55f, -crownRadius * 0.30f),
                new Vector3(0.25f, trunkH + crownRadius * 0.42f, crownRadius * 0.70f),
                new Vector3(-0.30f, trunkH + crownRadius * 0.48f, -crownRadius * 0.65f),
                new Vector3(0f, trunkH + crownRadius * 1.15f, 0f)
            };
            float[] scales = { 1.35f, 1.05f, 1.00f, 0.95f, 0.92f, 0.88f };

            for (int i = 0; i < canopyPuffs.Length; i++)
            {
                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = $"LeafCluster_{i}";
                puff.transform.SetParent(tree.transform, false);
                puff.transform.localPosition = canopyPuffs[i];
                float s = crownRadius * scales[i];
                puff.transform.localScale = new Vector3(s * 1.65f, s * 0.82f, s * 1.65f);
                puff.GetComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? _mats.FoliageGreen : _mats.FoliageDark;
            }
        }

        private void BuildStreetLamp(Transform parent, Vector3 basePos)
        {
            GameObject lamp = MeshHelper.CreateGroup("StreetLamp", parent, basePos);
            MeshHelper.CreateCylinder("Pole", lamp.transform,
                new Vector3(0f, 3.2f, 0f), new Vector3(0.10f, 3.2f, 0.10f), _mats.AluminumMetal);
            MeshHelper.CreateBox("Fixture", lamp.transform,
                new Vector3(0f, 6.45f, 0.35f), new Vector3(0.28f, 0.12f, 0.70f), _mats.CharcoalGray, false);
        }
    }
}
