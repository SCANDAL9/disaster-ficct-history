using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Interaction.NPC
{
    public struct AlligatorRig
    {
        public GameObject VisualRoot;
        public Transform TorsoPivot;
        public Transform HeadPivot;
        public Transform JawPivot;
        public Transform[] Legs;
        public Transform[] LowerLegs;
        public Transform[] TailSegments;
    }

    /// <summary>
    /// Builds a detailed, articulated procedural 3D alligator model under a replaceable VisualRoot:
    /// procedural scaly skin & normal map, fusiform lofted torso, sculpted skull with supraorbital ridges,
    /// slit-pupil amber eyes, 14 conical teeth + tongue, double dorsal osteoderm scutes,
    /// 3-segment articulated tail, and 4 sprawling multi-jointed legs with claws.
    /// </summary>
    public static class AlligatorVisual
    {
        public static GameObject CreateModel(
            Transform parent,
            out Transform[] legs,
            out Transform tailPivot,
            out Transform jawPivot)
        {
            var rig = CreateDetailedModel(parent);
            legs = rig.Legs;
            tailPivot = rig.TailSegments != null && rig.TailSegments.Length > 0 ? rig.TailSegments[0] : null;
            jawPivot = rig.JawPivot;
            return rig.VisualRoot;
        }

        public static AlligatorRig CreateDetailedModel(Transform parent)
        {
            var root = new GameObject("VisualRoot");
            if (parent != null) root.transform.SetParent(parent, false);

            CreateScaleTextures(out Texture2D scaleAlbedo, out Texture2D scaleNormal);

            var skinMat = MakeTexturedReptileMat(new Color(0.24f, 0.36f, 0.20f), scaleAlbedo, scaleNormal, 0.08f, 0.42f);
            var ridgeMat = MakeTexturedReptileMat(new Color(0.14f, 0.21f, 0.11f), scaleAlbedo, scaleNormal, 0.08f, 0.30f);
            var bellyMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.68f, 0.65f, 0.46f), 0.04f, 0.28f);
            var clawMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.11f, 0.10f, 0.09f), 0.15f, 0.48f);
            var eyeAmber = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(0.95f, 0.72f, 0.12f), 0.05f, 0.92f, emission: new Color(0.45f, 0.30f, 0.02f));
            var pupilBlack = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.02f, 0.02f, 0.02f), 0f, 0.95f);
            var toothMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.95f, 0.93f, 0.85f), 0.05f, 0.55f);
            var tongueMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.55f, 0.18f, 0.20f), 0.02f, 0.65f);

            var torsoPivot = new GameObject("TorsoPivot").transform;
            torsoPivot.SetParent(root.transform, false);
            torsoPivot.localPosition = new Vector3(0f, 0.24f, 0f);

            // 1. Fusiform lofted torso & segmented pale belly
            var torsoMesh = CreateLoftedBodyMesh(
                new (float z, float rx, float ry)[]
                {
                    (-0.68f, 0.19f, 0.11f),
                    (-0.42f, 0.28f, 0.15f),
                    ( 0.00f, 0.32f, 0.17f),
                    ( 0.42f, 0.27f, 0.15f),
                    ( 0.66f, 0.21f, 0.12f)
                }, 14, "AlligatorTorso");
            ProceduralPropMeshUtility.CreateMeshPart(torsoPivot, "Torso", torsoMesh, Vector3.zero, Quaternion.identity, skinMat);

            var bellyMesh = CreateLoftedBodyMesh(
                new (float z, float rx, float ry)[]
                {
                    (-0.60f, 0.14f, 0.05f),
                    ( 0.00f, 0.25f, 0.07f),
                    ( 0.58f, 0.16f, 0.05f)
                }, 12, "AlligatorBelly");
            ProceduralPropMeshUtility.CreateMeshPart(torsoPivot, "Belly", bellyMesh, new Vector3(0f, -0.09f, 0f), Quaternion.identity, bellyMat);

            // Double row of pyramidal dorsal scutes (osteoderms) along torso
            var scuteMesh = CreatePyramidScuteMesh(0.068f, 0.065f, 0.11f, "DorsalScute");
            for (int i = 0; i < 6; i++)
            {
                float z = -0.48f + i * 0.19f;
                float yTop = 0.14f - Mathf.Abs(z) * 0.04f;
                ProceduralPropMeshUtility.CreateMeshPart(torsoPivot, $"ScuteL_{i}", scuteMesh, new Vector3(-0.085f, yTop, z), Quaternion.identity, ridgeMat);
                ProceduralPropMeshUtility.CreateMeshPart(torsoPivot, $"ScuteR_{i}", scuteMesh, new Vector3(0.085f, yTop, z), Quaternion.identity, ridgeMat);
            }

            // 2. Sculpted organic skull, supraorbital ridges, slit-pupil eyes, robust upper snout & nostrils
            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(torsoPivot, false);
            headPivot.localPosition = new Vector3(0f, 0.03f, 0.62f);

            var skullMesh = CreateLoftedBodyMesh(
                new (float z, float rx, float ry)[]
                {
                    (-0.04f, 0.21f, 0.115f),
                    ( 0.14f, 0.20f, 0.110f),
                    ( 0.30f, 0.18f, 0.092f)
                }, 14, "GatorSkull");
            ProceduralPropMeshUtility.CreateMeshPart(headPivot, "Skull", skullMesh, new Vector3(0f, 0.055f, 0.02f), Quaternion.identity, skinMat);

            var snoutMesh = CreateLoftedBodyMesh(
                new (float z, float rx, float ry)[]
                {
                    (0.00f, 0.175f, 0.086f),
                    (0.24f, 0.145f, 0.072f),
                    (0.50f, 0.105f, 0.056f),
                    (0.66f, 0.065f, 0.038f)
                }, 14, "UpperSnout");
            ProceduralPropMeshUtility.CreateMeshPart(headPivot, "UpperSnout", snoutMesh, new Vector3(0f, 0.048f, 0.28f), Quaternion.identity, skinMat);

            // Brow ridges & nostril bumps
            var browMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.082f, 0.13f, 0.052f, 0.022f, 3, "BrowRidge", 0.012f);
            ProceduralPropMeshUtility.CreateMeshPart(headPivot, "Brow_L", browMesh, new Vector3(-0.125f, 0.145f, 0.20f), Quaternion.Euler(0f, 0f, 16f), ridgeMat);
            ProceduralPropMeshUtility.CreateMeshPart(headPivot, "Brow_R", browMesh, new Vector3(0.125f, 0.145f, 0.20f), Quaternion.Euler(0f, 0f, -16f), ridgeMat);

            var nostrilMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.022f, 0.016f, 0.010f, 10, 2, "Nostril");
            ProceduralPropMeshUtility.CreateMeshPart(headPivot, "Nostril_L", nostrilMesh, new Vector3(-0.042f, 0.085f, 0.87f), Quaternion.identity, ridgeMat);
            ProceduralPropMeshUtility.CreateMeshPart(headPivot, "Nostril_R", nostrilMesh, new Vector3(0.042f, 0.085f, 0.87f), Quaternion.identity, ridgeMat);

            // Amber eyes with vertical black slit pupils clearly visible on sides
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                var eyePos = new Vector3(side * 0.155f, 0.125f, 0.21f);
                ProceduralPropMeshUtility.CreatePrimitivePart(
                    headPivot, $"Eye_{tag}", PrimitiveType.Sphere, eyePos, new Vector3(0.068f, 0.064f, 0.072f), Quaternion.identity, eyeAmber);
                ProceduralPropMeshUtility.CreatePrimitivePart(
                    headPivot, $"Pupil_{tag}", PrimitiveType.Cube,
                    eyePos + new Vector3(side * 0.030f, 0f, 0.008f), new Vector3(0.016f, 0.048f, 0.014f), Quaternion.identity, pupilBlack);
            }

            // Upper conical teeth protruding downward along snout rim
            var toothMesh = ProceduralPropMeshUtility.CreateConeMesh(0.013f, 0.001f, 0.046f, 6, "GatorTooth");
            for (int t = 0; t < 4; t++)
            {
                float tz = 0.40f + t * 0.12f;
                float tx = 0.132f - t * 0.019f;
                ProceduralPropMeshUtility.CreateMeshPart(headPivot, $"UpperTooth_L{t}", toothMesh, new Vector3(-tx, 0.002f, tz), Quaternion.Euler(176f, 0f, 0f), toothMat);
                ProceduralPropMeshUtility.CreateMeshPart(headPivot, $"UpperTooth_R{t}", toothMesh, new Vector3(tx, 0.002f, tz), Quaternion.Euler(176f, 0f, 0f), toothMat);
            }

            // 3. Articulated lower jaw seated cleanly underneath upper snout (closed in idle, opens on attack)
            var jawPivot = new GameObject("JawPivot").transform;
            jawPivot.SetParent(headPivot, false);
            jawPivot.localPosition = new Vector3(0f, -0.028f, 0.22f);

            var lowerJawMesh = CreateLoftedBodyMesh(
                new (float z, float rx, float ry)[]
                {
                    (0.00f, 0.155f, 0.042f),
                    (0.28f, 0.125f, 0.036f),
                    (0.56f, 0.085f, 0.028f),
                    (0.68f, 0.045f, 0.020f)
                }, 14, "LowerJaw");
            ProceduralPropMeshUtility.CreateMeshPart(jawPivot, "LowerJaw", lowerJawMesh, Vector3.zero, Quaternion.identity, bellyMat);

            var tongueMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.11f, 0.34f, 0.018f, 0.035f, 3, "Tongue");
            ProceduralPropMeshUtility.CreateMeshPart(jawPivot, "Tongue", tongueMesh, new Vector3(0f, 0.016f, 0.26f), Quaternion.identity, tongueMat);

            for (int t = 0; t < 3; t++)
            {
                float tz = 0.24f + t * 0.13f;
                float tx = 0.112f - t * 0.018f;
                ProceduralPropMeshUtility.CreateMeshPart(jawPivot, $"LowerTooth_L{t}", toothMesh, new Vector3(-tx, 0.018f, tz), Quaternion.identity, toothMat);
                ProceduralPropMeshUtility.CreateMeshPart(jawPivot, $"LowerTooth_R{t}", toothMesh, new Vector3(tx, 0.018f, tz), Quaternion.identity, toothMat);
            }

            // 4. Three-segment articulated tail with tapering dorsal crests
            var tailSegments = new Transform[3];
            Transform tailParent = torsoPivot;
            float[] segLens = { 0.56f, 0.52f, 0.48f };
            float[] segRadiiX = { 0.18f, 0.125f, 0.068f };
            float[] segRadiiY = { 0.11f, 0.080f, 0.045f };

            for (int s = 0; s < 3; s++)
            {
                var segPivot = new GameObject($"Tail_{s}").transform;
                segPivot.SetParent(tailParent, false);
                segPivot.localPosition = s == 0 ? new Vector3(0f, -0.01f, -0.64f) : new Vector3(0f, -0.01f, -segLens[s - 1] * 0.94f);

                float len = segLens[s];
                float rx0 = segRadiiX[s];
                float rx1 = s < 2 ? segRadiiX[s + 1] : 0.018f;
                float ry0 = segRadiiY[s];
                float ry1 = s < 2 ? segRadiiY[s + 1] : 0.015f;

                var segMesh = CreateLoftedBodyMesh(
                    new (float z, float rx, float ry)[]
                    {
                        ( 0.00f, rx0, ry0),
                        (-len * 0.5f, (rx0 + rx1) * 0.52f, (ry0 + ry1) * 0.52f),
                        (-len, rx1, ry1)
                    }, 10, $"TailMesh_{s}");
                ProceduralPropMeshUtility.CreateMeshPart(segPivot, $"TailBody_{s}", segMesh, Vector3.zero, Quaternion.identity, skinMat);

                var segScute = CreatePyramidScuteMesh(0.045f - s * 0.010f, 0.055f - s * 0.012f, 0.09f - s * 0.015f, $"TailScute_{s}");
                ProceduralPropMeshUtility.CreateMeshPart(segPivot, $"TailCrest_{s}A", segScute, new Vector3(0f, ry0 * 0.85f, -len * 0.28f), Quaternion.identity, ridgeMat);
                ProceduralPropMeshUtility.CreateMeshPart(segPivot, $"TailCrest_{s}B", segScute, new Vector3(0f, (ry0 + ry1) * 0.42f, -len * 0.72f), Quaternion.identity, ridgeMat);

                tailSegments[s] = segPivot;
                tailParent = segPivot;
            }

            // 5. Four sprawling multi-jointed reptilian legs with 3 claws each
            var legs = new Transform[4];
            var lowerLegs = new Transform[4];
            Vector3[] legPositions =
            {
                new Vector3(-0.24f, -0.04f,  0.40f), // Front Left
                new Vector3( 0.24f, -0.04f,  0.40f), // Front Right
                new Vector3(-0.24f, -0.04f, -0.40f), // Rear Left
                new Vector3( 0.24f, -0.04f, -0.40f)  // Rear Right
            };

            var upperLimbMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.058f, 0.16f, 0.02f, 10, 2, "UpperLimb");
            var lowerLimbMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.046f, 0.14f, 0.018f, 10, 2, "LowerLimb");
            var footMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.13f, 0.15f, 0.036f, 0.035f, 3, "GatorFoot", 0.008f);
            var clawMesh = ProceduralPropMeshUtility.CreateConeMesh(0.012f, 0.001f, 0.045f, 6, "GatorClaw");

            for (int i = 0; i < 4; i++)
            {
                bool isLeft = (i % 2) == 0;
                float sideSign = isLeft ? -1f : 1f;

                var hip = new GameObject($"Leg_{i}").transform;
                hip.SetParent(torsoPivot, false);
                hip.localPosition = legPositions[i];

                // Sprawling upper limb angled outward & down
                ProceduralPropMeshUtility.CreateMeshPart(
                    hip, "UpperLimb", upperLimbMesh,
                    Vector3.zero, Quaternion.Euler(0f, 0f, sideSign * -118f), skinMat);

                var knee = new GameObject($"LowerLeg_{i}").transform;
                knee.SetParent(hip, false);
                knee.localPosition = new Vector3(sideSign * 0.13f, -0.07f, 0f);

                ProceduralPropMeshUtility.CreateMeshPart(
                    knee, "LowerLimb", lowerLimbMesh,
                    new Vector3(0f, -0.12f, 0f), Quaternion.identity, skinMat);

                var foot = ProceduralPropMeshUtility.CreateMeshPart(
                    knee, "Foot", footMesh,
                    new Vector3(sideSign * 0.02f, -0.12f, 0.035f), Quaternion.identity, skinMat);

                for (int c = -1; c <= 1; c++)
                {
                    ProceduralPropMeshUtility.CreateMeshPart(
                        foot.transform, $"Claw_{c + 1}", clawMesh,
                        new Vector3(c * 0.034f, -0.006f, 0.075f), Quaternion.Euler(82f, c * 10f, 0f), clawMat);
                }

                legs[i] = hip;
                lowerLegs[i] = knee;
            }

            return new AlligatorRig
            {
                VisualRoot = root,
                TorsoPivot = torsoPivot,
                HeadPivot = headPivot,
                JawPivot = jawPivot,
                Legs = legs,
                LowerLegs = lowerLegs,
                TailSegments = tailSegments
            };
        }

        private static Mesh CreateLoftedBodyMesh((float z, float rx, float ry)[] sections, int radialSegs, string meshName)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int stride = radialSegs + 1;
            float minZ = sections[0].z;
            float spanZ = Mathf.Max(0.001f, sections[sections.Length - 1].z - minZ);

            for (int s = 0; s < sections.Length; s++)
            {
                float z = sections[s].z;
                float rx = sections[s].rx;
                float ry = sections[s].ry;
                float v = (z - minZ) / spanZ;

                for (int r = 0; r <= radialSegs; r++)
                {
                    float u = r / (float)radialSegs;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, z));
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (int s = 0; s < sections.Length - 1; s++)
            {
                int rowA = s * stride;
                int rowB = (s + 1) * stride;
                for (int r = 0; r < radialSegs; r++)
                {
                    int a = rowA + r;
                    int b = rowA + r + 1;
                    int c = rowB + r + 1;
                    int d = rowB + r;
                    tris.Add(a); tris.Add(d); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(b);
                }
            }

            // Cap start
            int startCenter = verts.Count;
            verts.Add(new Vector3(0f, 0f, sections[0].z));
            uvs.Add(new Vector2(0.5f, 0f));
            for (int r = 0; r < radialSegs; r++)
            {
                tris.Add(startCenter);
                tris.Add(r);
                tris.Add(r + 1);
            }

            // Cap end
            int endCenter = verts.Count;
            verts.Add(new Vector3(0f, 0f, sections[sections.Length - 1].z));
            uvs.Add(new Vector2(0.5f, 1f));
            int lastRow = (sections.Length - 1) * stride;
            for (int r = 0; r < radialSegs; r++)
            {
                tris.Add(endCenter);
                tris.Add(lastRow + r + 1);
                tris.Add(lastRow + r);
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreatePyramidScuteMesh(float width, float height, float length, string meshName)
        {
            float hw = width * 0.5f;
            float hl = length * 0.5f;
            Vector3[] verts =
            {
                new Vector3(-hw, 0f, -hl),
                new Vector3( hw, 0f, -hl),
                new Vector3( hw, 0f,  hl),
                new Vector3(-hw, 0f,  hl),
                new Vector3( 0f, height, -hl * 0.25f)
            };
            int[] tris =
            {
                0, 4, 1,
                1, 4, 2,
                2, 4, 3,
                3, 4, 0,
                0, 1, 2, 0, 2, 3
            };
            var mesh = new Mesh { name = meshName };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material MakeTexturedReptileMat(Color tint, Texture2D albedo, Texture2D normal, float metallic, float smoothness)
        {
            var mat = ProceduralPropMeshUtility.MakePbrMaterial(tint, metallic, smoothness);
            mat.mainTexture = albedo;
            mat.mainTextureScale = new Vector2(3f, 4f);
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", new Vector2(3f, 4f));
            }
            if (mat.HasProperty("_BumpMap"))
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", new Vector2(3f, 4f));
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.75f);
            }
            return mat;
        }

        private static void CreateScaleTextures(out Texture2D albedo, out Texture2D normalMap)
        {
            const int size = 128;
            albedo = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var height = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int row = y / 16;
                    int offsetX = (row % 2) * 8;
                    float cx = ((x + offsetX) % 16) / 16f - 0.5f;
                    float cy = (y % 16) / 16f - 0.5f;
                    float dist = Mathf.Sqrt(cx * cx + cy * cy) * 2f;
                    float ridge = Mathf.Clamp01(1f - dist * dist);
                    float noise = Mathf.PerlinNoise(x * 0.14f, y * 0.14f);
                    height[x, y] = ridge * 0.8f + noise * 0.2f;

                    Color darkCrevice = new Color(0.28f, 0.34f, 0.22f, 1f);
                    Color scaleCenter = Color.Lerp(new Color(0.55f, 0.65f, 0.45f, 1f), new Color(0.42f, 0.52f, 0.34f, 1f), noise);
                    albedo.SetPixel(x, y, Color.Lerp(darkCrevice, scaleCenter, ridge));
                }
            }
            albedo.Apply();

            normalMap = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float hL = height[(x - 1 + size) % size, y];
                    float hR = height[(x + 1) % size, y];
                    float hD = height[x, (y - 1 + size) % size];
                    float hU = height[x, (y + 1) % size];
                    Vector3 n = new Vector3((hL - hR) * 2.2f, (hD - hU) * 2.2f, 1f).normalized;
                    normalMap.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }
            normalMap.Apply();
        }
    }
}
