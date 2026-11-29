using UnityEngine;

namespace FicctModulo236.Architecture
{
    public sealed partial class CampusSiteBuilder
    {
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
