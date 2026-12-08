using System;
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
            string vehicleName = isSuv ? $"Vehicle_SUV_{colorIndex}" : $"Vehicle_Car_{colorIndex}";
            GameObject root = MeshHelper.CreateGroup(vehicleName, parent, localPos);
            root.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = isSuv ? 1650f : 1350f;
            rb.centerOfMass = new Vector3(0f, -0.15f, 0f);
            rb.linearDamping = 0.25f;
            rb.angularDamping = 3.0f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            BoxCollider lowerCollider = root.AddComponent<BoxCollider>();
            lowerCollider.center = new Vector3(0f, 0.46f, 0f);
            lowerCollider.size = new Vector3(1.82f, 0.48f, 4.20f);

            BoxCollider cabinCollider = root.AddComponent<BoxCollider>();
            cabinCollider.center = new Vector3(0f, 1.02f, -0.15f);
            cabinCollider.size = new Vector3(1.54f, 0.58f, 2.25f);

            GameObject visual = MeshHelper.CreateGroup("Visuals", root.transform);
            VehicleVisualVariant variant = VehicleVisualCatalog.LoadRequired().ResolveCar(colorIndex, isSuv);
            GameObject model = UnityEngine.Object.Instantiate(variant.Model, visual.transform, false);
            model.name = "QuaterniusVehicleModel";
            ApplyBodyPaint(model, variant.BodyPaintMaterial, _mats.GetCarPaint(colorIndex).color);

            Vector3[] wheelOffsets =
            {
                new Vector3(-0.88f, 0.29f, 1.30f),
                new Vector3(0.88f, 0.29f, 1.30f),
                new Vector3(-0.88f, 0.29f, -1.30f),
                new Vector3(0.88f, 0.29f, -1.30f)
            };
            Transform[] wheels = new Transform[4];
            string[] wheelNames = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
            for (int i = 0; i < wheels.Length; i++)
                wheels[i] = MeshHelper.CreateGroup(wheelNames[i], root.transform, wheelOffsets[i]).transform;

            Transform sourceFrontLeft = FindModelPart(model.transform, "FrontLeftWheel");
            Transform sourceFrontRight = FindModelPart(model.transform, "FrontRightWheel");
            Transform sourceRearAxle = FindModelPart(model.transform, "BackWheels");
            AttachWheelVisual(sourceFrontLeft, wheels[0], Vector3.zero);
            AttachWheelVisual(sourceFrontRight, wheels[1], Vector3.zero);
            AttachWheelVisual(sourceRearAxle, wheels[2], new Vector3(-wheelOffsets[2].x, 0f, 0f));

            GameObject steeringWheel = MeshHelper.CreateCylinder("SteeringWheel", visual.transform,
                new Vector3(-0.38f, 0.82f, 0.28f), new Vector3(0.34f, 0.03f, 0.34f), _mats.DarkMetal, false);
            steeringWheel.transform.localEulerAngles = new Vector3(65f, 0f, 0f);

            Bounds tailSurface = FindImportedSubmeshBounds(root.transform, model, "TailLights");
            Vector3 tailLightSize = new Vector3(
                tailSurface.size.x * 0.18f,
                tailSurface.size.y * 0.65f,
                tailSurface.size.z * 0.25f);
            float tailLightOffsetX = tailSurface.size.x * 0.37f;
            float tailLightZ = tailSurface.min.z + tailLightSize.z * 0.5f;
            GameObject leftTailLight = MeshHelper.CreateBox("Taillight_L", visual.transform,
                new Vector3(tailSurface.center.x - tailLightOffsetX, tailSurface.center.y, tailLightZ),
                tailLightSize, _mats.BolivianRed, false);
            GameObject rightTailLight = MeshHelper.CreateBox("Taillight_R", visual.transform,
                new Vector3(tailSurface.center.x + tailLightOffsetX, tailSurface.center.y, tailLightZ),
                tailLightSize, _mats.BolivianRed, false);

            Light[] headlights =
            {
                CreateHeadlight(root.transform, "SpotLight_L", new Vector3(-0.68f, 0.58f, 2.12f), -2f),
                CreateHeadlight(root.transform, "SpotLight_R", new Vector3(0.68f, 0.58f, 2.12f), 2f)
            };

            VehicleAssemblyAnchor anchor = root.AddComponent<VehicleAssemblyAnchor>();
            anchor.bodyType = isSuv ? VehicleBodyType.SUV : VehicleBodyType.Car;
            anchor.vehicleName = isSuv ? "Camioneta SUV 4x4" : "Sedán Deportivo";
            anchor.wheelFL = wheels[0];
            anchor.wheelFR = wheels[1];
            anchor.wheelRL = wheels[2];
            anchor.wheelRR = wheels[3];
            anchor.steeringMechanism = steeringWheel.transform;
            anchor.headlights = headlights;
            anchor.taillights = new[]
            {
                leftTailLight.GetComponent<Renderer>(),
                rightTailLight.GetComponent<Renderer>()
            };
            anchor.driverSeatLocalPos = new Vector3(-0.38f, 0.60f, -0.10f);
            anchor.exitOffsetLocal = new Vector3(-1.45f, 0.10f, 0f);

            return root;
        }

        private static Light CreateHeadlight(Transform root, string name, Vector3 localPosition, float yaw)
        {
            GameObject spotlight = new GameObject(name);
            spotlight.transform.SetParent(root, false);
            spotlight.transform.localPosition = localPosition;
            spotlight.transform.localEulerAngles = new Vector3(6f, yaw, 0f);
            Light light = spotlight.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = 35f;
            light.spotAngle = 60f;
            light.intensity = 2.2f;
            light.color = new Color(1.0f, 0.98f, 0.92f);
            light.enabled = false;
            return light;
        }

        private static Bounds FindImportedSubmeshBounds(Transform target, GameObject model, string materialName)
        {
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                MeshFilter meshFilter = renderer.GetComponent<MeshFilter>();
                if (meshFilter == null || meshFilter.sharedMesh == null)
                    continue;

                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < meshFilter.sharedMesh.subMeshCount && i < materials.Length; i++)
                {
                    if (materials[i] == null || !materials[i].name.Contains(materialName))
                        continue;

                    return TransformBoundsToTarget(target, renderer.transform,
                        meshFilter.sharedMesh.GetSubMesh(i).bounds);
                }
            }

            throw new InvalidOperationException($"Imported vehicle model '{model.name}' has no '{materialName}' mesh surface.");
        }

        private static Bounds FindImportedPartBounds(Transform target, Transform part)
        {
            MeshFilter meshFilter = part.GetComponent<MeshFilter>();
            if (meshFilter == null || meshFilter.sharedMesh == null)
                throw new InvalidOperationException($"Imported vehicle part '{part.name}' has no mesh.");

            Bounds bounds = meshFilter.sharedMesh.subMeshCount > 0
                ? meshFilter.sharedMesh.GetSubMesh(0).bounds
                : meshFilter.sharedMesh.bounds;
            return TransformBoundsToTarget(target, part, bounds);
        }

        private static Bounds TransformBoundsToTarget(Transform target, Transform source, Bounds bounds)
        {
            Matrix4x4 matrix = target.worldToLocalMatrix * source.localToWorldMatrix;
            Vector3 center = matrix.MultiplyPoint3x4(bounds.center);
            Vector3 xAxis = matrix.MultiplyVector(new Vector3(bounds.extents.x, 0f, 0f));
            Vector3 yAxis = matrix.MultiplyVector(new Vector3(0f, bounds.extents.y, 0f));
            Vector3 zAxis = matrix.MultiplyVector(new Vector3(0f, 0f, bounds.extents.z));
            Vector3 extents = new Vector3(
                Mathf.Abs(xAxis.x) + Mathf.Abs(yAxis.x) + Mathf.Abs(zAxis.x),
                Mathf.Abs(xAxis.y) + Mathf.Abs(yAxis.y) + Mathf.Abs(zAxis.y),
                Mathf.Abs(xAxis.z) + Mathf.Abs(yAxis.z) + Mathf.Abs(zAxis.z));
            return new Bounds(center, extents * 2f);
        }

        private static Transform FindModelPart(Transform model, string nameSuffix)
        {
            foreach (Transform candidate in model.GetComponentsInChildren<Transform>(true))
            {
                if (candidate != model && candidate.name.EndsWith(nameSuffix, StringComparison.OrdinalIgnoreCase))
                    return candidate;
            }

            throw new InvalidOperationException($"Imported vehicle model '{model.name}' is missing required part '*{nameSuffix}'.");
        }

        private static void AttachWheelVisual(Transform source, Transform anchor, Vector3 anchorLocalOffset)
        {
            Renderer[] renderers = source.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException($"Imported wheel visual '{source.name}' has no renderer.");

            Bounds visualBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                visualBounds.Encapsulate(renderers[i].bounds);

            Vector3 targetCenter = anchor.TransformPoint(anchorLocalOffset);
            source.SetParent(anchor, true);
            source.position += targetCenter - visualBounds.center;

        }

        private static void ApplyBodyPaint(GameObject model, string materialName, Color color)
        {
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material == null || !string.Equals(material.name, materialName, StringComparison.Ordinal))
                        continue;

                    bool hasBaseColor = material.HasProperty("_BaseColor");
                    bool hasColor = material.HasProperty("_Color");
                    if (!hasBaseColor && !hasColor)
                        throw new InvalidOperationException($"Vehicle paint material '{materialName}' has no supported color property.");

                    var block = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block, i);
                    if (hasBaseColor) block.SetColor("_BaseColor", color);
                    if (hasColor) block.SetColor("_Color", color);
                    renderer.SetPropertyBlock(block, i);
                    return;
                }
            }

            throw new InvalidOperationException($"Imported vehicle model '{model.name}' has no body paint material named '{materialName}'.");
        }

        /// <summary>
        /// Builds the motorcycle gameplay chassis with the imported Duhgless visual model.
        /// </summary>
        public GameObject BuildDetailedMotorcycle(Transform parent, Vector3 localPos, float rotY)
        {
            GameObject root = MeshHelper.CreateGroup("Vehicle_TouringMotorcycle", parent, localPos);
            root.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 260f;
            rb.centerOfMass = new Vector3(0f, -0.22f, 0f);
            rb.linearDamping = 0.20f;
            rb.angularDamping = 3.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            BoxCollider bodyCol = root.AddComponent<BoxCollider>();
            bodyCol.center = new Vector3(0f, 0.58f, 0.05f);
            bodyCol.size = new Vector3(0.65f, 0.85f, 2.10f);

            GameObject visual = MeshHelper.CreateGroup("Visuals", root.transform);
            GameObject steeringGroup = MeshHelper.CreateGroup(
                "SteeringFork", root.transform, new Vector3(0f, 0.30f, 0.75f));
            Transform frontWheel = CreateMotoWheelAnchor(steeringGroup.transform, Vector3.zero);
            Transform rearWheel = CreateMotoWheelAnchor(
                root.transform, new Vector3(0f, 0.30f, -0.65f));

            GameObject model = UnityEngine.Object.Instantiate(
                VehicleVisualCatalog.LoadRequired().ResolveMotorcycle(), visual.transform, false);
            model.name = "DuhglessMotorcycleModel";

            Transform sourceFrontWheel = FindModelPart(model.transform, "FrontWheel");
            Transform sourceRearWheel = FindModelPart(model.transform, "BackWheel");
            Bounds frontSourceBounds = FindImportedPartBounds(model.transform, sourceFrontWheel);
            Bounds rearSourceBounds = FindImportedPartBounds(model.transform, sourceRearWheel);
            Vector3 sourceAxle = Vector3.ProjectOnPlane(
                frontSourceBounds.center - rearSourceBounds.center, Vector3.up);
            Vector3 targetFront = root.transform.InverseTransformPoint(frontWheel.position);
            Vector3 targetRear = root.transform.InverseTransformPoint(rearWheel.position);
            Vector3 targetAxle = Vector3.ProjectOnPlane(targetFront - targetRear, Vector3.up);
            if (sourceAxle.sqrMagnitude < 0.0001f || targetAxle.sqrMagnitude < 0.0001f)
            {
                // DuhglessMotorcycleVisual parts share a unified local origin with the bike facing +X (length ~4.99m).
                float motoScale = 0.42f;
                model.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                model.transform.localScale = Vector3.one * motoScale;
                model.transform.localPosition = new Vector3(0f, 0f, -0.20f);
            }
            else
            {
                Quaternion alignment = Quaternion.FromToRotation(sourceAxle.normalized, targetAxle.normalized);
                float visualScale = targetAxle.magnitude / sourceAxle.magnitude;
                model.transform.localRotation = alignment;
                model.transform.localScale = Vector3.one * visualScale;
                model.transform.localPosition = targetFront - alignment * (frontSourceBounds.center * visualScale);

                AttachWheelVisual(sourceFrontWheel, frontWheel, Vector3.zero);
                AttachWheelVisual(sourceRearWheel, rearWheel, Vector3.zero);
            }

            Transform sourceForks = FindModelPart(model.transform, "Forks");
            if (sourceAxle.sqrMagnitude >= 0.0001f)
            {
                sourceForks.SetParent(steeringGroup.transform, true);
            }
            Transform sourceFrame = FindModelPart(model.transform, "Fonk-Frame");
            Bounds frameBounds = FindImportedPartBounds(root.transform, sourceFrame);

            GameObject motoTail = MeshHelper.CreateBox("MotoTailLight", visual.transform,
                new Vector3(frameBounds.center.x, Mathf.Lerp(frameBounds.min.y, frameBounds.max.y, 0.45f),
                    frameBounds.min.z - 0.02f),
                new Vector3(0.18f, 0.06f, 0.04f), _mats.BolivianRed, false);
            Light motoHeadlight = CreateHeadlight(steeringGroup.transform, "MotoSpotlight",
                new Vector3(0f, 0.58f, 0.12f), 0f);

            VehicleAssemblyAnchor anchor = root.AddComponent<VehicleAssemblyAnchor>();
            anchor.bodyType = VehicleBodyType.Motorcycle;
            anchor.vehicleName = "Moto Touring 650cc";
            anchor.wheelFL = frontWheel;
            anchor.wheelRL = rearWheel;
            anchor.steeringMechanism = steeringGroup.transform;
            anchor.headlights = new[] { motoHeadlight };
            anchor.taillights = new[] { motoTail.GetComponent<Renderer>() };
            anchor.driverSeatLocalPos = new Vector3(0f, 0.74f, -0.18f);
            anchor.exitOffsetLocal = new Vector3(-0.95f, 0.10f, -0.18f);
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

        private static Transform CreateMotoWheelAnchor(Transform parent, Vector3 localPos)
        {
            return MeshHelper.CreateGroup("MotoWheel", parent, localPos).transform;
        }
    }
}
