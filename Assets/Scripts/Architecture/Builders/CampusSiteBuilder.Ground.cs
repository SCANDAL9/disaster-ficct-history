using UnityEngine;

namespace FicctModulo236.Architecture
{
    public sealed partial class CampusSiteBuilder
    {
    private void BuildGroundPlanes(Transform parent, Transform worldRoot)
            {
                GameObject ground = MeshHelper.CreateGroup("GroundPlanes", parent);

                // Campus general ground (subdivided terrain with gentle outer hills, flat inside campus core)
                BuildUndulatingGrassTerrain(worldRoot);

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

                // 3. Front Entrance Green Lawns (raised garden beds with concrete curbs to prevent z-fighting)
                MeshHelper.CreateBox("FrontWestLawn", ground.transform,
                    new Vector3(-18.30f, -0.30f, -7.76f), new Vector3(25.4f, 0.14f, 9.25f), _mats.GrassGreen);
                MeshHelper.CreateBox("FrontEastLawn", ground.transform,
                    new Vector3(13.68f, -0.30f, -8.10f), new Vector3(16.15f, 0.14f, 8.60f), _mats.GrassGreen);

                // 4. East Covered Walkway Green Belt
                MeshHelper.CreateBox("EastWalkwayLawn", ground.transform,
                    new Vector3(22.0f, -0.34f, 20.0f), new Vector3(2.5f, 0.14f, 52.0f), _mats.GrassGreen);

                // Front entrance checkered apron (Photos 02, 58) - central pedestrian access without overlapping lawns
                MeshHelper.CreateBox("FrontCheckeredApron", ground.transform,
                    new Vector3(0f, -0.33f, -8.10f), new Vector3(10.8f, 0.14f, 8.60f), _mats.TileFloor);

                // Curbs flanking the central checkered walkway
                MeshHelper.CreateBox("FrontWalkwayWestCurb", ground.transform,
                    new Vector3(-5.50f, -0.25f, -8.10f), new Vector3(0.20f, 0.22f, 8.60f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox("FrontWalkwayEastCurb", ground.transform,
                    new Vector3(5.50f, -0.25f, -8.10f), new Vector3(0.20f, 0.22f, 8.60f), _mats.LightGreyConcrete);

                // Concrete curbs enclosing the study plaza (West, North, and South boundary)
                MeshHelper.CreateBox("PlazaWestCurb", ground.transform,
                    new Vector3(-31.0f, -0.28f, 25.0f), new Vector3(0.35f, 0.18f, 68.0f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox("PlazaNorthCurb", ground.transform,
                    new Vector3(-20.0f, -0.28f, 59.0f), new Vector3(22.0f, 0.18f, 0.35f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox("PlazaSouthCurb", ground.transform,
                    new Vector3(-20.0f, -0.26f, -2.95f), new Vector3(22.0f, 0.20f, 0.35f), _mats.LightGreyConcrete);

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

            private void BuildUndulatingGrassTerrain(Transform parent)
            {
                const int segX = 64;
                const int segZ = 56;
                const float width = 420f;
                const float depth = 340f;
                const float centerX = -60f;
                const float centerZ = 70f;
                const float baseY = -0.58f;

                int cols = segX + 1;
                int rows = segZ + 1;
                var verts = new Vector3[cols * rows];
                var uvs = new Vector2[cols * rows];
                var tris = new int[segX * segZ * 6];

                for (int r = 0; r < rows; r++)
                {
                    float tz = r / (float)segZ;
                    float z = centerZ - depth * 0.5f + tz * depth;
                    for (int c = 0; c < cols; c++)
                    {
                        float tx = c / (float)segX;
                        float x = centerX - width * 0.5f + tx * width;

                        // Keep campus core (buildings, plazas, roads) flat; blend relief smoothly outside
                        float dx = Mathf.Max(0f, Mathf.Abs(x - (-1.5f)) - 34f);
                        float dz = Mathf.Max(0f, Mathf.Abs(z - 20.5f) - 44f);
                        float edgeDist = Mathf.Sqrt(dx * dx + dz * dz);
                        float mask = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edgeDist / 12f));

                        float hill = (Mathf.PerlinNoise((x + 100f) * 0.045f, (z + 100f) * 0.045f) - 0.5f) * 0.30f;
                        float y = baseY + hill * mask;

                        // Depress the El Curichi lagoon basin so CampusBaseGround never blocks immersion
                        float ldx = (x - (-157.17f)) / 41f;
                        float ldz = (z - 133.30f) / 35f;
                        float lagoonDist = Mathf.Sqrt(ldx * ldx + ldz * ldz);
                        if (lagoonDist < 1.0f)
                        {
                            float basin = Mathf.SmoothStep(1f, 0f, lagoonDist);
                            y = Mathf.Min(y, Mathf.Lerp(baseY, -2.40f, basin));
                        }

                        int idx = r * cols + c;
                        verts[idx] = new Vector3(x, y, z);
                        uvs[idx] = new Vector2(tx, tz);
                    }
                }

                int t = 0;
                for (int r = 0; r < segZ; r++)
                {
                    for (int c = 0; c < segX; c++)
                    {
                        int a = r * cols + c;
                        int b = a + 1;
                        int d = (r + 1) * cols + c;
                        int e = d + 1;

                        tris[t++] = a; tris[t++] = d; tris[t++] = e;
                        tris[t++] = a; tris[t++] = e; tris[t++] = b;
                    }
                }

                var mesh = new Mesh { name = "CampusBaseGroundMesh" };
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                var go = new GameObject("CampusBaseGround");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = _mats.GrassGreen;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
    }
}
