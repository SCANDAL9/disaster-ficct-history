using UnityEngine;

namespace FicctModulo236.Architecture
{
    public sealed partial class CampusSiteBuilder
    {
    private void BuildGroundPlanes(Transform parent)
            {
                GameObject ground = MeshHelper.CreateGroup("GroundPlanes", parent);

                // Campus general ground (lawn / terrain)
                MeshHelper.CreateBox("CampusBaseGround", ground.transform,
                    new Vector3(0f, -0.50f, 20f), new Vector3(120f, 0.20f, 110f), _mats.GrassGreen);

                // West Study Plaza: Large open brick paved area (Photos 34, 36, 66, 67)
                MeshHelper.CreateBox("MainBrickPlaza", ground.transform,
                    new Vector3(-20.0f, -0.335f, 28.05f), new Vector3(22.0f, 0.14f, 61.9f), _mats.RedBrickPlaza);

                // Dedicated Raised Turf Beds (Photos 66, 68, 71)
                // 1. West Garden Lawn (flanking west edge of study plaza)
                MeshHelper.CreateBox("WestGardenLawn", ground.transform,
                    new Vector3(-37.0f, -0.33f, 28.0f), new Vector3(12.0f, 0.14f, 62.0f), _mats.GrassGreen);

                // 2. Rear Building Corridor Lawn Strip (Photo 68, between west facade and study plaza)
                MeshHelper.CreateBox("RearCorridorLawn", ground.transform,
                    new Vector3(-10.25f, -0.325f, 28.0f), new Vector3(2.5f, 0.16f, 44.0f), _mats.GrassGreen);

                // 3. Front Entrance Green Lawns (flanking checkered apron, raised 1.5cm to prevent z-fighting)
                MeshHelper.CreateBox("FrontWestLawn", ground.transform,
                    new Vector3(-16.0f, -0.325f, -9.5f), new Vector3(16.0f, 0.14f, 5.0f), _mats.GrassGreen);
                MeshHelper.CreateBox("FrontEastLawn", ground.transform,
                    new Vector3(16.0f, -0.325f, -9.5f), new Vector3(16.0f, 0.14f, 5.0f), _mats.GrassGreen);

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
    }
}
