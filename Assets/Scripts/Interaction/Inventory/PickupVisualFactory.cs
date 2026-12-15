using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Builds detailed, realistic-scale 3D procedural models (beveled casings, domed cylinders,
    /// transparent glass chambers, emissive OLED screens, and PBR URP materials) for all
    /// collectable world pickups.
    /// </summary>
    public static class PickupVisualFactory
    {
        public static GameObject CreateVisualForItem(string itemId, Transform parent)
        {
            string id = (itemId ?? string.Empty).ToLowerInvariant();
            if (id.Contains("encendedor")) return CreateLighter(parent);
            if (id.Contains("material")) return CreateFuelCanister(parent);
            if (id.Contains("tranquilizante")) return CreateTranquilizerSyringe(parent);
            if (id.Contains("llave_regente")) return CreateMasterKey(parent);
            if (id.Contains("celular")) return CreateSmartphone(parent);
            if (id.Contains("linterna")) return CreateFlashlight(parent);
            if (id.Contains("llaves_vehiculo")) return CreateCarKeyFob(parent);
            return CreateGenericCrate(parent);
        }

        private static GameObject CreateLighter(Transform parent)
        {
            var root = new GameObject("Visual_Encendedor");
            if (parent != null) root.transform.SetParent(parent, false);

            var chrome = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.80f, 0.83f, 0.87f), 0.92f, 0.84f, "Metal008_AmbientCG");
            var brass = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.86f, 0.68f, 0.24f), 0.90f, 0.78f);
            var darkSteel = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.18f, 0.20f, 0.22f), 0.85f, 0.55f);
            var flameMat = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(1.0f, 0.58f, 0.14f), 0f, 0.9f, emission: new Color(1.0f, 0.52f, 0.10f) * 2.6f);

            // Lower Zippo body
            var bodyMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.14f, 0.065f, 0.16f, 0.014f, 3, "ZippoBody", 0.006f);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "LowerCase", bodyMesh, new Vector3(0f, 0.08f, 0f), Quaternion.identity, chrome);

            // Side hinge
            var hingeMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.011f, 0.042f, 0.002f, 10, 1, "Hinge");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Hinge", hingeMesh, new Vector3(-0.072f, 0.145f, 0f), Quaternion.identity, chrome);

            // Hinged open lid
            var lidMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.14f, 0.065f, 0.065f, 0.014f, 3, "ZippoLid", 0.005f);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "OpenLid", lidMesh, new Vector3(-0.105f, 0.205f, 0f), Quaternion.Euler(0f, 0f, 112f), chrome);

            // Chimney windscreen & striker wheel
            var chimneyMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.055f, 0.042f, 0.055f, 0.006f, 2, "Chimney");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Chimney", chimneyMesh, new Vector3(0.01f, 0.182f, 0f), Quaternion.identity, brass);

            var wheelMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.016f, 0.012f, 0.001f, 14, 1, "FlintWheel");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "FlintWheel", wheelMesh, new Vector3(0.05f, 0.18f, -0.006f), Quaternion.Euler(90f, 0f, 0f), darkSteel);

            // Tiny pilot flame tip
            var flameMesh = ProceduralPropMeshUtility.CreateConeMesh(0.016f, 0.002f, 0.052f, 10, "PilotFlame");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "PilotFlame", flameMesh, new Vector3(0.006f, 0.205f, 0f), Quaternion.identity, flameMat);

            return root;
        }

        private static GameObject CreateFuelCanister(Transform parent)
        {
            var root = new GameObject("Visual_MaterialMision");
            if (parent != null) root.transform.SetParent(parent, false);

            var redPlastic = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.84f, 0.12f, 0.10f), 0.08f, 0.50f);
            var yellowCap = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.95f, 0.78f, 0.10f), 0.05f, 0.55f);
            var darkTrim = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.14f, 0.15f, 0.16f), 0.15f, 0.40f);

            // Main contoured jerrycan body
            var bodyMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.28f, 0.16f, 0.34f, 0.03f, 4, "CanisterBody", 0.018f);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Body", bodyMesh, new Vector3(0f, 0.17f, 0f), Quaternion.identity, redPlastic);

            // Side reinforcement ribs
            var ribMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.20f, 0.172f, 0.025f, 0.006f, 2, "CanisterRib");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Rib_Bot", ribMesh, new Vector3(0f, 0.09f, 0f), Quaternion.identity, redPlastic);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Rib_Top", ribMesh, new Vector3(0f, 0.23f, 0f), Quaternion.identity, redPlastic);

            // Top molded carry handle
            var handleBar = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.16f, 0.045f, 0.032f, 0.01f, 2, "HandleBar");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "HandleBar", handleBar, new Vector3(-0.04f, 0.37f, 0f), Quaternion.identity, redPlastic);
            var postMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.018f, 0.045f, 0.002f, 10, 1, "HandlePost");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "HandlePost_L", postMesh, new Vector3(-0.105f, 0.325f, 0f), Quaternion.identity, redPlastic);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "HandlePost_R", postMesh, new Vector3(0.025f, 0.325f, 0f), Quaternion.identity, redPlastic);

            // Angled yellow spout & cap
            var spoutMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.026f, 0.055f, 0.010f, 14, 2, "SpoutCap");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "SpoutCap", spoutMesh, new Vector3(0.095f, 0.33f, 0f), Quaternion.Euler(0f, 0f, -22f), yellowCap);

            // Hazard warning decal texture on front and back faces
            var labelMat = ProceduralPropMeshUtility.MakePbrMaterial(Color.white, 0.02f, 0.35f);
            labelMat.mainTexture = CreateHazardLabelTexture();
            if (labelMat.HasProperty("_BaseMap")) labelMat.SetTexture("_BaseMap", labelMat.mainTexture);
            ProceduralPropMeshUtility.CreatePrimitivePart(
                root.transform, "HazardLabel_Front", PrimitiveType.Quad,
                new Vector3(0f, 0.16f, 0.082f), new Vector3(0.16f, 0.09f, 1f), Quaternion.Euler(0f, 180f, 0f), labelMat);
            ProceduralPropMeshUtility.CreatePrimitivePart(
                root.transform, "HazardLabel_Back", PrimitiveType.Quad,
                new Vector3(0f, 0.16f, -0.082f), new Vector3(0.16f, 0.09f, 1f), Quaternion.identity, labelMat);

            // Rubber base pad
            var baseMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.27f, 0.15f, 0.018f, 0.028f, 3, "CanisterBase");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "BasePad", baseMesh, new Vector3(0f, 0.009f, 0f), Quaternion.identity, darkTrim);

            return root;
        }

        private static GameObject CreateTranquilizerSyringe(Transform parent)
        {
            var root = new GameObject("Visual_Tranquilizante");
            if (parent != null) root.transform.SetParent(parent, false);

            var aluminum = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.76f, 0.80f, 0.84f), 0.90f, 0.78f, "Metal008_AmbientCG");
            var glassMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.82f, 0.96f, 1.0f, 0.35f), 0.1f, 0.95f, transparent: true);
            var serumMat = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(0.10f, 0.88f, 0.95f), 0f, 0.9f, emission: new Color(0.10f, 0.85f, 0.96f) * 1.9f);
            var needleMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.92f, 0.94f, 0.96f), 0.95f, 0.92f);
            var finMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.90f, 0.25f, 0.15f), 0.15f, 0.55f);

            // Pivot tilted slightly for silhouette readability on ground
            var holder = new GameObject("DartPivot");
            holder.transform.SetParent(root.transform, false);
            holder.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            holder.transform.localRotation = Quaternion.Euler(90f, 18f, 0f);

            // Inner glowing cyan serum core
            var serumMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.020f, 0.16f, 0.005f, 16, 2, "SerumCore");
            ProceduralPropMeshUtility.CreateMeshPart(holder.transform, "SerumCore", serumMesh, new Vector3(0f, -0.07f, 0f), Quaternion.identity, serumMat);

            // Outer transparent glass barrel
            var glassMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.028f, 0.19f, 0.008f, 18, 2, "GlassChamber");
            ProceduralPropMeshUtility.CreateMeshPart(holder.transform, "GlassChamber", glassMesh, new Vector3(0f, -0.085f, 0f), Quaternion.identity, glassMat);

            // Front & rear aluminum collars
            var collarMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.032f, 0.028f, 0.003f, 16, 1, "Collar");
            ProceduralPropMeshUtility.CreateMeshPart(holder.transform, "Collar_Front", collarMesh, new Vector3(0f, 0.10f, 0f), Quaternion.identity, aluminum);
            ProceduralPropMeshUtility.CreateMeshPart(holder.transform, "Collar_Rear", collarMesh, new Vector3(0f, -0.11f, 0f), Quaternion.identity, aluminum);

            // Plunger rod & thumb ring
            var rodMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.008f, 0.065f, 0.002f, 10, 1, "PlungerRod");
            ProceduralPropMeshUtility.CreateMeshPart(holder.transform, "PlungerRod", rodMesh, new Vector3(0f, -0.175f, 0f), Quaternion.identity, aluminum);

            // Stabilizer fins (4x)
            var finMesh = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.005f, 0.055f, 0.038f), 0.0015f, "DartFin");
            for (int i = 0; i < 4; i++)
            {
                ProceduralPropMeshUtility.CreateMeshPart(
                    holder.transform, $"Fin_{i}", finMesh,
                    new Vector3(0f, -0.15f, 0f), Quaternion.Euler(0f, i * 90f, 0f), finMat);
            }

            // Sharp tapered needle
            var needleMesh = ProceduralPropMeshUtility.CreateConeMesh(0.005f, 0.0008f, 0.095f, 10, "Needle");
            ProceduralPropMeshUtility.CreateMeshPart(holder.transform, "Needle", needleMesh, new Vector3(0f, 0.128f, 0f), Quaternion.identity, needleMat);

            return root;
        }

        private static GameObject CreateMasterKey(Transform parent)
        {
            var root = new GameObject("Visual_LlaveRegente");
            if (parent != null) root.transform.SetParent(parent, false);

            var brass = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.88f, 0.68f, 0.22f), 0.92f, 0.80f, "Metal045A_AmbientCG");
            var tagRed = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.78f, 0.14f, 0.12f), 0.1f, 0.45f);
            var steelRing = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.78f, 0.80f, 0.83f), 0.9f, 0.85f);

            var pivot = new GameObject("KeyPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            pivot.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);

            // Ornate bow (oval ring made from 4 rounded segments)
            var bowMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.11f, 0.09f, 0.018f, 0.035f, 4, "KeyBow", 0.004f);
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Bow", bowMesh, new Vector3(-0.08f, 0f, 0f), Quaternion.identity, brass);

            // Collar rings & shaft
            var shaftMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.012f, 0.20f, 0.004f, 12, 2, "KeyShaft");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Shaft", shaftMesh, new Vector3(-0.02f, 0f, 0f), Quaternion.Euler(0f, 0f, -90f), brass);

            // Key teeth (bitting)
            var tooth1 = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.018f, 0.012f, 0.042f), 0.002f, "Tooth1");
            var tooth2 = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.014f, 0.012f, 0.028f), 0.002f, "Tooth2");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Tooth_A", tooth1, new Vector3(0.155f, 0f, -0.024f), Quaternion.identity, brass);
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Tooth_B", tooth2, new Vector3(0.130f, 0f, -0.017f), Quaternion.identity, brass);
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Tooth_C", tooth1, new Vector3(0.105f, 0f, -0.022f), Quaternion.identity, brass);

            // Red hanging tag + ring
            var ringMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.025f, 0.006f, 0.001f, 16, 1, "KeyRing");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "KeyRing", ringMesh, new Vector3(-0.145f, 0.002f, 0f), Quaternion.identity, steelRing);

            var tagMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.11f, 0.055f, 0.010f, 0.010f, 3, "RegenteTag", 0.002f);
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Tag", tagMesh, new Vector3(-0.21f, 0.002f, 0.02f), Quaternion.Euler(0f, -22f, 0f), tagRed);

            return root;
        }

        private static GameObject CreateSmartphone(Transform parent)
        {
            var root = new GameObject("Visual_Celular");
            if (parent != null) root.transform.SetParent(parent, false);

            var titanium = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.24f, 0.26f, 0.30f), 0.85f, 0.75f, "Metal008_AmbientCG");
            var screenMat = ProceduralPropMeshUtility.MakePbrMaterial(
                Color.white, 0.05f, 0.92f, emission: new Color(0.32f, 0.56f, 0.88f) * 0.95f);
            Texture2D screenTex = CreatePhoneScreenTexture();
            screenMat.mainTexture = screenTex;
            if (screenMat.HasProperty("_BaseMap")) screenMat.SetTexture("_BaseMap", screenTex);
            if (screenMat.HasProperty("_EmissionMap")) screenMat.SetTexture("_EmissionMap", screenTex);

            var lensMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.05f, 0.06f, 0.08f), 0.4f, 0.96f);

            // Sleek beveled phone chassis
            var chassisMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.15f, 0.29f, 0.022f, 0.018f, 4, "PhoneChassis", 0.004f);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Chassis", chassisMesh, new Vector3(0f, 0.014f, 0f), Quaternion.identity, titanium);

            // OLED Screen face
            ProceduralPropMeshUtility.CreatePrimitivePart(
                root.transform, "OLED_Screen", PrimitiveType.Quad,
                new Vector3(0f, 0.026f, 0f), new Vector3(0.132f, 0.265f, 1f), Quaternion.Euler(90f, 0f, 0f), screenMat);

            // Side power/volume buttons
            var btnMesh = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.008f, 0.008f, 0.032f), 0.002f, "SideButton");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "PowerBtn", btnMesh, new Vector3(0.077f, 0.014f, 0.04f), Quaternion.identity, lensMat);

            return root;
        }

        private static GameObject CreateFlashlight(Transform parent)
        {
            var root = new GameObject("Visual_Linterna");
            if (parent != null) root.transform.SetParent(parent, false);

            var blackAnodized = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.14f, 0.15f, 0.17f), 0.78f, 0.62f, "Metal008_AmbientCG");
            var gripTrim = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.22f, 0.23f, 0.25f), 0.35f, 0.35f);
            var orangeBtn = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.95f, 0.42f, 0.08f), 0.1f, 0.55f);
            var lensMat = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(1.0f, 0.96f, 0.80f), 0.1f, 0.95f, emission: new Color(1.0f, 0.94f, 0.75f) * 2.1f);

            var pivot = new GameObject("TorchPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.048f, 0f);
            pivot.transform.localRotation = Quaternion.Euler(90f, 15f, 0f);

            // Handle tube
            var handleMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.030f, 0.20f, 0.006f, 18, 2, "TorchHandle");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Handle", handleMesh, new Vector3(0f, -0.10f, 0f), Quaternion.identity, blackAnodized);

            // Knurled grip sleeve
            var gripMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.033f, 0.11f, 0.004f, 16, 1, "TorchGrip");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "GripSleeve", gripMesh, new Vector3(0f, -0.07f, 0f), Quaternion.identity, gripTrim);

            // Flared tactical head
            var headMesh = ProceduralPropMeshUtility.CreateConeMesh(0.034f, 0.052f, 0.085f, 20, "TorchHead");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Head", headMesh, new Vector3(0f, 0.095f, 0f), Quaternion.identity, blackAnodized);

            // Glowing front lens disc
            var lensMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.045f, 0.008f, 0.004f, 18, 2, "TorchLens");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Lens", lensMesh, new Vector3(0f, 0.175f, 0f), Quaternion.identity, lensMat);

            // Side power switch
            var btnMesh = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.016f, 0.026f, 0.014f), 0.003f, "TorchBtn");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "PowerSwitch", btnMesh, new Vector3(0f, 0.065f, 0.034f), Quaternion.identity, orangeBtn);

            return root;
        }

        private static GameObject CreateCarKeyFob(Transform parent)
        {
            var root = new GameObject("Visual_LlavesVehiculo");
            if (parent != null) root.transform.SetParent(parent, false);

            var polymer = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.12f, 0.13f, 0.15f), 0.15f, 0.45f);
            var chrome = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.84f, 0.86f, 0.89f), 0.92f, 0.88f);
            var btnGray = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.32f, 0.34f, 0.38f), 0.2f, 0.5f);
            var ledRed = ProceduralPropMeshUtility.MakePbrMaterial(Color.red, 0f, 0.9f, emission: Color.red * 1.8f);

            var pivot = new GameObject("FobPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.018f, 0f);
            pivot.transform.localRotation = Quaternion.Euler(0f, -20f, 0f);

            // Fob body
            var fobMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.078f, 0.13f, 0.026f, 0.022f, 4, "KeyFobBody", 0.005f);
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "FobBody", fobMesh, Vector3.zero, Quaternion.identity, polymer);

            // 3 tactile buttons
            var btnMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.044f, 0.022f, 0.008f, 0.005f, 2, "FobBtn");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Btn_Lock", btnMesh, new Vector3(0f, 0.014f, 0.025f), Quaternion.identity, btnGray);
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Btn_Unlock", btnMesh, new Vector3(0f, 0.014f, -0.003f), Quaternion.identity, btnGray);
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Btn_Panic", btnMesh, new Vector3(0f, 0.014f, -0.031f), Quaternion.identity, btnGray);

            // Status LED
            var ledMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.005f, 0.005f, 0.002f, 10, 1, "FobLed");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Led", ledMesh, new Vector3(0f, 0.013f, 0.049f), Quaternion.identity, ledRed);

            // Metallic key blade + keyring
            var bladeMesh = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.016f, 0.005f, 0.095f), 0.001f, "KeyBlade");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Blade", bladeMesh, new Vector3(0.012f, 0f, 0.105f), Quaternion.identity, chrome);

            var ringMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.024f, 0.006f, 0.001f, 16, 1, "KeyRing");
            ProceduralPropMeshUtility.CreateMeshPart(pivot.transform, "Ring", ringMesh, new Vector3(0f, 0f, -0.082f), Quaternion.identity, chrome);

            return root;
        }

        private static GameObject CreateGenericCrate(Transform parent)
        {
            var root = new GameObject("Visual_GenericItem");
            if (parent != null) root.transform.SetParent(parent, false);
            var mat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.45f, 0.48f, 0.52f), 0.3f, 0.5f);
            var mesh = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.24f, 0.18f, 0.24f), 0.018f, "GenericItem");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Body", mesh, new Vector3(0f, 0.09f, 0f), Quaternion.identity, mat);
            return root;
        }

        private static Texture2D CreateHazardLabelTexture()
        {
            var tex = new Texture2D(128, 64, TextureFormat.RGBA32, false);
            Color yellow = new Color(0.96f, 0.78f, 0.08f, 1f);
            Color black = new Color(0.10f, 0.10f, 0.11f, 1f);
            Color red = new Color(0.86f, 0.14f, 0.10f, 1f);

            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    bool border = x < 5 || x >= 123 || y < 5 || y >= 59;
                    bool stripe = y >= 44 && ((x + y) / 10) % 2 == 0;
                    bool diamond = Mathf.Abs(x - 64) + Mathf.Abs(y - 24) < 18;
                    tex.SetPixel(x, y, border || stripe ? black : (diamond ? red : yellow));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreatePhoneScreenTexture()
        {
            var tex = new Texture2D(64, 128, TextureFormat.RGBA32, false);
            Color bgTop = new Color(0.08f, 0.14f, 0.26f, 1f);
            Color bgBot = new Color(0.04f, 0.07f, 0.14f, 1f);
            Color cyan = new Color(0.25f, 0.82f, 1.0f, 1f);
            Color white = new Color(0.95f, 0.97f, 1.0f, 1f);
            Color alert = new Color(0.95f, 0.25f, 0.20f, 1f);

            for (int y = 0; y < 128; y++)
            {
                float t = y / 127f;
                Color baseCol = Color.Lerp(bgBot, bgTop, t);
                for (int x = 0; x < 64; x++)
                {
                    Color c = baseCol;
                    // Status bar & battery
                    if (y >= 116 && y <= 122 && x >= 44 && x <= 57) c = cyan;
                    // Clock block
                    if (y >= 88 && y <= 104 && x >= 14 && x <= 50 && (x < 28 || x > 36)) c = white;
                    // Notification banner
                    if (y >= 46 && y <= 70 && x >= 8 && x <= 56) c = (x < 16 ? alert : new Color(0.16f, 0.24f, 0.38f, 1f));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
