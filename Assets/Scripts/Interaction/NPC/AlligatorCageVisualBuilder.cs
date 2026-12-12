using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Builds a realistic, sturdy steel-barred enclosure cage with a low concrete curb,
    /// overhead security bars, warning sign, hinged front gate, solid colliders,
    /// and a carving NavMeshObstacle on the gate.
    /// </summary>
    public static class AlligatorCageVisualBuilder
    {
        public static AlligatorCageController CreateCage(
            Transform parent,
            Vector3 worldPos,
            Quaternion worldRot,
            string name = "AlligatorCage_Campus")
        {
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = worldPos;
            root.transform.rotation = worldRot;

            const float width = 6.0f;
            const float depth = 5.0f;
            const float height = 2.35f;
            const float gateWidth = 2.1f;
            float hw = width * 0.5f;   // 3.0
            float hd = depth * 0.5f;   // 2.5
            float ghw = gateWidth * 0.5f; // 1.05

            var steelMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.16f, 0.18f, 0.21f), 0.78f, 0.58f, "Metal008_AmbientCG");
            var concreteMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.58f, 0.60f, 0.62f), 0.05f, 0.25f, "Concrete014_AmbientCG");
            var hazardMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.92f, 0.72f, 0.10f), 0.12f, 0.5f);
            var signMat = ProceduralPropMeshUtility.MakePbrMaterial(Color.white, 0.04f, 0.35f);
            signMat.mainTexture = CreateWarningSignTexture();
            if (signMat.HasProperty("_BaseMap")) signMat.SetTexture("_BaseMap", signMat.mainTexture);

            // 1. Low concrete perimeter curbs (with open doorway gap on +Z front)
            CreateBox(root.transform, "Curb_Back", new Vector3(0f, 0.11f, -hd), new Vector3(width + 0.16f, 0.22f, 0.22f), concreteMat, true);
            CreateBox(root.transform, "Curb_Left", new Vector3(-hw, 0.11f, 0f), new Vector3(0.22f, 0.22f, depth + 0.16f), concreteMat, true);
            CreateBox(root.transform, "Curb_Right", new Vector3(hw, 0.11f, 0f), new Vector3(0.22f, 0.22f, depth + 0.16f), concreteMat, true);

            float frontWingW = (width - gateWidth) * 0.5f; // 1.95
            float frontWingCenter = ghw + frontWingW * 0.5f;
            CreateBox(root.transform, "Curb_FrontL", new Vector3(-frontWingCenter, 0.11f, hd), new Vector3(frontWingW + 0.16f, 0.22f, 0.22f), concreteMat, true);
            CreateBox(root.transform, "Curb_FrontR", new Vector3(frontWingCenter, 0.11f, hd), new Vector3(frontWingW + 0.16f, 0.22f, 0.22f), concreteMat, true);

            // 2. Corner & gate-frame posts + top beams
            Vector3[] postCoords =
            {
                new Vector3(-hw, 0f, -hd), new Vector3(hw, 0f, -hd),
                new Vector3(-hw, 0f,  hd), new Vector3(hw, 0f,  hd),
                new Vector3(-ghw, 0f, hd), new Vector3(ghw, 0f, hd)
            };
            for (int i = 0; i < postCoords.Length; i++)
            {
                CreateBox(root.transform, $"CornerPost_{i}", postCoords[i] + Vector3.up * (height * 0.5f), new Vector3(0.11f, height, 0.11f), steelMat, false);
            }

            // Top & mid horizontal rails + solid wall colliders (so player & alligator never pass through bars)
            BuildBarredWall(root.transform, "Wall_Back", new Vector3(0f, 0f, -hd), width, height, 0f, steelMat);
            BuildBarredWall(root.transform, "Wall_Left", new Vector3(-hw, 0f, 0f), depth, height, 90f, steelMat);
            BuildBarredWall(root.transform, "Wall_Right", new Vector3(hw, 0f, 0f), depth, height, 90f, steelMat);
            BuildBarredWall(root.transform, "Wall_FrontL", new Vector3(-frontWingCenter, 0f, hd), frontWingW, height, 0f, steelMat);
            BuildBarredWall(root.transform, "Wall_FrontR", new Vector3(frontWingCenter, 0f, hd), frontWingW, height, 0f, steelMat);

            // Top doorway header + overhead security bars + warning sign
            CreateBox(root.transform, "GateHeader", new Vector3(0f, height - 0.05f, hd), new Vector3(gateWidth + 0.12f, 0.12f, 0.12f), steelMat, true);
            for (float z = -hd + 0.55f; z < hd - 0.35f; z += 0.55f)
            {
                CreateBox(root.transform, $"RoofBar_{z:0.0}", new Vector3(0f, height, z), new Vector3(width, 0.045f, 0.045f), steelMat, false);
            }

            CreateBox(root.transform, "SignBacking", new Vector3(0f, height + 0.24f, hd), new Vector3(1.50f, 0.42f, 0.05f), hazardMat, false);
            ProceduralPropMeshUtility.CreatePrimitivePart(
                root.transform, "WarningSign", PrimitiveType.Quad,
                new Vector3(0f, height + 0.24f, hd + 0.03f), new Vector3(1.40f, 0.34f, 1f), Quaternion.Euler(0f, 180f, 0f), signMat);

            // 3. Hinged front gate (pivot at -ghw, +hd)
            var gatePivot = new GameObject("CageGatePivot").transform;
            gatePivot.SetParent(root.transform, false);
            gatePivot.localPosition = new Vector3(-ghw, 0f, hd);

            var gateLeaf = new GameObject("CageGateLeaf");
            gateLeaf.transform.SetParent(gatePivot, false);
            gateLeaf.transform.localPosition = new Vector3(ghw, 0f, 0f);

            // Gate frame + vertical bars + solid collider
            CreateBox(gateLeaf.transform, "GateTopBar", new Vector3(0f, height - 0.16f, 0f), new Vector3(gateWidth - 0.06f, 0.065f, 0.065f), steelMat, false);
            CreateBox(gateLeaf.transform, "GateMidBar", new Vector3(0f, height * 0.48f, 0f), new Vector3(gateWidth - 0.06f, 0.05f, 0.05f), steelMat, false);
            CreateBox(gateLeaf.transform, "GateBotBar", new Vector3(0f, 0.18f, 0f), new Vector3(gateWidth - 0.06f, 0.065f, 0.065f), steelMat, false);
            CreateBox(gateLeaf.transform, "GateSideL", new Vector3(-ghw + 0.05f, height * 0.5f - 0.04f, 0f), new Vector3(0.06f, height - 0.14f, 0.06f), steelMat, false);
            CreateBox(gateLeaf.transform, "GateSideR", new Vector3(ghw - 0.05f, height * 0.5f - 0.04f, 0f), new Vector3(0.06f, height - 0.14f, 0.06f), steelMat, false);
            CreateBox(gateLeaf.transform, "GateLatch", new Vector3(ghw - 0.12f, 1.05f, 0.04f), new Vector3(0.18f, 0.08f, 0.08f), hazardMat, false);

            for (float x = -ghw + 0.24f; x < ghw - 0.18f; x += 0.24f)
            {
                CreateBox(gateLeaf.transform, $"GateBar_{x:0.00}", new Vector3(x, height * 0.5f - 0.04f, 0f), new Vector3(0.032f, height - 0.24f, 0.032f), steelMat, false);
            }

            var gateCol = gateLeaf.AddComponent<BoxCollider>();
            gateCol.center = new Vector3(0f, height * 0.5f - 0.04f, 0f);
            gateCol.size = new Vector3(gateWidth, height - 0.12f, 0.16f);

            var navObs = gateLeaf.AddComponent<NavMeshObstacle>();
            navObs.shape = NavMeshObstacleShape.Box;
            navObs.center = new Vector3(0f, height * 0.5f - 0.04f, 0f);
            navObs.size = new Vector3(gateWidth + 0.15f, height, 0.45f);
            navObs.carving = true;
            navObs.carveOnlyStationary = false;

            var controller = root.AddComponent<AlligatorCageController>();
            controller.BindGate(gatePivot, navObs, new Vector2(hw - 0.35f, hd - 0.35f), -96f);

            var gateInteract = gateLeaf.AddComponent<AlligatorCageGate>();
            gateInteract.Bind(controller);

            return controller;
        }

        private static void BuildBarredWall(Transform parent, string name, Vector3 centerLocal, float length, float height, float rotY, Material steelMat)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = centerLocal;
            wall.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            CreateBox(wall.transform, "RailTop", new Vector3(0f, height - 0.05f, 0f), new Vector3(length, 0.07f, 0.07f), steelMat, false);
            CreateBox(wall.transform, "RailMid", new Vector3(0f, height * 0.50f, 0f), new Vector3(length, 0.055f, 0.055f), steelMat, false);

            float halfL = length * 0.5f;
            for (float x = -halfL + 0.26f; x <= halfL - 0.20f; x += 0.28f)
            {
                CreateBox(wall.transform, $"Bar_{x:0.00}", new Vector3(x, 0.22f + (height - 0.25f) * 0.5f, 0f), new Vector3(0.036f, height - 0.25f, 0.036f), steelMat, false);
            }

            var col = wall.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.size = new Vector3(length, height, 0.16f);
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            return ProceduralPropMeshUtility.CreatePrimitivePart(parent, name, PrimitiveType.Cube, pos, scale, Quaternion.identity, mat, keepCollider);
        }

        private static Texture2D CreateWarningSignTexture()
        {
            var tex = new Texture2D(128, 48, TextureFormat.RGBA32, false);
            Color yellow = new Color(0.95f, 0.78f, 0.10f, 1f);
            Color black = new Color(0.09f, 0.09f, 0.10f, 1f);
            Color red = new Color(0.84f, 0.14f, 0.10f, 1f);

            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    bool border = x < 4 || x >= 124 || y < 4 || y >= 44;
                    bool hazardStripe = (y < 9 || y >= 39) && ((x + y) / 8) % 2 == 0;
                    bool badge = Mathf.Abs(x - 24) + Mathf.Abs(y - 24) < 11;
                    bool textBars = x >= 44 && x <= 114 && (y >= 26 && y <= 32 || y >= 14 && y <= 20) && (x % 9 < 6);
                    Color c = yellow;
                    if (border || hazardStripe || textBars) c = black;
                    else if (badge) c = red;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
