using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Builds detailed, recognizable 3D procedural models for the experimental weapons:
    /// - Portable Flamethrower (twin pressurized fuel tanks, hose, perforated barrel, pilot igniter)
    /// - Fracture Blaster (sci-fi beveled chassis, cooling coils, glowing energy core, fluted barrel)
    /// </summary>
    public static class WeaponVisualBuilder
    {
        public static GameObject CreateFlamethrowerVisual(Transform parent, string name, out Transform nozzleTip, bool withPhysicsCollider = false)
        {
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);

            var bodyMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.16f, 0.17f, 0.20f), 0.60f, 0.55f, "Metal008_AmbientCG");
            var orangeTank = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.92f, 0.36f, 0.08f), 0.22f, 0.65f);
            var brassMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.86f, 0.68f, 0.22f), 0.88f, 0.78f, "Metal045A_AmbientCG");
            var rubberMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.09f, 0.10f, 0.11f), 0.05f, 0.35f);
            var pilotMat = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(0.25f, 0.75f, 1.0f), 0f, 0.9f, emission: new Color(0.25f, 0.80f, 1.0f) * 2.2f);

            // Main beveled receiver chassis
            var frameMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.11f, 0.48f, 0.11f, 0.016f, 3, "FlameFrame", 0.008f);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Frame", frameMesh, new Vector3(0f, 0.08f, 0.02f), Quaternion.identity, bodyMat, withPhysicsCollider);

            // Top carry handle & rear ergonomic grip
            var handleMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.036f, 0.22f, 0.032f, 0.008f, 2, "FlameTopHandle");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "TopHandle", handleMesh, new Vector3(0f, 0.165f, 0.02f), Quaternion.identity, bodyMat);
            var gripMesh = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.045f, 0.14f, 0.065f), 0.008f, "FlameGrip");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Grip", gripMesh, new Vector3(0f, -0.02f, -0.14f), Quaternion.Euler(14f, 0f, 0f), rubberMat);

            // Twin pressurized under-slung orange fuel tanks
            var tankMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.048f, 0.22f, 0.028f, 16, 3, "FuelTank");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "FuelTank_L", tankMesh, new Vector3(-0.048f, -0.02f, -0.05f), Quaternion.Euler(90f, 0f, 0f), orangeTank);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "FuelTank_R", tankMesh, new Vector3(0.048f, -0.02f, -0.05f), Quaternion.Euler(90f, 0f, 0f), orangeTank);

            // Curved fuel feed hose
            Vector3[] hosePts =
            {
                new Vector3(0.048f, -0.02f, 0.08f),
                new Vector3(0.082f, 0.02f, 0.15f),
                new Vector3(0.055f, 0.075f, 0.20f)
            };
            var hoseMesh = ProceduralPropMeshUtility.CreateCurvedTubeMesh(hosePts, 0.012f, 8, "FuelHose");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "FuelHose", hoseMesh, Vector3.zero, Quaternion.identity, rubberMat);

            // Brass nozzle barrel + perforated shroud + igniter tip
            var barrelMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.026f, 0.34f, 0.004f, 14, 1, "FlameBarrel");
            var barrel = ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Barrel", barrelMesh, new Vector3(0f, 0.09f, 0.24f), Quaternion.Euler(90f, 0f, 0f), brassMat);

            var shroudMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.036f, 0.20f, 0.002f, 14, 1, "FlameShroud");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Shroud", shroudMesh, new Vector3(0f, 0.09f, 0.25f), Quaternion.Euler(90f, 0f, 0f), bodyMat);

            var igniterMesh = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.048f, 0.038f, 0.09f), 0.005f, "Igniter");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "IgniterGuard", igniterMesh, new Vector3(0f, 0.04f, 0.50f), Quaternion.identity, bodyMat);

            var pilotMesh = ProceduralPropMeshUtility.CreateConeMesh(0.010f, 0.002f, 0.035f, 8, "PilotLight");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "PilotFlame", pilotMesh, new Vector3(0f, 0.065f, 0.56f), Quaternion.Euler(55f, 0f, 0f), pilotMat);

            var tip = new GameObject("NozzleTip");
            tip.transform.SetParent(barrel.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            tip.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            nozzleTip = tip.transform;
            return root;
        }

        public static GameObject CreateFractureBlasterVisual(Transform parent, string name, out Transform muzzleTip, bool withPhysicsCollider = false)
        {
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);

            var darkAlloy = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.16f, 0.19f, 0.25f), 0.72f, 0.68f, "Metal008_AmbientCG");
            var rubberMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.09f, 0.10f, 0.12f), 0.08f, 0.38f);
            var cyanCore = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(0.15f, 0.85f, 1.0f), 0.1f, 0.92f, emission: new Color(0.15f, 0.85f, 1.0f) * 2.2f);
            var amberGlow = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(1.0f, 0.55f, 0.12f), 0f, 0.90f, emission: new Color(1.0f, 0.50f, 0.10f) * 2.0f);

            // Main sculpted receiver
            var receiverMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.11f, 0.42f, 0.13f, 0.018f, 3, "BlasterReceiver", 0.010f);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Receiver", receiverMesh, new Vector3(0f, 0.07f, 0f), Quaternion.identity, darkAlloy, withPhysicsCollider);

            // Ergonomic pistol grip & rear buttstock pad
            var gripMesh = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.048f, 0.145f, 0.068f), 0.008f, "BlasterGrip");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Grip", gripMesh, new Vector3(0f, -0.045f, -0.10f), Quaternion.Euler(16f, 0f, 0f), rubberMat);

            // Glowing energy core cell visible on top/sides
            var coreMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.034f, 0.16f, 0.008f, 14, 2, "CoreCell");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "CoreCell", coreMesh, new Vector3(0f, 0.115f, -0.04f), Quaternion.Euler(90f, 0f, 0f), cyanCore);

            // Cooling ribs along barrel
            var coilMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.124f, 0.022f, 0.095f, 0.010f, 2, "CoolingCoil");
            for (int i = 0; i < 3; i++)
            {
                ProceduralPropMeshUtility.CreateMeshPart(root.transform, $"Coil_{i}", coilMesh, new Vector3(0f, 0.075f, 0.12f + i * 0.065f), Quaternion.identity, darkAlloy);
            }

            // Fluted muzzle barrel + glowing accelerator ring
            var barrelMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.028f, 0.24f, 0.005f, 16, 1, "BlasterBarrel");
            var barrel = ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Barrel", barrelMesh, new Vector3(0f, 0.08f, 0.20f), Quaternion.Euler(90f, 0f, 0f), darkAlloy);

            var muzzleRingMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.036f, 0.024f, 0.004f, 16, 1, "MuzzleRing");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "MuzzleAccelerator", muzzleRingMesh, new Vector3(0f, 0.08f, 0.415f), Quaternion.Euler(90f, 0f, 0f), amberGlow);

            // Top reflex sight rail
            var sightMesh = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.042f, 0.035f, 0.07f), 0.005f, "Sight");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "TopSight", sightMesh, new Vector3(0f, 0.155f, 0.04f), Quaternion.identity, darkAlloy);

            var tip = new GameObject("MuzzleTip");
            tip.transform.SetParent(barrel.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            tip.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            muzzleTip = tip.transform;
            return root;
        }
    }
}
