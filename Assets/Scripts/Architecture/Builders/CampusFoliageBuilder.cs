using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Reusable builder for campus landscaping, tropical Royal Palms (Roystonea oleracea/regia),
    /// multi-branched shade trees, ornamental garden shrubs, manicured hedges, and 3D grass tufts.
    /// Matches the Santa Cruz de la Sierra UAGRM campus botanical landscape (Photos 34, 36, 53, 58, 64, 66, 67).
    /// </summary>
    public sealed class CampusFoliageBuilder
    {
        private readonly MaterialLibrary _mats;

        public CampusFoliageBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        #region Royal Palm Trees & Planters

        /// <summary>
        /// Builds a raised concrete planter box featuring a bevelled curb, rich dark organic soil bed,
        /// a central botanical Royal Palm tree, and understory groundcover (Sansevieria sword plants, ferns, grass tufts).
        /// </summary>
        public void BuildRaisedPalmPlanter(Transform parent, Vector3 pos, float palmHeight)
        {
            GameObject planter = MeshHelper.CreateGroup("PalmPlanter", parent, pos);

            float size = 1.80f;
            float curbThick = 0.18f;
            float curbH = 0.28f;

            // 4 Concrete curb walls with beveled top caps
            MeshHelper.CreateBox("Curb_N", planter.transform,
                new Vector3(0f, curbH * 0.5f, size * 0.5f), new Vector3(size + curbThick, curbH, curbThick), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("Curb_S", planter.transform,
                new Vector3(0f, curbH * 0.5f, -size * 0.5f), new Vector3(size + curbThick, curbH, curbThick), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("Curb_W", planter.transform,
                new Vector3(-size * 0.5f, curbH * 0.5f, 0f), new Vector3(curbThick, curbH, size), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("Curb_E", planter.transform,
                new Vector3(size * 0.5f, curbH * 0.5f, 0f), new Vector3(curbThick, curbH, size), _mats.LightGreyConcrete);

            // Rich dark organic soil bed, recessed slightly below curb rim
            float soilH = 0.16f;
            float soilY = curbH * 0.65f;
            MeshHelper.CreateBox("SoilBed", planter.transform,
                new Vector3(0f, soilY, 0f), new Vector3(size - 0.08f, soilH, size - 0.08f), _mats.SoilBed);

            // Central botanical Royal Palm tree
            BuildRealisticPalmTree(planter.transform, new Vector3(0f, soilY + soilH * 0.5f, 0f), palmHeight);

            // Understory groundcover flora: Sansevieria sword leaf plants around palm base
            float swordRadius = 0.42f;
            int swordCount = 6;
            for (int s = 0; s < swordCount; s++)
            {
                float angle = s * (360f / swordCount) * Mathf.Deg2Rad;
                Vector3 swordPos = new Vector3(Mathf.Cos(angle) * swordRadius, soilY + 0.18f, Mathf.Sin(angle) * swordRadius);

                GameObject swordGroup = MeshHelper.CreateGroup($"Sansevieria_{s}", planter.transform, swordPos);
                swordGroup.transform.localEulerAngles = new Vector3(10f, s * 60f, 0f);

                MeshHelper.CreateBox("Blade_1", swordGroup.transform,
                    new Vector3(0f, 0f, 0f), new Vector3(0.06f, 0.40f, 0.015f), _mats.FoliageGreen, false);
                MeshHelper.CreateBox("Blade_2", swordGroup.transform,
                    new Vector3(0.03f, -0.04f, 0.02f), new Vector3(0.05f, 0.32f, 0.012f), _mats.FoliageDark, false);
            }

            // Tropical fern / grass tufts in planter corners
            Vector2[] cornerOffsets =
            {
                new Vector2(0.60f, 0.60f),
                new Vector2(-0.60f, 0.60f),
                new Vector2(0.60f, -0.60f),
                new Vector2(-0.60f, -0.60f)
            };

            for (int c = 0; c < cornerOffsets.Length; c++)
            {
                Vector3 tuftPos = new Vector3(cornerOffsets[c].x, soilY + 0.08f, cornerOffsets[c].y);
                BuildGrassTuft(planter.transform, tuftPos, 0.9f);
            }
        }

        /// <summary>
        /// Botanical Santa Cruz Royal Palm (Roystonea oleracea / regia):
        /// 1. Flared root collar base.
        /// 2. Ringed, columnar trunk with gentle organic lean and tapering.
        /// 3. Prominent emerald green Crownshaft ("Capitel / Cuello").
        /// 4. Multi-tiered crown of arched pinnate fronds with dual-wing feathered leaflets.
        /// </summary>
        public void BuildRealisticPalmTree(Transform parent, Vector3 basePos, float height)
        {
            GameObject palm = MeshHelper.CreateGroup("RoyalPalmTree", parent, basePos);

            // 1. Root collar flare at ground
            MeshHelper.CreateCylinder("RootCollar", palm.transform,
                new Vector3(0f, 0.15f, 0f), new Vector3(0.50f, 0.15f, 0.50f), _mats.PalmTrunk);

            // 2. Ringed columnar trunk
            int segments = 10;
            float trunkTotalH = height * 0.80f;
            float segH = trunkTotalH / segments;
            Vector3 currentPos = new Vector3(0f, 0.30f, 0f);

            for (int s = 0; s < segments; s++)
            {
                float t = (float)s / segments;
                // Subtle natural curvature: slight graceful bow
                float leanX = Mathf.Sin(t * Mathf.PI * 0.85f) * 0.14f;
                float leanZ = Mathf.Sin(t * Mathf.PI * 0.60f) * 0.08f;

                // Tapering from 0.40m at base to 0.28m near top
                float diameter = Mathf.Lerp(0.40f, 0.28f, t);

                Vector3 nextPos = currentPos + new Vector3(leanX / segments, segH, leanZ / segments);
                Vector3 center = (currentPos + nextPos) * 0.5f;

                MeshHelper.CreateCylinder($"TrunkSeg_{s}", palm.transform,
                    center, new Vector3(diameter, segH * 0.5f, diameter), _mats.PalmTrunk);

                currentPos = nextPos;
            }

            // 3. Crownshaft ("Capitel / Cuello") - Smooth glossy emerald green neck
            float crownshaftH = height * 0.13f;
            Vector3 crownshaftPos = currentPos + new Vector3(0f, crownshaftH * 0.5f, 0f);
            MeshHelper.CreateCylinder("Crownshaft", palm.transform,
                crownshaftPos, new Vector3(0.30f, crownshaftH * 0.5f, 0.30f), _mats.PalmCrownshaft);

            Vector3 crownApex = currentPos + new Vector3(0f, crownshaftH, 0f);

            // 4. Frond Crown: 3 vertical tiers with gracefully curved 2-segment parabolic fronds
            int frondCount = 22;
            for (int f = 0; f < frondCount; f++)
            {
                float angle = f * (360f / frondCount) + (f % 2) * 8f;

                // Determine tier
                float basePitch;
                float seg1Len;
                float seg2Len;
                float frondWidth;

                if (f < 8)
                {
                    // Tier 1: Lower mature drooping fronds
                    basePitch = 28f + (f % 3) * 6f;
                    seg1Len = 1.9f;
                    seg2Len = 2.2f;
                    frondWidth = 0.72f;
                }
                else if (f < 17)
                {
                    // Tier 2: Middle gracefully arching fronds
                    basePitch = 12f + (f % 3) * 5f;
                    seg1Len = 2.1f;
                    seg2Len = 2.4f;
                    frondWidth = 0.80f;
                }
                else
                {
                    // Tier 3: Upper young fronds reaching towards the sun
                    basePitch = -6f + (f % 2) * 8f;
                    seg1Len = 1.8f;
                    seg2Len = 1.9f;
                    frondWidth = 0.65f;
                }

                GameObject frondRoot = MeshHelper.CreateGroup($"Frond_{f}", palm.transform, crownApex);
                frondRoot.transform.localEulerAngles = new Vector3(basePitch, angle, 0f);

                // Proximal frond segment (outward bough)
                MeshHelper.CreateBox("Rachis_Seg1", frondRoot.transform,
                    new Vector3(0f, 0.04f, seg1Len * 0.5f),
                    new Vector3(0.06f, 0.04f, seg1Len), _mats.PalmFrond, false);

                float wingAngle = 22f;

                // Proximal Left wing
                GameObject wing1L = MeshHelper.CreateGroup("Wing1_L", frondRoot.transform,
                    new Vector3(-frondWidth * 0.22f, 0.02f, seg1Len * 0.52f));
                wing1L.transform.localEulerAngles = new Vector3(0f, 0f, -wingAngle);
                MeshHelper.CreateBox("Leaflets1_L", wing1L.transform,
                    Vector3.zero, new Vector3(frondWidth * 0.45f, 0.015f, seg1Len * 0.90f), _mats.PalmFrond, false);

                // Proximal Right wing
                GameObject wing1R = MeshHelper.CreateGroup("Wing1_R", frondRoot.transform,
                    new Vector3(frondWidth * 0.22f, 0.02f, seg1Len * 0.52f));
                wing1R.transform.localEulerAngles = new Vector3(0f, 0f, wingAngle);
                MeshHelper.CreateBox("Leaflets1_R", wing1R.transform,
                    Vector3.zero, new Vector3(frondWidth * 0.45f, 0.015f, seg1Len * 0.90f), _mats.PalmFrond, false);

                // Distal frond segment (parabolic downward curve)
                GameObject distalGroup = MeshHelper.CreateGroup("DistalArch", frondRoot.transform,
                    new Vector3(0f, 0.02f, seg1Len));
                distalGroup.transform.localEulerAngles = new Vector3(26f, 0f, 0f); // Graceful downward curve

                MeshHelper.CreateBox("Rachis_Seg2", distalGroup.transform,
                    new Vector3(0f, 0.03f, seg2Len * 0.5f),
                    new Vector3(0.05f, 0.03f, seg2Len), _mats.PalmFrond, false);

                // Distal Left wing (gently tapering)
                GameObject wing2L = MeshHelper.CreateGroup("Wing2_L", distalGroup.transform,
                    new Vector3(-frondWidth * 0.18f, 0.02f, seg2Len * 0.50f));
                wing2L.transform.localEulerAngles = new Vector3(0f, 0f, -wingAngle);
                MeshHelper.CreateBox("Leaflets2_L", wing2L.transform,
                    Vector3.zero, new Vector3(frondWidth * 0.38f, 0.012f, seg2Len * 0.88f), _mats.PalmFrond, false);

                // Distal Right wing (gently tapering)
                GameObject wing2R = MeshHelper.CreateGroup("Wing2_R", distalGroup.transform,
                    new Vector3(frondWidth * 0.18f, 0.02f, seg2Len * 0.50f));
                wing2R.transform.localEulerAngles = new Vector3(0f, 0f, wingAngle);
                MeshHelper.CreateBox("Leaflets2_R", wing2R.transform,
                    Vector3.zero, new Vector3(frondWidth * 0.38f, 0.012f, seg2Len * 0.88f), _mats.PalmFrond, false);
            }
        }

        #endregion

        #region Campus Shade Trees

        /// <summary>
        /// Botanical Santa Cruz campus shade tree (Ficus benjamina / Toborochi / Tajibo):
        /// Flared root buttresses, multi-branching boughs, and hierarchical multi-tiered organic canopy.
        /// </summary>
        public void BuildCampusShadeTree(Transform parent, Vector3 basePos, float height, float crownRadius)
        {
            GameObject tree = MeshHelper.CreateGroup("CampusShadeTree", parent, basePos);
            float trunkH = height * 0.42f;

            // 1. Flared root buttresses at ground level
            for (int r = 0; r < 4; r++)
            {
                float rAngle = (r * 90f + 15f) * Mathf.Deg2Rad;
                Vector3 rootDir = new Vector3(Mathf.Cos(rAngle) * 0.45f, 0.12f, Mathf.Sin(rAngle) * 0.45f);
                MeshHelper.CreateBox($"Buttress_{r}", tree.transform,
                    rootDir, new Vector3(0.18f, 0.24f, 0.45f), _mats.TreeTrunk, false);
            }

            // 2. Main trunk cylinder
            MeshHelper.CreateCylinder("Trunk", tree.transform,
                new Vector3(0f, trunkH * 0.5f, 0f), new Vector3(0.55f, trunkH * 0.5f, 0.55f), _mats.TreeTrunk);

            // 3. Primary branching boughs (4 major structural limbs)
            for (int b = 0; b < 4; b++)
            {
                float bAngle = (b * 90f + b * 18f) * Mathf.Deg2Rad;
                Vector3 bEnd = new Vector3(Mathf.Cos(bAngle) * crownRadius * 0.65f, trunkH + 1.2f, Mathf.Sin(bAngle) * crownRadius * 0.65f);
                Vector3 bCenter = (new Vector3(0f, trunkH, 0f) + bEnd) * 0.5f;

                GameObject branch = MeshHelper.CreateCylinder($"Branch_{b}", tree.transform,
                    bCenter, new Vector3(0.24f, 0.85f, 0.24f), _mats.TreeTrunk);
                branch.transform.LookAt(tree.transform.position + bEnd);

                // Secondary sub-branch extending further out into canopy
                Vector3 subEnd = bEnd + new Vector3(Mathf.Cos(bAngle + 0.4f) * crownRadius * 0.35f, 0.8f, Mathf.Sin(bAngle + 0.4f) * crownRadius * 0.35f);
                Vector3 subCenter = (bEnd + subEnd) * 0.5f;
                GameObject subBranch = MeshHelper.CreateCylinder($"SubBranch_{b}", tree.transform,
                    subCenter, new Vector3(0.14f, 0.55f, 0.14f), _mats.TreeTrunk);
                subBranch.transform.LookAt(tree.transform.position + subEnd);
            }

            // 4. Hierarchical multi-scale canopy puffs with natural leaf volume distribution
            Vector3[] canopyPuffs =
            {
                // Central lower core
                new Vector3(0f, trunkH + crownRadius * 0.65f, 0f),
                // Outer ring lower/mid
                new Vector3(crownRadius * 0.70f, trunkH + crownRadius * 0.45f, crownRadius * 0.30f),
                new Vector3(-crownRadius * 0.65f, trunkH + crownRadius * 0.50f, -crownRadius * 0.35f),
                new Vector3(0.30f, trunkH + crownRadius * 0.42f, crownRadius * 0.75f),
                new Vector3(-0.35f, trunkH + crownRadius * 0.48f, -crownRadius * 0.70f),
                // Mid-tier offset clusters
                new Vector3(crownRadius * 0.45f, trunkH + crownRadius * 0.80f, -crownRadius * 0.40f),
                new Vector3(-crownRadius * 0.40f, trunkH + crownRadius * 0.82f, crownRadius * 0.45f),
                new Vector3(-crownRadius * 0.55f, trunkH + crownRadius * 0.75f, 0.10f),
                new Vector3(crownRadius * 0.55f, trunkH + crownRadius * 0.72f, -0.15f),
                // Upper crown dome
                new Vector3(0.15f, trunkH + crownRadius * 1.10f, 0.10f),
                new Vector3(-0.15f, trunkH + crownRadius * 1.05f, -0.12f),
                new Vector3(0f, trunkH + crownRadius * 1.25f, 0f)
            };

            float[] scales = { 1.25f, 1.05f, 1.00f, 0.98f, 0.95f, 0.92f, 0.90f, 0.88f, 0.86f, 0.85f, 0.82f, 0.75f };

            for (int i = 0; i < canopyPuffs.Length; i++)
            {
                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = $"LeafCluster_{i}";
                puff.transform.SetParent(tree.transform, false);
                puff.transform.localPosition = canopyPuffs[i];

                float s = crownRadius * scales[i];
                // Slightly flattened organic ellipsoid
                puff.transform.localScale = new Vector3(s * 1.45f, s * 0.88f, s * 1.45f);

                // Alternating tone creates depth and light-filtration
                puff.GetComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? _mats.FoliageGreen : _mats.FoliageDark;
            }
        }

        #endregion

        #region Garden Bushes & Manicured Hedges

        /// <summary>
        /// Builds an ornamental tropical shrub / garden bush:
        /// Style 0: Lush Green Ficus mound (FoliageGreen)
        /// Style 1: Variegated Gold/Green Croton (GardenBushVariegated)
        /// Style 2: Flowering Ixora / Bougainvillea (GardenBushFlowering)
        /// </summary>
        public void BuildGardenBush(Transform parent, Vector3 pos, float radius, float height, int style = 0)
        {
            GameObject bush = MeshHelper.CreateGroup("GardenBush", parent, pos);

            Material mat;
            switch (style)
            {
                case 1: mat = _mats.GardenBushVariegated; break;
                case 2: mat = _mats.GardenBushFlowering; break;
                default: mat = _mats.FoliageGreen; break;
            }

            // Central core mound
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "BushCore";
            core.transform.SetParent(bush.transform, false);
            core.transform.localPosition = new Vector3(0f, height * 0.45f, 0f);
            core.transform.localScale = new Vector3(radius * 1.6f, height * 0.90f, radius * 1.6f);
            core.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // 4 Surrounding organic satellite mounds
            for (int p = 0; p < 4; p++)
            {
                float angle = p * 90f * Mathf.Deg2Rad;
                Vector3 puffPos = new Vector3(Mathf.Cos(angle) * radius * 0.45f, height * 0.38f, Mathf.Sin(angle) * radius * 0.45f);

                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = $"BushPuff_{p}";
                puff.transform.SetParent(bush.transform, false);
                puff.transform.localPosition = puffPos;
                puff.transform.localScale = new Vector3(radius * 1.15f, height * 0.75f, radius * 1.15f);
                puff.GetComponent<MeshRenderer>().sharedMaterial = (p % 2 == 0) ? mat : _mats.FoliageDark;
            }

            // Lower small stem
            MeshHelper.CreateCylinder("Stem", bush.transform,
                new Vector3(0f, height * 0.15f, 0f), new Vector3(0.08f, height * 0.15f, 0.08f), _mats.TreeTrunk, false);
        }

        /// <summary>
        /// Builds a manicured trimmed hedge along a linear boundary (walkways, plaza curbs, building foundations).
        /// </summary>
        public void BuildGardenHedge(Transform parent, Vector3 startPos, Vector3 endPos, float height, float width, Material mat = null)
        {
            if (mat == null) mat = _mats.FoliageDark;

            Vector3 delta = endPos - startPos;
            float length = delta.magnitude;
            if (length < 0.1f) return;

            Vector3 center = (startPos + endPos) * 0.5f + new Vector3(0f, height * 0.5f, 0f);
            Quaternion rot = Quaternion.LookRotation(delta.normalized);

            GameObject hedge = MeshHelper.CreateGroup("GardenHedge", parent, center);
            hedge.transform.rotation = rot;

            // Main hedge body
            MeshHelper.CreateBox("HedgeBody", hedge.transform,
                Vector3.zero, new Vector3(width, height, length), mat);

            // Bevelled manicured top cap
            MeshHelper.CreateBox("HedgeTopCap", hedge.transform,
                new Vector3(0f, height * 0.50f, 0f), new Vector3(width * 0.85f, 0.06f, length), _mats.FoliageGreen, false);
        }

        #endregion

        #region 3D Grass Tufts

        /// <summary>
        /// Builds an organic 3D grass tuft clump composed of interlocking crossed blades.
        /// Breaks up the harsh geometric boundary between concrete/brick paving and grass lawns.
        /// </summary>
        public void BuildGrassTuft(Transform parent, Vector3 pos, float scale = 1.0f)
        {
            GameObject tuft = MeshHelper.CreateGroup("GrassTuft", parent, pos);

            float bladeH = 0.22f * scale;
            float bladeW = 0.20f * scale;
            float bladeT = 0.015f * scale;

            float[] bladeAngles = { 0f, 45f, 90f, 135f };
            for (int i = 0; i < bladeAngles.Length; i++)
            {
                GameObject bladeGroup = MeshHelper.CreateGroup($"BladeGroup_{i}", tuft.transform, new Vector3(0f, bladeH * 0.5f, 0f));
                bladeGroup.transform.localEulerAngles = new Vector3(0f, bladeAngles[i], (i % 2 == 0) ? 6f : -6f);

                MeshHelper.CreateBox($"Blade_{i}", bladeGroup.transform,
                    Vector3.zero, new Vector3(bladeW, bladeH, bladeT), _mats.GrassGreen, false);
            }
        }

        /// <summary>
        /// Distributes 3D grass tufts along a linear border (e.g. curb edge or walkway boundary).
        /// </summary>
        public void BuildGrassBorder(Transform parent, Vector3 startPos, Vector3 endPos, int count, float spread = 0.25f)
        {
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Mathf.Max(1, count - 1);
                Vector3 baseP = Vector3.Lerp(startPos, endPos, t);
                // Slight pseudo-random jitter
                float jitter = (Mathf.Sin(i * 12.3f) - 0.5f) * spread;
                Vector3 pos = baseP + new Vector3(jitter, 0f, jitter * 0.5f);
                float s = 0.8f + Mathf.Abs(Mathf.Cos(i * 7.1f)) * 0.4f;

                BuildGrassTuft(parent, pos, s);
            }
        }

        #endregion
    }
}
