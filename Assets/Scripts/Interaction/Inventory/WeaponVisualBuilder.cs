using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Builds clean recognizable 3D visuals for the experimental tools:
    /// - Portable Flamethrower (PyroParticles integration)
    /// - Fracture Blaster (FractureTool ShooterWeapon integration)
    /// </summary>
    public static class WeaponVisualBuilder
    {
        public static GameObject CreateFlamethrowerVisual(Transform parent, string name, out Transform nozzleTip, bool withPhysicsCollider = false)
        {
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);

            var bodyMat = MakeMat(new Color(0.16f, 0.17f, 0.19f), 0.45f, 0.55f);
            var orangeMat = MakeMat(new Color(0.92f, 0.42f, 0.08f), 0.25f, 0.65f);
            var brassMat = MakeMat(new Color(0.85f, 0.68f, 0.22f), 0.85f, 0.75f);

            Part(root.transform, "Frame", PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.09f, 0.11f, 0.44f), Quaternion.identity, bodyMat, withPhysicsCollider);
            Part(root.transform, "FuelTank", PrimitiveType.Cylinder, new Vector3(0f, -0.06f, -0.02f), new Vector3(0.12f, 0.14f, 0.12f), Quaternion.Euler(90f, 0f, 0f), orangeMat, false);
            var barrel = Part(root.transform, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0.34f), new Vector3(0.045f, 0.18f, 0.045f), Quaternion.Euler(90f, 0f, 0f), brassMat, false);
            Part(root.transform, "IgniterGuard", PrimitiveType.Cube, new Vector3(0f, 0.03f, 0.48f), new Vector3(0.055f, 0.04f, 0.10f), Quaternion.identity, bodyMat, false);

            var tip = new GameObject("NozzleTip");
            tip.transform.SetParent(barrel.transform, false);
            tip.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            tip.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            nozzleTip = tip.transform;
            return root;
        }

        public static GameObject CreateFractureBlasterVisual(Transform parent, string name, out Transform muzzleTip, bool withPhysicsCollider = false)
        {
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);

            var darkMat = MakeMat(new Color(0.15f, 0.18f, 0.24f), 0.55f, 0.65f);
            var accentMat = MakeMat(new Color(0.18f, 0.72f, 0.92f), 0.2f, 0.8f);
            var glowMat = MakeMat(new Color(1f, 0.55f, 0.12f), 0f, 0.9f);
            if (glowMat.HasProperty("_EmissionColor"))
            {
                glowMat.EnableKeyword("_EMISSION");
                glowMat.SetColor("_EmissionColor", new Color(1f, 0.52f, 0.10f) * 2.0f);
            }

            Part(root.transform, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(0.09f, 0.12f, 0.36f), Quaternion.identity, darkMat, withPhysicsCollider);
            Part(root.transform, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.06f, -0.10f), new Vector3(0.05f, 0.14f, 0.07f), Quaternion.Euler(14f, 0f, 0f), darkMat, false);
            Part(root.transform, "CoreCell", PrimitiveType.Cube, new Vector3(0f, 0.07f, 0.02f), new Vector3(0.10f, 0.045f, 0.18f), Quaternion.identity, accentMat, false);
            var barrel = Part(root.transform, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.07f, 0.28f), new Vector3(0.052f, 0.14f, 0.052f), Quaternion.Euler(90f, 0f, 0f), glowMat, false);

            var tip = new GameObject("MuzzleTip");
            tip.transform.SetParent(barrel.transform, false);
            tip.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            tip.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            muzzleTip = tip.transform;
            return root;
        }

        private static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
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
