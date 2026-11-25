using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Procedural 3D model builder for high-detail, realistic vehicles (Cars, SUVs, Motorcycles)
    /// respecting exact campus chassis envelopes and dimensions while eliminating crude blocky cubes.
    /// </summary>
    public sealed class VehicleModelBuilder
    {
        private readonly MaterialLibrary _mats;

        public VehicleModelBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        /// <summary>
        /// Builds a highly detailed procedural Car or SUV with aerodynamic body panels,
        /// bumpers, grille, sloped greenhouse, detailed interior, alloy wheels, and lighting.
        /// </summary>
        public GameObject BuildDetailedCar(Transform parent, Vector3 localPos, float rotY, int colorIndex, bool isSuv)
        {
            string vName = isSuv ? $"Vehicle_SUV_{colorIndex}" : $"Vehicle_Car_{colorIndex}";
            GameObject root = MeshHelper.CreateGroup(vName, parent, localPos);
            root.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            Material paint = _mats.GetCarPaint(colorIndex);

            // Setup Rigidbody for physics driving
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = isSuv ? 1650f : 1350f;
            rb.centerOfMass = new Vector3(0f, -0.15f, 0f);
            rb.linearDamping = 0.25f;
            rb.angularDamping = 3.0f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            // Main physical colliders (compound box colliders for accurate vehicle envelope)
            BoxCollider lowerCol = root.AddComponent<BoxCollider>();
            lowerCol.center = new Vector3(0f, 0.46f, 0f);
            lowerCol.size = new Vector3(1.82f, 0.48f, 4.20f);

            BoxCollider cabinCol = root.AddComponent<BoxCollider>();
            cabinCol.center = new Vector3(0f, 1.02f, -0.15f);
            cabinCol.size = new Vector3(1.54f, 0.58f, 2.25f);

            // Visual geometry container
            GameObject visual = MeshHelper.CreateGroup("Visuals", root.transform);

            // 1. Lower Chassis & Rocker Sills
            MeshHelper.CreateBox("Underbody", visual.transform,
                new Vector3(0f, 0.22f, 0f), new Vector3(1.68f, 0.08f, 4.05f), _mats.DarkMetal, false);

            MeshHelper.CreateBox("RockerSill_L", visual.transform,
                new Vector3(-0.86f, 0.28f, 0f), new Vector3(0.10f, 0.16f, 2.45f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("RockerSill_R", visual.transform,
                new Vector3(0.86f, 0.28f, 0f), new Vector3(0.10f, 0.16f, 2.45f), _mats.CharcoalGray, false);

            // 2. Main Body Shell (lower beltline)
            MeshHelper.CreateBox("BodyLower", visual.transform,
                new Vector3(0f, 0.50f, 0f), new Vector3(1.82f, 0.32f, 4.18f), paint, false);

            // Wheel arch fender flares (contoured styling over wheels)
            float[] archZ = { 1.30f, -1.30f };
            for (int a = 0; a < archZ.Length; a++)
            {
                MeshHelper.CreateBox($"Flare_L_{a}", visual.transform,
                    new Vector3(-0.90f, 0.44f, archZ[a]), new Vector3(0.06f, 0.24f, 0.90f), _mats.CharcoalGray, false);
                MeshHelper.CreateBox($"Flare_R_{a}", visual.transform,
                    new Vector3(0.90f, 0.44f, archZ[a]), new Vector3(0.06f, 0.24f, 0.90f), _mats.CharcoalGray, false);
            }

            // 3. Front End: Bumper, Grille, Fog Lights, Emblem & License Plate
            MeshHelper.CreateBox("FrontBumper", visual.transform,
                new Vector3(0f, 0.36f, 2.06f), new Vector3(1.80f, 0.28f, 0.22f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("FrontAirDam", visual.transform,
                new Vector3(0f, 0.28f, 2.16f), new Vector3(1.10f, 0.10f, 0.04f), _mats.DarkMetal, false);

            // Fog lights
            MeshHelper.CreateBox("FogLight_L", visual.transform,
                new Vector3(-0.68f, 0.30f, 2.16f), new Vector3(0.16f, 0.09f, 0.04f), _mats.FluorescentGlow, false);
            MeshHelper.CreateBox("FogLight_R", visual.transform,
                new Vector3(0.68f, 0.30f, 2.16f), new Vector3(0.16f, 0.09f, 0.04f), _mats.FluorescentGlow, false);

            // Radiator Grille with horizontal slats
            MeshHelper.CreateBox("RadiatorGrille", visual.transform,
                new Vector3(0f, 0.55f, 2.09f), new Vector3(1.08f, 0.22f, 0.06f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("GrilleChromeBar", visual.transform,
                new Vector3(0f, 0.57f, 2.12f), new Vector3(1.02f, 0.04f, 0.04f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("GrilleEmblem", visual.transform,
                new Vector3(0f, 0.57f, 2.14f), new Vector3(0.12f, 0.10f, 0.03f), _mats.AluminumMetal, false);

            // License plate front
            MeshHelper.CreateBox("PlateHolder_F", visual.transform,
                new Vector3(0f, 0.28f, 2.18f), new Vector3(0.50f, 0.16f, 0.03f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("PlatePlate_F", visual.transform,
                new Vector3(0f, 0.28f, 2.195f), new Vector3(0.46f, 0.13f, 0.01f), _mats.WhiteConcrete, false);

            // 4. Sloped Aerodynamic Hood
            MeshHelper.CreateSlopedPanel("HoodSlope", visual.transform,
                new Vector3(0f, 0.69f, 1.45f), new Vector3(1.76f, 0.06f, 1.25f),
                new Vector3(7.5f, 0f, 0f), paint);

            // Windshield cowl & wiper blades
            MeshHelper.CreateBox("WiperCowl", visual.transform,
                new Vector3(0f, 0.74f, 0.86f), new Vector3(1.60f, 0.06f, 0.18f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Wiper_L", visual.transform,
                new Vector3(-0.35f, 0.77f, 0.88f), new Vector3(0.48f, 0.02f, 0.04f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("Wiper_R", visual.transform,
                new Vector3(0.35f, 0.77f, 0.88f), new Vector3(0.48f, 0.02f, 0.04f), _mats.DarkMetal, false);

            // 5. Rear End: Bumper, Diffuser, Exhaust Pipes, Taillights & License Plate
            MeshHelper.CreateBox("RearBumper", visual.transform,
                new Vector3(0f, 0.36f, -2.06f), new Vector3(1.80f, 0.28f, 0.22f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("RearDiffuser", visual.transform,
                new Vector3(0f, 0.26f, -2.14f), new Vector3(1.10f, 0.10f, 0.05f), _mats.DarkMetal, false);

            // Dual chrome exhaust pipes
            GameObject exL = MeshHelper.CreateCylinder("Exhaust_L", visual.transform,
                new Vector3(-0.55f, 0.24f, -2.12f), new Vector3(0.09f, 0.14f, 0.09f), _mats.AluminumMetal, false);
            exL.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

            GameObject exR = MeshHelper.CreateCylinder("Exhaust_R", visual.transform,
                new Vector3(0.55f, 0.24f, -2.12f), new Vector3(0.09f, 0.14f, 0.09f), _mats.AluminumMetal, false);
            exR.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

            // Rear license plate
            MeshHelper.CreateBox("PlateHolder_R", visual.transform,
                new Vector3(0f, 0.44f, -2.18f), new Vector3(0.50f, 0.16f, 0.03f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("PlatePlate_R", visual.transform,
                new Vector3(0f, 0.44f, -2.195f), new Vector3(0.46f, 0.13f, 0.01f), _mats.WhiteConcrete, false);

            // 6. Cabin Greenhouse, Sloped Windshield, Side Glass & Pillars
            // Sloped Windshield
            MeshHelper.CreateSlopedPanel("Windshield", visual.transform,
                new Vector3(0f, 1.05f, 0.42f), new Vector3(1.50f, 0.04f, 0.95f),
                new Vector3(45f, 0f, 0f), _mats.ClearGlass);

            // Roof Panel
            float roofLen = isSuv ? 2.30f : 1.80f;
            float roofZ = isSuv ? -0.25f : -0.15f;
            MeshHelper.CreateBox("RoofPanel", visual.transform,
                new Vector3(0f, 1.34f, roofZ), new Vector3(1.48f, 0.06f, roofLen), paint, false);

            // Pillars
            MeshHelper.CreateBox("A_Pillar_L", visual.transform,
                new Vector3(-0.74f, 1.05f, 0.42f), new Vector3(0.06f, 0.48f, 0.08f), paint, false);
            MeshHelper.CreateBox("A_Pillar_R", visual.transform,
                new Vector3(0.74f, 1.05f, 0.42f), new Vector3(0.06f, 0.48f, 0.08f), paint, false);
            MeshHelper.CreateBox("B_Pillar_L", visual.transform,
                new Vector3(-0.74f, 1.06f, -0.15f), new Vector3(0.06f, 0.52f, 0.12f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("B_Pillar_R", visual.transform,
                new Vector3(0.74f, 1.06f, -0.15f), new Vector3(0.06f, 0.52f, 0.12f), _mats.CharcoalGray, false);

            // Side Windows (tinted glass)
            MeshHelper.CreateBox("SideGlass_L", visual.transform,
                new Vector3(-0.745f, 1.06f, -0.20f), new Vector3(0.02f, 0.48f, 1.90f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("SideGlass_R", visual.transform,
                new Vector3(0.745f, 1.06f, -0.20f), new Vector3(0.02f, 0.48f, 1.90f), _mats.ClearGlass, false);

            // Rear Window
            if (isSuv)
            {
                // SUV: Upright rear tailgate with upper spoiler and tinted rear window
                MeshHelper.CreateSlopedPanel("RearWindow", visual.transform,
                    new Vector3(0f, 1.08f, -1.35f), new Vector3(1.46f, 0.04f, 0.72f),
                    new Vector3(-28f, 0f, 0f), _mats.ClearGlass);

                MeshHelper.CreateBox("D_Pillar_L", visual.transform,
                    new Vector3(-0.74f, 1.05f, -1.35f), new Vector3(0.06f, 0.50f, 0.16f), paint, false);
                MeshHelper.CreateBox("D_Pillar_R", visual.transform,
                    new Vector3(0.74f, 1.05f, -1.35f), new Vector3(0.06f, 0.50f, 0.16f), paint, false);

                // Rear tailgate spoiler with high-mount brake light
                MeshHelper.CreateBox("TailgateSpoiler", visual.transform,
                    new Vector3(0f, 1.36f, -1.42f), new Vector3(1.48f, 0.06f, 0.22f), paint, false);
                MeshHelper.CreateBox("HighBrakeLight", visual.transform,
                    new Vector3(0f, 1.34f, -1.52f), new Vector3(0.32f, 0.04f, 0.03f), _mats.BolivianRed, false);

                // Roof rails (longitudinal aluminum bars)
                MeshHelper.CreateBox("RoofRail_L", visual.transform,
                    new Vector3(-0.66f, 1.40f, -0.25f), new Vector3(0.05f, 0.06f, 2.10f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox("RoofRail_R", visual.transform,
                    new Vector3(0.66f, 1.40f, -0.25f), new Vector3(0.05f, 0.06f, 2.10f), _mats.AluminumMetal, false);
            }
            else
            {
                // Sedan: Sleek sloped rear window & trunk decklid
                MeshHelper.CreateSlopedPanel("RearWindow", visual.transform,
                    new Vector3(0f, 1.06f, -1.05f), new Vector3(1.46f, 0.04f, 0.85f),
                    new Vector3(-42f, 0f, 0f), _mats.ClearGlass);

                MeshHelper.CreateBox("TrunkLid", visual.transform,
                    new Vector3(0f, 0.70f, -1.65f), new Vector3(1.72f, 0.12f, 0.85f), paint, false);
                MeshHelper.CreateBox("TrunkLipSpoiler", visual.transform,
                    new Vector3(0f, 0.74f, -2.04f), new Vector3(1.54f, 0.05f, 0.08f), _mats.CharcoalGray, false);
            }

            // Side Rearview Mirrors
            MeshHelper.CreateBox("MirrorHousing_L", visual.transform,
                new Vector3(-0.92f, 0.88f, 0.62f), new Vector3(0.18f, 0.12f, 0.16f), paint, false);
            MeshHelper.CreateBox("MirrorGlass_L", visual.transform,
                new Vector3(-0.92f, 0.88f, 0.55f), new Vector3(0.14f, 0.09f, 0.02f), _mats.AluminumMetal, false);

            MeshHelper.CreateBox("MirrorHousing_R", visual.transform,
                new Vector3(0.92f, 0.88f, 0.62f), new Vector3(0.18f, 0.12f, 0.16f), paint, false);
            MeshHelper.CreateBox("MirrorGlass_R", visual.transform,
                new Vector3(0.92f, 0.88f, 0.55f), new Vector3(0.14f, 0.09f, 0.02f), _mats.AluminumMetal, false);

            // Door Handles
            MeshHelper.CreateBox("Handle_FL", visual.transform,
                new Vector3(-0.92f, 0.72f, 0.25f), new Vector3(0.04f, 0.04f, 0.14f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("Handle_FR", visual.transform,
                new Vector3(0.92f, 0.72f, 0.25f), new Vector3(0.04f, 0.04f, 0.14f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("Handle_RL", visual.transform,
                new Vector3(-0.92f, 0.72f, -0.65f), new Vector3(0.04f, 0.04f, 0.14f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("Handle_RR", visual.transform,
                new Vector3(0.92f, 0.72f, -0.65f), new Vector3(0.04f, 0.04f, 0.14f), _mats.DarkMetal, false);

            // 7. Interior Cabin Details (visible through windows)
            MeshHelper.CreateBox("Dashboard", visual.transform,
                new Vector3(0f, 0.72f, 0.45f), new Vector3(1.42f, 0.26f, 0.36f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("CenterConsole", visual.transform,
                new Vector3(0f, 0.52f, 0.05f), new Vector3(0.24f, 0.22f, 0.85f), _mats.CharcoalGray, false);

            // Steering Wheel (angled toward driver on left)
            GameObject steerObj = MeshHelper.CreateCylinder("SteeringWheel", visual.transform,
                new Vector3(-0.38f, 0.82f, 0.28f), new Vector3(0.34f, 0.03f, 0.34f), _mats.DarkMetal, false);
            steerObj.transform.localEulerAngles = new Vector3(65f, 0f, 0f);

            // Front Bucket Seats
            BuildCarSeat(visual.transform, new Vector3(-0.38f, 0.52f, -0.10f));
            BuildCarSeat(visual.transform, new Vector3(0.38f, 0.52f, -0.10f));

            // Rear Bench Seat
            MeshHelper.CreateBox("RearSeatCushion", visual.transform,
                new Vector3(0f, 0.48f, -0.92f), new Vector3(1.36f, 0.18f, 0.48f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("RearSeatBack", visual.transform,
                new Vector3(0f, 0.76f, -1.16f), new Vector3(1.36f, 0.42f, 0.16f), _mats.CharcoalGray, false);

            // 8. Headlights & Taillights
            // Front Headlights
            MeshHelper.CreateBox("HeadlightL_Glass", visual.transform,
                new Vector3(-0.68f, 0.58f, 2.06f), new Vector3(0.36f, 0.18f, 0.12f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("HeadlightL_Bulb", visual.transform,
                new Vector3(-0.68f, 0.58f, 2.04f), new Vector3(0.28f, 0.12f, 0.05f), _mats.FluorescentGlow, false);

            MeshHelper.CreateBox("HeadlightR_Glass", visual.transform,
                new Vector3(0.68f, 0.58f, 2.06f), new Vector3(0.36f, 0.18f, 0.12f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("HeadlightR_Bulb", visual.transform,
                new Vector3(0.68f, 0.58f, 2.04f), new Vector3(0.28f, 0.12f, 0.05f), _mats.FluorescentGlow, false);

            // Attached functional Light spotlights
            GameObject spotL = new GameObject("SpotLight_L");
            spotL.transform.SetParent(root.transform, false);
            spotL.transform.localPosition = new Vector3(-0.68f, 0.58f, 2.12f);
            spotL.transform.localEulerAngles = new Vector3(6f, -2f, 0f);
            Light lComp1 = spotL.AddComponent<Light>();
            lComp1.type = LightType.Spot;
            lComp1.range = 35f;
            lComp1.spotAngle = 60f;
            lComp1.intensity = 2.2f;
            lComp1.color = new Color(1.0f, 0.98f, 0.92f);
            lComp1.enabled = false;

            GameObject spotR = new GameObject("SpotLight_R");
            spotR.transform.SetParent(root.transform, false);
            spotR.transform.localPosition = new Vector3(0.68f, 0.58f, 2.12f);
            spotR.transform.localEulerAngles = new Vector3(6f, 2f, 0f);
            Light lComp2 = spotR.AddComponent<Light>();
            lComp2.type = LightType.Spot;
            lComp2.range = 35f;
            lComp2.spotAngle = 60f;
            lComp2.intensity = 2.2f;
            lComp2.color = new Color(1.0f, 0.98f, 0.92f);
            lComp2.enabled = false;

            // Rear Taillights
            GameObject tlL = MeshHelper.CreateBox("Taillight_L", visual.transform,
                new Vector3(-0.68f, 0.62f, -2.08f), new Vector3(0.36f, 0.18f, 0.08f), _mats.BolivianRed, false);
            GameObject tlR = MeshHelper.CreateBox("Taillight_R", visual.transform,
                new Vector3(0.68f, 0.62f, -2.08f), new Vector3(0.36f, 0.18f, 0.08f), _mats.BolivianRed, false);

            // 9. Interactive Alloy Wheels with Brake Calipers
            Vector3[] wheelOffsets =
            {
                new Vector3(-0.88f, 0.29f, 1.30f),  // FL
                new Vector3(0.88f, 0.29f, 1.30f),   // FR
                new Vector3(-0.88f, 0.29f, -1.30f), // RL
                new Vector3(0.88f, 0.29f, -1.30f)   // RR
            };

            Transform[] wheelTransforms = new Transform[4];
            for (int w = 0; w < 4; w++)
            {
                string wName = w switch { 0 => "Wheel_FL", 1 => "Wheel_FR", 2 => "Wheel_RL", _ => "Wheel_RR" };
                GameObject wheelGroup = MeshHelper.CreateGroup(wName, root.transform, wheelOffsets[w]);
                wheelTransforms[w] = wheelGroup.transform;

                BuildDetailedWheel(wheelGroup.transform, w % 2 == 0);
            }

            // 10. Attach VehicleAssemblyAnchor
            VehicleAssemblyAnchor anchor = root.AddComponent<VehicleAssemblyAnchor>();
            anchor.bodyType = isSuv ? VehicleBodyType.SUV : VehicleBodyType.Car;
            anchor.vehicleName = isSuv ? "Camioneta SUV 4x4" : "Sedán Deportivo";
            anchor.wheelFL = wheelTransforms[0];
            anchor.wheelFR = wheelTransforms[1];
            anchor.wheelRL = wheelTransforms[2];
            anchor.wheelRR = wheelTransforms[3];
            anchor.steeringMechanism = steerObj.transform;
            anchor.headlights = new Light[] { lComp1, lComp2 };
            anchor.taillights = new Renderer[] { tlL.GetComponent<Renderer>(), tlR.GetComponent<Renderer>() };
            anchor.driverSeatLocalPos = new Vector3(-0.38f, 0.60f, -0.10f); // Driver seat local pos
            anchor.exitOffsetLocal = new Vector3(-1.45f, 0.10f, 0f);       // Exit offset

            return root;
        }

        /// <summary>
        /// Builds a highly detailed procedural Touring Motorcycle with tubular trellis frame,
        /// transverse engine block, cooling fins, chrome exhaust headers, mono-shock swingarm,
        /// teardrop tank, dual-disc spoked wheels, handlebars, and touring hard cases.
        /// </summary>
        public GameObject BuildDetailedMotorcycle(Transform parent, Vector3 localPos, float rotY)
        {
            GameObject root = MeshHelper.CreateGroup("Vehicle_TouringMotorcycle", parent, localPos);
            root.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            // Setup Rigidbody for motorcycle physics
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 260f;
            rb.centerOfMass = new Vector3(0f, -0.22f, 0f);
            rb.linearDamping = 0.20f;
            rb.angularDamping = 3.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            // Physical colliders
            BoxCollider bodyCol = root.AddComponent<BoxCollider>();
            bodyCol.center = new Vector3(0f, 0.58f, 0.05f);
            bodyCol.size = new Vector3(0.65f, 0.85f, 2.10f);

            GameObject visual = MeshHelper.CreateGroup("Visuals", root.transform);

            // 1. Tubular Steel Trellis Frame & Engine Bay
            MeshHelper.CreateBox("TrellisSpine", visual.transform,
                new Vector3(0f, 0.65f, 0.05f), new Vector3(0.24f, 0.12f, 0.85f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("TrellisStrut_L", visual.transform,
                new Vector3(-0.16f, 0.52f, 0.05f), new Vector3(0.04f, 0.28f, 0.70f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("TrellisStrut_R", visual.transform,
                new Vector3(0.16f, 0.52f, 0.05f), new Vector3(0.04f, 0.28f, 0.70f), _mats.DarkMetal, false);

            // 2. Transverse Twin Engine with Cooling Fins & Transmission
            MeshHelper.CreateBox("Crankcase", visual.transform,
                new Vector3(0f, 0.35f, 0.05f), new Vector3(0.32f, 0.26f, 0.44f), _mats.DarkMetal, false);

            // Cylinder blocks with cooling ribs
            MeshHelper.CreateBox("CylinderL", visual.transform,
                new Vector3(-0.20f, 0.42f, 0.10f), new Vector3(0.14f, 0.16f, 0.22f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("CylinderR", visual.transform,
                new Vector3(0.20f, 0.42f, 0.10f), new Vector3(0.14f, 0.16f, 0.22f), _mats.AluminumMetal, false);

            // Chrome Exhaust Headers curving into Megaphone Muffler on right
            GameObject pipeR = MeshHelper.CreateCylinder("ExhaustHeader", visual.transform,
                new Vector3(0.18f, 0.26f, 0.10f), new Vector3(0.06f, 0.45f, 0.06f), _mats.AluminumMetal, false);
            pipeR.transform.localEulerAngles = new Vector3(75f, 15f, 0f);

            GameObject muffler = MeshHelper.CreateCylinder("MufflerCanister", visual.transform,
                new Vector3(0.24f, 0.36f, -0.65f), new Vector3(0.11f, 0.40f, 0.11f), _mats.AluminumMetal, false);
            muffler.transform.localEulerAngles = new Vector3(80f, 0f, 0f);

            // 3. Rear Swingarm, Chain Guard & Yellow Mono-Shock Spring
            MeshHelper.CreateBox("Swingarm_L", visual.transform,
                new Vector3(-0.12f, 0.30f, -0.35f), new Vector3(0.05f, 0.08f, 0.65f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Swingarm_R", visual.transform,
                new Vector3(0.12f, 0.30f, -0.35f), new Vector3(0.05f, 0.08f, 0.65f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("ChainGuard", visual.transform,
                new Vector3(-0.14f, 0.35f, -0.35f), new Vector3(0.02f, 0.04f, 0.60f), _mats.CharcoalGray, false);

            GameObject shock = MeshHelper.CreateCylinder("MonoShockSpring", visual.transform,
                new Vector3(0f, 0.45f, -0.22f), new Vector3(0.08f, 0.18f, 0.08f), _mats.BolivianYellow, false);
            shock.transform.localEulerAngles = new Vector3(45f, 0f, 0f);

            // 4. Sculpted Teardrop Fuel Tank & Ergonomic 2-Tier Seat
            MeshHelper.CreateBox("FuelTank", visual.transform,
                new Vector3(0f, 0.72f, 0.18f), new Vector3(0.42f, 0.32f, 0.60f), _mats.BolivianYellow, false);
            MeshHelper.CreateCylinder("GasCap", visual.transform,
                new Vector3(0f, 0.89f, 0.25f), new Vector3(0.09f, 0.02f, 0.09f), _mats.AluminumMetal, false);

            // Stepped 2-tier touring seat (Rider + Pillion)
            MeshHelper.CreateBox("RiderSaddle", visual.transform,
                new Vector3(0f, 0.72f, -0.18f), new Vector3(0.32f, 0.12f, 0.42f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("PillionSaddle", visual.transform,
                new Vector3(0f, 0.80f, -0.45f), new Vector3(0.28f, 0.14f, 0.32f), _mats.CharcoalGray, false);

            // Passenger grab rails
            MeshHelper.CreateBox("GrabRail_L", visual.transform,
                new Vector3(-0.18f, 0.84f, -0.48f), new Vector3(0.03f, 0.04f, 0.32f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("GrabRail_R", visual.transform,
                new Vector3(0.18f, 0.84f, -0.48f), new Vector3(0.03f, 0.04f, 0.32f), _mats.DarkMetal, false);

            // 5. Touring Hard Luggage (Top Box + Twin Side Panniers)
            MeshHelper.CreateBox("TopBox", visual.transform,
                new Vector3(0f, 0.96f, -0.74f), new Vector3(0.46f, 0.32f, 0.44f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("TopBoxPad", visual.transform,
                new Vector3(0f, 0.94f, -0.51f), new Vector3(0.24f, 0.20f, 0.04f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("TopBoxReflector", visual.transform,
                new Vector3(0f, 0.96f, -0.97f), new Vector3(0.24f, 0.06f, 0.02f), _mats.BolivianRed, false);

            // Side Panniers
            MeshHelper.CreateBox("Pannier_L", visual.transform,
                new Vector3(-0.35f, 0.65f, -0.56f), new Vector3(0.22f, 0.32f, 0.52f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Pannier_R", visual.transform,
                new Vector3(0.35f, 0.65f, -0.56f), new Vector3(0.22f, 0.32f, 0.52f), _mats.CharcoalGray, false);

            // 6. Rear Mudguard & Taillight
            MeshHelper.CreateBox("RearFender", visual.transform,
                new Vector3(0f, 0.52f, -0.72f), new Vector3(0.20f, 0.06f, 0.36f), _mats.DarkMetal, false);
            GameObject motoTail = MeshHelper.CreateBox("MotoTailLight", visual.transform,
                new Vector3(0f, 0.56f, -0.88f), new Vector3(0.18f, 0.06f, 0.04f), _mats.BolivianRed, false);

            // 7. Steering Fork, Cockpit & Front Wheel (Grouped under SteeringFork)
            GameObject forkGroup = MeshHelper.CreateGroup("SteeringFork", root.transform, new Vector3(0f, 0.30f, 0.75f));

            // Inverted telescopic fork tubes (offset relative to fork root)
            GameObject fL = MeshHelper.CreateCylinder("ForkTube_L", forkGroup.transform,
                new Vector3(-0.11f, 0.28f, -0.06f), new Vector3(0.045f, 0.65f, 0.045f), _mats.AluminumMetal, false);
            fL.transform.localEulerAngles = new Vector3(-24f, 0f, 0f);

            GameObject fR = MeshHelper.CreateCylinder("ForkTube_R", forkGroup.transform,
                new Vector3(0.11f, 0.28f, -0.06f), new Vector3(0.045f, 0.65f, 0.045f), _mats.AluminumMetal, false);
            fR.transform.localEulerAngles = new Vector3(-24f, 0f, 0f);

            // Triple Clamps
            MeshHelper.CreateBox("TripleClampUpper", forkGroup.transform,
                new Vector3(0f, 0.56f, -0.18f), new Vector3(0.28f, 0.04f, 0.09f), _mats.DarkMetal, false);

            // Handlebars & Grips
            MeshHelper.CreateBox("HandlebarBar", forkGroup.transform,
                new Vector3(0f, 0.66f, -0.19f), new Vector3(0.76f, 0.035f, 0.035f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Grip_L", forkGroup.transform,
                new Vector3(-0.35f, 0.66f, -0.19f), new Vector3(0.12f, 0.045f, 0.045f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Grip_R", forkGroup.transform,
                new Vector3(0.35f, 0.66f, -0.19f), new Vector3(0.12f, 0.045f, 0.045f), _mats.CharcoalGray, false);

            // Bar-End Mirrors
            MeshHelper.CreateBox("Mirror_L", forkGroup.transform,
                new Vector3(-0.42f, 0.74f, -0.18f), new Vector3(0.08f, 0.10f, 0.03f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("Mirror_R", forkGroup.transform,
                new Vector3(0.42f, 0.74f, -0.18f), new Vector3(0.08f, 0.10f, 0.03f), _mats.DarkMetal, false);

            // Digital LCD Instrument Cluster
            MeshHelper.CreateBox("InstrumentCluster", forkGroup.transform,
                new Vector3(0f, 0.68f, -0.13f), new Vector3(0.16f, 0.04f, 0.10f), _mats.CharcoalGray, false);

            // Touring Windscreen & Fairing
            MeshHelper.CreateBox("FrontFairing", forkGroup.transform,
                new Vector3(0f, 0.58f, -0.05f), new Vector3(0.36f, 0.32f, 0.22f), _mats.BolivianYellow, false);
            MeshHelper.CreateSlopedPanel("TouringWindscreen", forkGroup.transform,
                new Vector3(0f, 0.82f, -0.06f), new Vector3(0.34f, 0.02f, 0.36f),
                new Vector3(48f, 0f, 0f), _mats.ClearGlass);

            // Front Projector Headlight
            MeshHelper.CreateBox("MotoHeadlight", forkGroup.transform,
                new Vector3(0f, 0.58f, 0.08f), new Vector3(0.24f, 0.14f, 0.06f), _mats.FluorescentGlow, false);

            // Functional Headlight Spotlight
            GameObject motoSpot = new GameObject("MotoSpotlight");
            motoSpot.transform.SetParent(forkGroup.transform, false);
            motoSpot.transform.localPosition = new Vector3(0f, 0.58f, 0.12f);
            motoSpot.transform.localEulerAngles = new Vector3(6f, 0f, 0f);
            Light lMoto = motoSpot.AddComponent<Light>();
            lMoto.type = LightType.Spot;
            lMoto.range = 38f;
            lMoto.spotAngle = 55f;
            lMoto.intensity = 2.4f;
            lMoto.color = new Color(1.0f, 0.98f, 0.92f);
            lMoto.enabled = false;

            // Front Mudguard
            MeshHelper.CreateBox("FrontMudguard", forkGroup.transform,
                new Vector3(0f, 0.34f, 0.04f), new Vector3(0.16f, 0.05f, 0.44f), _mats.BolivianYellow, false);

            // Front Wheel (in forkGroup so it turns with handlebars)
            GameObject frontWheel = BuildMotoWheel(forkGroup.transform, Vector3.zero, 0.09f);

            // Rear Wheel (in root at Z = -0.65m)
            GameObject rearWheel = BuildMotoWheel(root.transform, new Vector3(0f, 0.30f, -0.65f), 0.13f);

            // 8. Attach VehicleAssemblyAnchor
            VehicleAssemblyAnchor anchor = root.AddComponent<VehicleAssemblyAnchor>();
            anchor.bodyType = VehicleBodyType.Motorcycle;
            anchor.vehicleName = "Moto Touring 650cc";
            anchor.wheelFL = frontWheel.transform;
            anchor.wheelRL = rearWheel.transform;
            anchor.steeringMechanism = forkGroup.transform;
            anchor.headlights = new Light[] { lMoto };
            anchor.taillights = new Renderer[] { motoTail.GetComponent<Renderer>() };
            anchor.driverSeatLocalPos = new Vector3(0f, 0.74f, -0.18f); // Saddle pos
            anchor.exitOffsetLocal = new Vector3(-0.95f, 0.10f, -0.18f); // Exit pos

            return root;
        }

        private void BuildCarSeat(Transform parent, Vector3 localPos)
        {
            GameObject seat = MeshHelper.CreateGroup("Seat", parent, localPos);
            MeshHelper.CreateBox("Cushion", seat.transform,
                new Vector3(0f, 0f, 0f), new Vector3(0.46f, 0.16f, 0.48f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Backrest", seat.transform,
                new Vector3(0f, 0.32f, -0.18f), new Vector3(0.44f, 0.48f, 0.14f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Headrest", seat.transform,
                new Vector3(0f, 0.62f, -0.18f), new Vector3(0.24f, 0.15f, 0.10f), _mats.CharcoalGray, false);
        }

        private void BuildDetailedWheel(Transform parent, bool isLeftSide)
        {
            // Outer Rubber Tire
            GameObject tire = MeshHelper.CreateCylinder("Tire", parent,
                Vector3.zero, new Vector3(0.58f, 0.16f, 0.58f), _mats.CharcoalGray, false);
            tire.transform.localEulerAngles = new Vector3(0f, 0f, 90f);

            // Alloy Star Rim
            GameObject rim = MeshHelper.CreateCylinder("AlloyRim", parent,
                Vector3.zero, new Vector3(0.42f, 0.17f, 0.42f), _mats.AluminumMetal, false);
            rim.transform.localEulerAngles = new Vector3(0f, 0f, 90f);

            // 5 Rim Spokes (Star pattern)
            for (int s = 0; s < 5; s++)
            {
                float angle = s * 72f;
                GameObject spoke = MeshHelper.CreateBox($"Spoke_{s}", parent,
                    Vector3.zero, new Vector3(0.18f, 0.05f, 0.36f), _mats.AluminumMetal, false);
                spoke.transform.localEulerAngles = new Vector3(angle, 0f, 0f);
            }

            // Drilled Steel Brake Rotor (Disc)
            float discX = isLeftSide ? 0.05f : -0.05f;
            GameObject disc = MeshHelper.CreateCylinder("BrakeDisc", parent,
                new Vector3(discX, 0f, 0f), new Vector3(0.32f, 0.02f, 0.32f), _mats.DarkMetal, false);
            disc.transform.localEulerAngles = new Vector3(0f, 0f, 90f);

            // Red Brembo Brake Caliper
            MeshHelper.CreateBox("BrakeCaliper", parent,
                new Vector3(discX, 0.11f, 0.08f), new Vector3(0.06f, 0.08f, 0.12f), _mats.BolivianRed, false);
        }

        private GameObject BuildMotoWheel(Transform parent, Vector3 localPos, float tireWidth)
        {
            GameObject wheelGroup = MeshHelper.CreateGroup("MotoWheel", parent, localPos);

            // Rubber Tire
            GameObject tire = MeshHelper.CreateCylinder("Tire", wheelGroup.transform,
                Vector3.zero, new Vector3(0.60f, tireWidth, 0.60f), _mats.CharcoalGray, false);
            tire.transform.localEulerAngles = new Vector3(0f, 0f, 90f);

            // Spoked Alloy Rim
            GameObject rim = MeshHelper.CreateCylinder("Rim", wheelGroup.transform,
                Vector3.zero, new Vector3(0.46f, tireWidth + 0.01f, 0.46f), _mats.AluminumMetal, false);
            rim.transform.localEulerAngles = new Vector3(0f, 0f, 90f);

            // 6-spoke light alloy star
            for (int s = 0; s < 6; s++)
            {
                float angle = s * 60f;
                GameObject spoke = MeshHelper.CreateBox($"Spoke_{s}", wheelGroup.transform,
                    Vector3.zero, new Vector3(tireWidth + 0.015f, 0.035f, 0.40f), _mats.AluminumMetal, false);
                spoke.transform.localEulerAngles = new Vector3(angle, 0f, 0f);
            }

            // Drilled Front Brake Disc
            GameObject disc = MeshHelper.CreateCylinder("Disc", wheelGroup.transform,
                new Vector3(tireWidth * 0.5f + 0.015f, 0f, 0f), new Vector3(0.36f, 0.01f, 0.36f), _mats.DarkMetal, false);
            disc.transform.localEulerAngles = new Vector3(0f, 0f, 90f);

            return wheelGroup;
        }
    }
}
