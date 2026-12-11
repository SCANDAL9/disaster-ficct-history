using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Builds a clean recognizable portable fire extinguisher 3D model
    /// (red cylinder tank, metallic valve collar, pressure gauge, black handle, and nozzle)
    /// usable both as a world pickup and as an equipped in-hand tool.
    /// </summary>
    public static class FireExtinguisherVisual
    {
        public static GameObject CreateModel(Transform parent, string name, out Transform nozzleTip, bool withPhysicsColliders = false)
        {
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);

            var redMat = MakeMat(new Color(0.82f, 0.12f, 0.10f), 0.35f, 0.55f);
            var blackMat = MakeMat(new Color(0.11f, 0.12f, 0.13f), 0.15f, 0.45f);
            var metalMat = MakeMat(new Color(0.75f, 0.77f, 0.80f), 0.85f, 0.7f);
            var gaugeMat = MakeMat(new Color(0.92f, 0.94f, 0.90f), 0.1f, 0.2f);

            // Main red tank
            CreatePart(root.transform, "Tank", PrimitiveType.Cylinder,
                new Vector3(0f, 0.26f, 0f), new Vector3(0.16f, 0.24f, 0.16f), Quaternion.identity, redMat, withPhysicsColliders);

            // Top dome cap
            CreatePart(root.transform, "TankCap", PrimitiveType.Sphere,
                new Vector3(0f, 0.48f, 0f), new Vector3(0.158f, 0.10f, 0.158f), Quaternion.identity, redMat, false);

            // Valve collar
            CreatePart(root.transform, "ValveCollar", PrimitiveType.Cylinder,
                new Vector3(0f, 0.54f, 0f), new Vector3(0.055f, 0.035f, 0.055f), Quaternion.identity, metalMat, false);

            // Trigger handle
            CreatePart(root.transform, "Handle", PrimitiveType.Cube,
                new Vector3(0f, 0.58f, -0.05f), new Vector3(0.028f, 0.025f, 0.12f), Quaternion.Euler(-12f, 0f, 0f), blackMat, false);

            // Pressure gauge
            CreatePart(root.transform, "Gauge", PrimitiveType.Cylinder,
                new Vector3(0.032f, 0.54f, 0.02f), new Vector3(0.032f, 0.012f, 0.032f), Quaternion.Euler(0f, 0f, 90f), gaugeMat, false);

            // Hose + cone nozzle pointing forward (+Z)
            CreatePart(root.transform, "Hose", PrimitiveType.Cylinder,
                new Vector3(0.045f, 0.45f, 0.07f), new Vector3(0.024f, 0.09f, 0.024f), Quaternion.Euler(58f, 0f, 0f), blackMat, false);
            var nozzle = CreatePart(root.transform, "NozzleHorn", PrimitiveType.Cylinder,
                new Vector3(0.045f, 0.41f, 0.18f), new Vector3(0.048f, 0.06f, 0.048f), Quaternion.Euler(84f, 0f, 0f), blackMat, false);

            var tipGo = new GameObject("NozzleTip");
            tipGo.transform.SetParent(nozzle.transform, false);
            tipGo.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            tipGo.transform.localRotation = Quaternion.Euler(-84f, 0f, 0f);
            nozzleTip = tipGo.transform;

            return root;
        }

        private static GameObject CreatePart(
            Transform parent, string name, PrimitiveType type,
            Vector3 localPos, Vector3 localScale, Quaternion localRot,
            Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            if (!keepCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        private static Material MakeMat(Color color, float metallic, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader);
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }
    }
}
