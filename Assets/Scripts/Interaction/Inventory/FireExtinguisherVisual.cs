using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Builds a detailed, realistic-scale (0.58 m tall) portable fire extinguisher 3D model
    /// (domed red cylinder, rubber base ring, instruction label, brass valve, safety pin,
    /// pressure gauge, curved rubber hose, and flared horn nozzle) usable as both a world pickup and tool.
    /// </summary>
    public static class FireExtinguisherVisual
    {
        public static GameObject CreateModel(Transform parent, string name, out Transform nozzleTip, bool withPhysicsColliders = false)
        {
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);

            var redMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.84f, 0.11f, 0.09f), 0.32f, 0.62f);
            var rubberMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.10f, 0.11f, 0.12f), 0.08f, 0.38f);
            var brassMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.86f, 0.68f, 0.24f), 0.90f, 0.78f, "Metal045A_AmbientCG");
            var steelMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.76f, 0.78f, 0.82f), 0.88f, 0.78f, "Metal008_AmbientCG");
            var pinYellow = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.95f, 0.82f, 0.12f), 0.1f, 0.5f);

            var gaugeMat = ProceduralPropMeshUtility.MakePbrMaterial(Color.white, 0.05f, 0.4f);
            gaugeMat.mainTexture = CreateGaugeTexture();
            if (gaugeMat.HasProperty("_BaseMap")) gaugeMat.SetTexture("_BaseMap", gaugeMat.mainTexture);

            var labelMat = ProceduralPropMeshUtility.MakePbrMaterial(Color.white, 0.05f, 0.35f);
            labelMat.mainTexture = CreateLabelTexture();
            if (labelMat.HasProperty("_BaseMap")) labelMat.SetTexture("_BaseMap", labelMat.mainTexture);

            // 1. Protective black rubber base skirt
            var baseMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.088f, 0.038f, 0.004f, 20, 1, "ExtBase");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "BaseSkirt", baseMesh, Vector3.zero, Quaternion.identity, rubberMat, false);

            // 2. Main domed cylinder red tank (0.082m radius -> ~16.4cm diameter, 0.44m tall)
            var tankMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.082f, 0.36f, 0.065f, 22, 5, "ExtTank");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Tank", tankMesh, new Vector3(0f, 0.032f, 0f), Quaternion.identity, redMat, withPhysicsColliders);

            // 3. Instruction front decal
            ProceduralPropMeshUtility.CreatePrimitivePart(
                root.transform, "InstructionLabel", PrimitiveType.Quad,
                new Vector3(0f, 0.23f, 0.083f), new Vector3(0.095f, 0.16f, 1f), Quaternion.Euler(0f, 180f, 0f), labelMat);

            // 4. Brass valve neck & collar
            var neckMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.026f, 0.048f, 0.004f, 14, 1, "ValveNeck");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "ValveCollar", neckMesh, new Vector3(0f, 0.45f, 0f), Quaternion.identity, brassMat);

            // 5. Carry & squeeze levers
            var lowerHandle = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.022f, 0.016f, 0.11f), 0.003f, "CarryHandle");
            var upperLever = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.024f, 0.015f, 0.12f), 0.003f, "TriggerLever");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "CarryHandle", lowerHandle, new Vector3(0f, 0.495f, -0.042f), Quaternion.identity, rubberMat);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Handle", upperLever, new Vector3(0f, 0.532f, -0.046f), Quaternion.Euler(-16f, 0f, 0f), steelMat);

            // 6. Safety pin ring
            var pinMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.016f, 0.006f, 0.001f, 14, 1, "SafetyPin");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "SafetyPin", pinMesh, new Vector3(-0.024f, 0.505f, -0.01f), Quaternion.Euler(0f, 0f, 90f), pinYellow);

            // 7. Pressure gauge facing user
            var gaugeHousing = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.018f, 0.014f, 0.002f, 14, 1, "GaugeHousing");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Gauge", gaugeHousing, new Vector3(0.028f, 0.48f, 0.016f), Quaternion.Euler(90f, 35f, 0f), brassMat);
            ProceduralPropMeshUtility.CreatePrimitivePart(
                root.transform, "GaugeDial", PrimitiveType.Quad,
                new Vector3(0.036f, 0.48f, 0.028f), new Vector3(0.026f, 0.026f, 1f), Quaternion.Euler(0f, 215f, 0f), gaugeMat);

            // 8. Curved flexible rubber hose + flared discharge horn
            Vector3[] hosePts =
            {
                new Vector3(0.022f, 0.475f, 0.012f),
                new Vector3(0.088f, 0.455f, 0.035f),
                new Vector3(0.105f, 0.365f, 0.075f),
                new Vector3(0.075f, 0.315f, 0.135f),
                new Vector3(0.055f, 0.340f, 0.185f)
            };
            var hoseMesh = ProceduralPropMeshUtility.CreateCurvedTubeMesh(hosePts, 0.013f, 10, "ExtinguisherHose");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Hose", hoseMesh, Vector3.zero, Quaternion.identity, rubberMat);

            var hornMesh = ProceduralPropMeshUtility.CreateConeMesh(0.016f, 0.038f, 0.11f, 16, "NozzleHorn");
            var nozzle = ProceduralPropMeshUtility.CreateMeshPart(
                root.transform, "NozzleHorn", hornMesh,
                new Vector3(0.055f, 0.340f, 0.185f), Quaternion.Euler(78f, -10f, 0f), rubberMat);

            var tipGo = new GameObject("NozzleTip");
            tipGo.transform.SetParent(nozzle.transform, false);
            tipGo.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            tipGo.transform.localRotation = Quaternion.Euler(-78f, 0f, 0f);
            nozzleTip = tipGo.transform;

            return root;
        }

        private static Texture2D CreateGaugeTexture()
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = x - 16f, dy = y - 16f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = Color.white;
                    if (dist > 13f) c = Color.black;
                    else if (dist > 8f && dy > 2f && Mathf.Abs(dx) < 6f) c = new Color(0.15f, 0.80f, 0.25f, 1f);
                    else if (dist > 8f && dy > 0f) c = new Color(0.88f, 0.18f, 0.14f, 1f);
                    if (Mathf.Abs(dx) < 1.3f && dy >= 0f && dy < 11f) c = Color.black;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateLabelTexture()
        {
            var tex = new Texture2D(64, 128, TextureFormat.RGBA32, false);
            Color white = new Color(0.95f, 0.95f, 0.94f, 1f);
            Color red = new Color(0.84f, 0.12f, 0.10f, 1f);
            Color yellow = new Color(0.95f, 0.78f, 0.12f, 1f);
            Color black = new Color(0.12f, 0.12f, 0.13f, 1f);

            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color c = white;
                    if (y > 96) c = yellow;
                    else if (y > 76 && x >= 10 && x <= 54) c = red;
                    else if (y > 20 && y < 64 && y % 12 < 5 && x >= 8 && x <= 56) c = black;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
