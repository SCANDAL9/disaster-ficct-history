using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Reusable builder for campus planters, tropical palm trees, and shade tree clusters.
    /// </summary>
    public sealed class CampusFoliageBuilder
    {
        private readonly MaterialLibrary _mats;

        public CampusFoliageBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public void BuildRaisedPalmPlanter(Transform parent, Vector3 pos, float palmHeight)
        {
            GameObject planter = MeshHelper.CreateGroup("PalmPlanter", parent, pos);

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

            MeshHelper.CreateBox("GrassBed", planter.transform,
                new Vector3(0f, curbH * 0.70f, 0f), new Vector3(size - 0.2f, 0.10f, size - 0.2f), _mats.GrassGreen);

            BuildRealisticPalmTree(planter.transform, new Vector3(0f, 0.20f, 0f), palmHeight);
        }

        public void BuildRealisticPalmTree(Transform parent, Vector3 basePos, float height)
        {
            GameObject palm = MeshHelper.CreateGroup("PalmTree", parent, basePos);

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

            int frondCount = 14;
            for (int f = 0; f < frondCount; f++)
            {
                float angle = f * (360f / frondCount);
                float droop = 28f + (f % 3) * 8f;

                GameObject frondGroup = MeshHelper.CreateGroup($"Frond_{f}", palm.transform, currentPos);
                frondGroup.transform.localEulerAngles = new Vector3(droop, angle, 0f);

                MeshHelper.CreateBox("Blade", frondGroup.transform,
                    new Vector3(0f, 0.10f, 1.45f), new Vector3(0.48f, 0.03f, 2.90f), _mats.PalmFrond, false);
            }
        }

        public void BuildCampusShadeTree(Transform parent, Vector3 basePos, float height, float crownRadius)
        {
            GameObject tree = MeshHelper.CreateGroup("CampusShadeTree", parent, basePos);
            float trunkH = height * 0.45f;

            MeshHelper.CreateCylinder("Trunk", tree.transform,
                new Vector3(0f, trunkH * 0.5f, 0f), new Vector3(0.42f, trunkH * 0.5f, 0.42f), _mats.TreeTrunk);

            for (int b = 0; b < 3; b++)
            {
                float bAngle = b * 120f * Mathf.Deg2Rad;
                Vector3 bEnd = new Vector3(Mathf.Cos(bAngle) * crownRadius * 0.6f, trunkH + 0.9f, Mathf.Sin(bAngle) * crownRadius * 0.6f);
                Vector3 bCenter = (new Vector3(0f, trunkH, 0f) + bEnd) * 0.5f;

                GameObject branch = MeshHelper.CreateCylinder($"Branch_{b}", tree.transform,
                    bCenter, new Vector3(0.18f, 0.65f, 0.18f), _mats.TreeTrunk);
                branch.transform.LookAt(tree.transform.position + bEnd);
            }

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
    }
}
