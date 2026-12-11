using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Procedural mesh & PBR URP material helper for detailed props and creatures.
    /// Avoids raw box/cylinder silhouettes by building beveled boxes, domed cylinders,
    /// curved tubes, tapered cones/scutes, and textured URP/Lit materials.
    /// </summary>
    public static class ProceduralPropMeshUtility
    {
        private static Shader _urpLit;
        private static Shader _urpParticlesUnlit;

        private static Shader UrpLit =>
            _urpLit != null ? _urpLit : (_urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

        public static Material MakePbrMaterial(
            Color tint,
            float metallic = 0.1f,
            float smoothness = 0.45f,
            string pbrSubfolder = null,
            Vector2? tiling = null,
            Color? emission = null,
            bool transparent = false)
        {
            var mat = new Material(UrpLit);
            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (!string.IsNullOrEmpty(pbrSubfolder))
            {
                var albedo = Resources.Load<Texture2D>($"PBR/{pbrSubfolder}/albedo");
                var normal = Resources.Load<Texture2D>($"PBR/{pbrSubfolder}/normal");
                if (albedo != null)
                {
                    mat.mainTexture = albedo;
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                    if (tiling.HasValue)
                    {
                        mat.mainTextureScale = tiling.Value;
                        if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
                    }
                }
                if (normal != null && mat.HasProperty("_BumpMap"))
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", normal);
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.55f);
                }
            }

            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            if (transparent)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }

            return mat;
        }

        public static GameObject CreateMeshPart(
            Transform parent,
            string name,
            Mesh mesh,
            Vector3 localPos,
            Quaternion localRot,
            Material mat,
            bool keepCollider = false)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            if (keepCollider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = mesh.bounds.center;
                bc.size = mesh.bounds.size;
            }
            return go;
        }

        public static GameObject CreatePrimitivePart(
            Transform parent,
            string name,
            PrimitiveType type,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Material mat,
            bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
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

        /// <summary>
        /// Creates a smooth beveled rectangular prism mesh centered at origin.
        /// </summary>
        public static Mesh CreateBeveledBoxMesh(Vector3 size, float bevel, string meshName = "BeveledBox")
        {
            float hx = Mathf.Max(0.002f, size.x * 0.5f);
            float hy = Mathf.Max(0.002f, size.y * 0.5f);
            float hz = Mathf.Max(0.002f, size.z * 0.5f);
            float b = Mathf.Clamp(bevel, 0.0005f, Mathf.Min(hx, hy, hz) * 0.45f);

            // Build a 3D subdivided box (4x4x4 grid per axis clamped to outer/inner bevel planes)
            // Using a 24-vertex chamfered hull approximated cleanly via an 8-corner bevel ring per face:
            // Simplest watertight & crisp-shaded approach: lofted rounded-rect extrusion along Y!
            return CreateRoundedRectExtrusionMesh(size.x, size.z, size.y, b, 2, meshName, bevelTopBottom: b);
        }

        /// <summary>
        /// Extrudes a rounded rectangle in XZ along Y with optional top/bottom chamfer.
        /// Produces crisp, watertight, realistic casing geometry for phones, remotes, lighters, receivers.
        /// </summary>
        public static Mesh CreateRoundedRectExtrusionMesh(
            float width,
            float depth,
            float height,
            float cornerRadius,
            int cornerSegs = 3,
            string meshName = "RoundedBox",
            float bevelTopBottom = 0f)
        {
            float hw = Mathf.Max(0.002f, width * 0.5f);
            float hd = Mathf.Max(0.002f, depth * 0.5f);
            float hh = Mathf.Max(0.002f, height * 0.5f);
            float r = Mathf.Clamp(cornerRadius, 0.0005f, Mathf.Min(hw, hd) * 0.48f);
            float bY = Mathf.Clamp(bevelTopBottom, 0f, hh * 0.4f);

            var profile2D = BuildRoundedRectProfile(hw, hd, r, cornerSegs);
            int ringCount = profile2D.Count;

            var yLevels = new List<(float y, float scaleXZ)>();
            if (bY > 0.0002f)
            {
                float insetScale = Mathf.Clamp01(1f - (bY / Mathf.Min(hw, hd)) * 0.55f);
                yLevels.Add((-hh, insetScale));
                yLevels.Add((-hh + bY, 1f));
                yLevels.Add((hh - bY, 1f));
                yLevels.Add((hh, insetScale));
            }
            else
            {
                yLevels.Add((-hh, 1f));
                yLevels.Add((hh, 1f));
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int l = 0; l < yLevels.Count; l++)
            {
                float y = yLevels[l].y;
                float s = yLevels[l].scaleXZ;
                float v = (y + hh) / Mathf.Max(0.0001f, height);
                for (int i = 0; i < ringCount; i++)
                {
                    Vector2 p = profile2D[i] * s;
                    verts.Add(new Vector3(p.x, y, p.y));
                    uvs.Add(new Vector2(i / (float)ringCount, v));
                }
            }

            for (int l = 0; l < yLevels.Count - 1; l++)
            {
                int rowA = l * ringCount;
                int rowB = (l + 1) * ringCount;
                for (int i = 0; i < ringCount; i++)
                {
                    int next = (i + 1) % ringCount;
                    int a = rowA + i;
                    int b = rowA + next;
                    int c = rowB + next;
                    int d = rowB + i;
                    tris.Add(a); tris.Add(d); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(b);
                }
            }

            // Bottom cap
            int botCenterIdx = verts.Count;
            verts.Add(new Vector3(0f, -hh, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int botCapStart = verts.Count;
            float botScale = yLevels[0].scaleXZ;
            for (int i = 0; i < ringCount; i++)
            {
                Vector2 p = profile2D[i] * botScale;
                verts.Add(new Vector3(p.x, -hh, p.y));
                uvs.Add(new Vector2(0.5f + p.x / width, 0.5f + p.y / depth));
            }
            for (int i = 0; i < ringCount; i++)
            {
                int next = (i + 1) % ringCount;
                tris.Add(botCenterIdx);
                tris.Add(botCapStart + i);
                tris.Add(botCapStart + next);
            }

            // Top cap
            int topCenterIdx = verts.Count;
            verts.Add(new Vector3(0f, hh, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int topCapStart = verts.Count;
            float topScale = yLevels[yLevels.Count - 1].scaleXZ;
            for (int i = 0; i < ringCount; i++)
            {
                Vector2 p = profile2D[i] * topScale;
                verts.Add(new Vector3(p.x, hh, p.y));
                uvs.Add(new Vector2(0.5f + p.x / width, 0.5f + p.y / depth));
            }
            for (int i = 0; i < ringCount; i++)
            {
                int next = (i + 1) % ringCount;
                tris.Add(topCenterIdx);
                tris.Add(topCapStart + next);
                tris.Add(topCapStart + i);
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static List<Vector2> BuildRoundedRectProfile(float hw, float hd, float r, int cornerSegs)
        {
            var pts = new List<Vector2>();
            float cx = hw - r;
            float cz = hd - r;
            Vector2[] centers =
            {
                new Vector2(cx, cz),
                new Vector2(-cx, cz),
                new Vector2(-cx, -cz),
                new Vector2(cx, -cz)
            };
            float[] startAngles = { 0f, Mathf.PI * 0.5f, Mathf.PI, Mathf.PI * 1.5f };

            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s <= cornerSegs; s++)
                {
                    float a = startAngles[c] + (Mathf.PI * 0.5f) * (s / (float)cornerSegs);
                    pts.Add(centers[c] + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
                }
            }
            return pts;
        }

        /// <summary>
        /// Creates a smooth vertical cylinder with an optional rounded top dome (base at Y=0).
        /// </summary>
        public static Mesh CreateDomedCylinderMesh(
            float radius,
            float cylinderHeight,
            float domeHeight,
            int radialSegs = 20,
            int domeRings = 4,
            string meshName = "DomedCylinder")
        {
            var profile = new List<(float y, float r)>
            {
                (0f, radius * 0.94f),
                (0.01f, radius),
                (cylinderHeight, radius)
            };

            for (int d = 1; d <= domeRings; d++)
            {
                float t = d / (float)domeRings;
                float angle = t * Mathf.PI * 0.5f;
                float y = cylinderHeight + Mathf.Sin(angle) * domeHeight;
                float r = Mathf.Max(0.001f, Mathf.Cos(angle) * radius);
                profile.Add((y, r));
            }

            return CreateLatheMesh(profile, radialSegs, meshName);
        }

        /// <summary>
        /// Creates a tapered cone or tooth mesh with base at Y=0 and tip at Y=height.
        /// </summary>
        public static Mesh CreateConeMesh(float baseRadius, float topRadius, float height, int segs = 10, string meshName = "Cone")
        {
            var profile = new List<(float y, float r)>
            {
                (0f, Mathf.Max(0.0005f, baseRadius)),
                (height, Mathf.Max(0.0002f, topRadius))
            };
            return CreateLatheMesh(profile, segs, meshName);
        }

        public static Mesh CreateLatheMesh(List<(float y, float r)> profile, int radialSegs, string meshName)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float maxY = Mathf.Max(0.0001f, profile[profile.Count - 1].y);

            for (int p = 0; p < profile.Count; p++)
            {
                float y = profile[p].y;
                float r = profile[p].r;
                float v = y / maxY;
                for (int s = 0; s <= radialSegs; s++)
                {
                    float u = s / (float)radialSegs;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = radialSegs + 1;
            for (int p = 0; p < profile.Count - 1; p++)
            {
                int rowA = p * stride;
                int rowB = (p + 1) * stride;
                for (int s = 0; s < radialSegs; s++)
                {
                    int a = rowA + s;
                    int b = rowA + s + 1;
                    int c = rowB + s + 1;
                    int d = rowB + s;
                    tris.Add(a); tris.Add(d); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(b);
                }
            }

            // Bottom cap
            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, profile[0].y, 0f));
            uvs.Add(new Vector2(0.5f, 0f));
            for (int s = 0; s < radialSegs; s++)
            {
                tris.Add(botCenter);
                tris.Add(s);
                tris.Add(s + 1);
            }

            // Top cap
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, profile[profile.Count - 1].y, 0f));
            uvs.Add(new Vector2(0.5f, 1f));
            int lastRow = (profile.Count - 1) * stride;
            for (int s = 0; s < radialSegs; s++)
            {
                tris.Add(topCenter);
                tris.Add(lastRow + s + 1);
                tris.Add(lastRow + s);
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Builds a smooth curved tube mesh along a polyline (used for extinguisher & flamethrower hoses).
        /// </summary>
        public static Mesh CreateCurvedTubeMesh(Vector3[] points, float radius, int radialSegs = 10, string meshName = "CurvedTube")
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int stride = radialSegs + 1;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 fwd;
                if (i == 0) fwd = (points[1] - points[0]).normalized;
                else if (i == points.Length - 1) fwd = (points[i] - points[i - 1]).normalized;
                else fwd = (points[i + 1] - points[i - 1]).normalized;

                if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.up;
                Vector3 upRef = Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
                Vector3 right = Vector3.Cross(upRef, fwd).normalized;
                Vector3 up = Vector3.Cross(fwd, right).normalized;

                float v = i / (float)Mathf.Max(1, points.Length - 1);
                for (int s = 0; s <= radialSegs; s++)
                {
                    float u = s / (float)radialSegs;
                    float a = u * Mathf.PI * 2f;
                    Vector3 offset = (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius;
                    verts.Add(points[i] + offset);
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (int i = 0; i < points.Length - 1; i++)
            {
                int rowA = i * stride;
                int rowB = (i + 1) * stride;
                for (int s = 0; s < radialSegs; s++)
                {
                    int a = rowA + s;
                    int b = rowA + s + 1;
                    int c = rowB + s + 1;
                    int d = rowB + s;
                    tris.Add(a); tris.Add(d); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(b);
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
