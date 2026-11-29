using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using FicctModulo236.Architecture;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Converts the Duhgless OBJ's material submeshes into independently placeable visual parts.
    /// This keeps its wheels and front assembly attachable to the existing gameplay anchors.
    /// </summary>
    public static class DuhglessMotorcyclePrefabGenerator
    {
        private const string SourcePath = "Assets/Art/External/Duhgless/Motorcycle/Source/Fonk-Bike.obj";
        private const string ProcessedRoot = "Assets/Art/External/Duhgless/Motorcycle/Processed";
        private const string MeshFolder = ProcessedRoot + "/Meshes";
        private const string PrefabPath = ProcessedRoot + "/DuhglessMotorcycleVisual.prefab";
        private const string CatalogPath = "Assets/Resources/VehicleVisuals/QuaterniusCars.asset";

        private static readonly PartDefinition[] Parts =
        {
            new PartDefinition("Fonk-Frame", "Material.002"),
            new PartDefinition("FrontWheel", "Material.004"),
            new PartDefinition("BackWheel", "Material.003"),
            new PartDefinition("Forks", "Material.001")
        };

        [MenuItem("FICCT/Vehicles/Generate Duhgless Motorcycle Visual")]
        public static void GenerateFromMenu()
        {
            Generate();
        }

        public static GameObject Generate()
        {
            GameObject sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            if (sourceModel == null)
                throw new InvalidOperationException($"Duhgless motorcycle source was not found at '{SourcePath}'.");

            MeshFilter sourceFilter = sourceModel.GetComponentInChildren<MeshFilter>(true);
            Renderer sourceRenderer = sourceModel.GetComponentInChildren<Renderer>(true);
            if (sourceFilter == null || sourceFilter.sharedMesh == null || sourceRenderer == null)
                throw new InvalidOperationException("Duhgless motorcycle source must contain one mesh and renderer.");
            if (!sourceFilter.sharedMesh.isReadable)
                throw new InvalidOperationException("Enable Read/Write on the Duhgless OBJ importer before generating its visual prefab.");

            Material[] materials = sourceRenderer.sharedMaterials;
            if (sourceFilter.sharedMesh.subMeshCount != materials.Length)
                throw new InvalidOperationException("Duhgless motorcycle submeshes and imported materials do not match.");

            EnsureAssetFolder(MeshFolder);
            var generatedParts = new GeneratedPart[Parts.Length];
            for (int i = 0; i < Parts.Length; i++)
            {
                PartDefinition definition = Parts[i];
                int materialIndex = FindMaterialIndex(materials, definition.MaterialName);
                if (materialIndex < 0 || materials[materialIndex].mainTexture == null)
                    throw new InvalidOperationException($"Duhgless source material '{definition.MaterialName}' has no imported texture.");

                Mesh mesh = CreateSubmesh(sourceFilter.sharedMesh, materialIndex, definition.ObjectName);
                string meshPath = $"{MeshFolder}/{definition.ObjectName}.asset";
                Mesh meshAsset = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (meshAsset == null)
                {
                    AssetDatabase.CreateAsset(mesh, meshPath);
                    meshAsset = mesh;
                }
                else
                {
                    EditorUtility.CopySerialized(mesh, meshAsset);
                    meshAsset.name = $"{definition.ObjectName}_Mesh";
                    EditorUtility.SetDirty(meshAsset);
                    UnityEngine.Object.DestroyImmediate(mesh);
                }

                generatedParts[i] = new GeneratedPart(definition.ObjectName, meshAsset, materials[materialIndex]);
            }

            GameObject root = new GameObject("DuhglessMotorcycleModel");
            try
            {
                foreach (GeneratedPart part in generatedParts)
                {
                    GameObject partObject = new GameObject(part.Name);
                    partObject.transform.SetParent(root.transform, false);
                    partObject.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
                    partObject.AddComponent<MeshRenderer>().sharedMaterial = part.Material;
                }

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (prefab == null)
                    throw new InvalidOperationException("Unity did not create the Duhgless motorcycle visual prefab.");

                VehicleVisualCatalog catalog = AssetDatabase.LoadAssetAtPath<VehicleVisualCatalog>(CatalogPath);
                if (catalog == null)
                    throw new InvalidOperationException($"Vehicle visual catalog was not found at '{CatalogPath}'.");

                var serializedCatalog = new SerializedObject(catalog);
                SerializedProperty motorcycleModel = serializedCatalog.FindProperty("motorcycleModel");
                if (motorcycleModel == null)
                    throw new InvalidOperationException("Vehicle visual catalog has no motorcycle model field.");
                motorcycleModel.objectReferenceValue = prefab;
                serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static int FindMaterialIndex(Material[] materials, string materialName)
        {
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null && string.Equals(materials[i].name, materialName, StringComparison.Ordinal))
                    return i;
            }

            return -1;
        }

        private static Mesh CreateSubmesh(Mesh source, int submeshIndex, string name)
        {
            var mesh = new Mesh
            {
                name = $"{name}_Mesh",
                indexFormat = source.indexFormat
            };

            Vector3[] vertices = source.vertices;
            mesh.vertices = vertices;

            Vector3[] normals = source.normals;
            if (normals.Length == vertices.Length) mesh.normals = normals;

            Vector4[] tangents = source.tangents;
            if (tangents.Length == vertices.Length) mesh.tangents = tangents;

            Color32[] colors = source.colors32;
            if (colors.Length == vertices.Length) mesh.colors32 = colors;

            for (int channel = 0; channel < 8; channel++)
            {
                var uv = new List<Vector4>();
                source.GetUVs(channel, uv);
                if (uv.Count == vertices.Length)
                    mesh.SetUVs(channel, uv);
            }

            mesh.SetIndices(source.GetIndices(submeshIndex), source.GetTopology(submeshIndex), 0, true);
            mesh.bounds = source.GetSubMesh(submeshIndex).bounds;
            return mesh;
        }

        private static void EnsureAssetFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder))
                return;

            string parent = Path.GetDirectoryName(assetFolder)?.Replace('\\', '/');
            string name = Path.GetFileName(assetFolder);
            if (string.IsNullOrEmpty(parent))
                throw new InvalidOperationException($"Parent folder for generated assets is missing: '{parent}'.");
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private sealed class PartDefinition
        {
            public readonly string ObjectName;
            public readonly string MaterialName;

            public PartDefinition(string objectName, string materialName)
            {
                ObjectName = objectName;
                MaterialName = materialName;
            }
        }

        private sealed class GeneratedPart
        {
            public readonly string Name;
            public readonly Mesh Mesh;
            public readonly Material Material;

            public GeneratedPart(string name, Mesh mesh, Material material)
            {
                Name = name;
                Mesh = mesh;
                Material = material;
            }
        }
    }
}
