using UnityEngine;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Builds a recognizable articulated provisional 3D alligator model under a replaceable VisualRoot
    /// (body, dorsal scutes, snout with teeth, 4 legs, segmented tail) with simple procedural gait animation.
    /// </summary>
    public static class AlligatorVisual
    {
        public static GameObject CreateModel(
            Transform parent,
            out Transform[] legs,
            out Transform tailPivot,
            out Transform jawPivot)
        {
            var root = new GameObject("VisualRoot");
            if (parent != null) root.transform.SetParent(parent, false);

            var skinMat = MakeMat(new Color(0.16f, 0.28f, 0.14f), 0.1f, 0.35f);
            var bellyMat = MakeMat(new Color(0.45f, 0.46f, 0.32f), 0.05f, 0.25f);
            var ridgeMat = MakeMat(new Color(0.10f, 0.17f, 0.09f), 0.1f, 0.25f);
            var eyeMat = MakeMat(new Color(0.92f, 0.72f, 0.12f), 0.2f, 0.85f);
            var toothMat = MakeMat(new Color(0.95f, 0.94f, 0.86f), 0.05f, 0.4f);

            // Main torso + belly
            Part(root.transform, "Torso", PrimitiveType.Cube, new Vector3(0f, 0.30f, 0f), new Vector3(0.56f, 0.28f, 1.35f), Quaternion.identity, skinMat);
            Part(root.transform, "Belly", PrimitiveType.Cube, new Vector3(0f, 0.21f, 0f), new Vector3(0.48f, 0.14f, 1.28f), Quaternion.identity, bellyMat);

            // Dorsal ridges
            for (int i = 0; i < 4; i++)
            {
                Part(root.transform, $"Ridge_{i}", PrimitiveType.Cube,
                    new Vector3(0f, 0.45f, -0.45f + i * 0.28f), new Vector3(0.20f, 0.08f, 0.16f), Quaternion.identity, ridgeMat);
            }

            // Head & upper snout
            Part(root.transform, "Head", PrimitiveType.Cube, new Vector3(0f, 0.33f, 0.80f), new Vector3(0.44f, 0.22f, 0.45f), Quaternion.identity, skinMat);
            Part(root.transform, "UpperSnout", PrimitiveType.Cube, new Vector3(0f, 0.31f, 1.24f), new Vector3(0.30f, 0.12f, 0.56f), Quaternion.identity, skinMat);
            Part(root.transform, "Eye_L", PrimitiveType.Sphere, new Vector3(-0.16f, 0.44f, 0.86f), new Vector3(0.08f, 0.07f, 0.08f), Quaternion.identity, eyeMat);
            Part(root.transform, "Eye_R", PrimitiveType.Sphere, new Vector3(0.16f, 0.44f, 0.86f), new Vector3(0.08f, 0.07f, 0.08f), Quaternion.identity, eyeMat);

            // Lower jaw pivot (opens on attack)
            var jawGo = new GameObject("JawPivot");
            jawGo.transform.SetParent(root.transform, false);
            jawGo.transform.localPosition = new Vector3(0f, 0.24f, 0.90f);
            Part(jawGo.transform, "LowerJaw", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.30f), new Vector3(0.27f, 0.08f, 0.58f), Quaternion.identity, bellyMat);
            Part(jawGo.transform, "Teeth_L", PrimitiveType.Cube, new Vector3(-0.11f, 0.03f, 0.42f), new Vector3(0.04f, 0.05f, 0.30f), Quaternion.identity, toothMat);
            Part(jawGo.transform, "Teeth_R", PrimitiveType.Cube, new Vector3(0.11f, 0.03f, 0.42f), new Vector3(0.04f, 0.05f, 0.30f), Quaternion.identity, toothMat);
            jawPivot = jawGo.transform;

            // Segmented tail pivot
            var tailGo = new GameObject("TailPivot");
            tailGo.transform.SetParent(root.transform, false);
            tailGo.transform.localPosition = new Vector3(0f, 0.28f, -0.66f);
            Part(tailGo.transform, "Tail_Base", PrimitiveType.Cube, new Vector3(0f, 0f, -0.35f), new Vector3(0.36f, 0.20f, 0.72f), Quaternion.identity, skinMat);
            Part(tailGo.transform, "Tail_Tip", PrimitiveType.Cube, new Vector3(0f, -0.03f, -0.95f), new Vector3(0.18f, 0.12f, 0.68f), Quaternion.identity, ridgeMat);
            tailPivot = tailGo.transform;

            // 4 short legs
            legs = new Transform[4];
            Vector3[] legPos =
            {
                new Vector3(-0.34f, 0.16f, 0.40f),
                new Vector3(0.34f, 0.16f, 0.40f),
                new Vector3(-0.34f, 0.16f, -0.40f),
                new Vector3(0.34f, 0.16f, -0.40f)
            };
            for (int i = 0; i < 4; i++)
            {
                var legGo = new GameObject($"Leg_{i}");
                legGo.transform.SetParent(root.transform, false);
                legGo.transform.localPosition = legPos[i];
                Part(legGo.transform, "Limb", PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(0.16f, 0.22f, 0.18f), Quaternion.identity, skinMat);
                legs[i] = legGo.transform;
            }

            return root;
        }

        private static void Part(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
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
