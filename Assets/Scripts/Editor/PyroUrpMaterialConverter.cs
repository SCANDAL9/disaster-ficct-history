using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using FicctModulo236.Destruction;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Converts PyroParticles Built-in / Legacy materials to URP (Universal Render Pipeline/Particles/Unlit & Lit),
    /// produces managed URP prefab variants in Assets/Resources/PyroURP/Prefabs/,
    /// and populates Assets/Resources/PyroURP/PyroEffectsCatalog.asset for runtime and Standalone builds.
    /// </summary>
    public static class PyroUrpMaterialConverter
    {
        private const string SourceMaterialsDir = "Assets/PyroParticles/Prefab/Materials";
        private const string SourcePrefabsDir = "Assets/PyroParticles/Prefab/Prefab";
        private const string SourceAudioDir = "Assets/PyroParticles/Prefab/Audio";

        private const string UrpMaterialsDir = "Assets/Generated/Materials/PyroURP";
        private const string ResourcesRootDir = "Assets/Resources/PyroURP";
        private const string ResourcesPrefabsDir = "Assets/Resources/PyroURP/Prefabs";
        private const string CatalogAssetPath = "Assets/Resources/PyroURP/PyroEffectsCatalog.asset";

        [MenuItem("Tools/FICCT/Convert PyroParticles To URP Catalog")]
        public static void ConvertAndBuildCatalogMenu()
        {
            string msg = ConvertAndBuildCatalog();
            Debug.Log("[FICCT-PyroURP] " + msg);
        }

        public static string ConvertAndBuildCatalog()
        {
            EnsureFolder("Assets/Generated");
            EnsureFolder("Assets/Generated/Materials");
            EnsureFolder(UrpMaterialsDir);
            EnsureFolder("Assets/Resources");
            EnsureFolder(ResourcesRootDir);
            EnsureFolder(ResourcesPrefabsDir);

            Shader urpParticleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
            if (urpParticleShader == null || urpLitShader == null)
                throw new System.InvalidOperationException("URP shaders (Particles/Unlit or Lit) not found.");

            var matMap = new Dictionary<Material, Material>();
            int convertedCount = 0;

            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { SourceMaterialsDir }))
            {
                string srcPath = AssetDatabase.GUIDToAssetPath(guid);
                Material srcMat = AssetDatabase.LoadAssetAtPath<Material>(srcPath);
                if (srcMat == null) continue;

                string dstPath = $"{UrpMaterialsDir}/{Path.GetFileNameWithoutExtension(srcPath)}_URP.mat";
                Material urpMat = AssetDatabase.LoadAssetAtPath<Material>(dstPath);
                if (urpMat == null)
                {
                    urpMat = new Material(urpParticleShader);
                    AssetDatabase.CreateAsset(urpMat, dstPath);
                }

                string oldShaderName = srcMat.shader != null ? srcMat.shader.name : string.Empty;
                Texture mainTex = srcMat.HasProperty("_MainTex") ? srcMat.GetTexture("_MainTex") : null;
                Color tint = srcMat.HasProperty("_TintColor")
                    ? srcMat.GetColor("_TintColor")
                    : (srcMat.HasProperty("_Color") ? srcMat.GetColor("_Color") : Color.white);

                if (oldShaderName == "Standard")
                {
                    urpMat.shader = urpLitShader;
                    if (mainTex != null) urpMat.SetTexture("_BaseMap", mainTex);
                    urpMat.SetColor("_BaseColor", tint);
                    if (srcMat.HasProperty("_BumpMap") && srcMat.GetTexture("_BumpMap") != null)
                        urpMat.SetTexture("_BumpMap", srcMat.GetTexture("_BumpMap"));
                    if (srcMat.IsKeywordEnabled("_EMISSION") && srcMat.HasProperty("_EmissionColor"))
                    {
                        urpMat.EnableKeyword("_EMISSION");
                        urpMat.SetColor("_EmissionColor", srcMat.GetColor("_EmissionColor"));
                        if (srcMat.HasProperty("_EmissionMap") && srcMat.GetTexture("_EmissionMap") != null)
                            urpMat.SetTexture("_EmissionMap", srcMat.GetTexture("_EmissionMap"));
                    }
                    urpMat.SetFloat("_Surface", 0f);
                    urpMat.renderQueue = (int)RenderQueue.Geometry;
                }
                else
                {
                    urpMat.shader = urpParticleShader;
                    if (mainTex != null) urpMat.SetTexture("_BaseMap", mainTex);
                    urpMat.SetColor("_BaseColor", tint);
                    if (urpMat.HasProperty("_Color")) urpMat.SetColor("_Color", tint);
                    urpMat.SetFloat("_Surface", 1f);
                    urpMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    urpMat.DisableKeyword("_ALPHATEST_ON");
                    urpMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    urpMat.DisableKeyword("_ALPHAMODULATE_ON");
                    urpMat.SetFloat("_ZWrite", 0f);
                    urpMat.SetFloat("_ColorMode", 0f);
                    urpMat.SetOverrideTag("RenderType", "Transparent");
                    urpMat.renderQueue = (int)RenderQueue.Transparent;

                    if (oldShaderName.Contains("Multiply"))
                    {
                        // Smoke: use dark alpha-blended smoke tint for clean URP look without black boxes
                        urpMat.SetFloat("_Blend", 0f); // Alpha
                        urpMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                        urpMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                        Texture whiteSmoke = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PyroParticles/Prefab/Textures/FireParticleCloudWhite.png");
                        if (whiteSmoke != null) urpMat.SetTexture("_BaseMap", whiteSmoke);
                        urpMat.SetColor("_BaseColor", new Color(0.18f, 0.18f, 0.19f, 0.72f));
                    }
                    else if (oldShaderName.Contains("VertexLit"))
                    {
                        urpMat.SetFloat("_Blend", 0f);
                        urpMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                        urpMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    }
                    else
                    {
                        // Additive flames, sparks, fireball, glow: generate real alpha from grayscale on DXT1 textures
                        // so AlphaClip discards dark background corners and eliminates distant square edges over smoke.
                        if (mainTex != null)
                        {
                            string texPath = AssetDatabase.GetAssetPath(mainTex);
                            var texImp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                            if (texImp != null && texImp.alphaSource == TextureImporterAlphaSource.FromInput && !texImp.DoesSourceTextureHaveAlpha())
                            {
                                texImp.alphaSource = TextureImporterAlphaSource.FromGrayScale;
                                texImp.alphaIsTransparency = true;
                                texImp.SaveAndReimport();
                            }
                        }
                        urpMat.SetFloat("_Blend", 2f); // Additive
                        urpMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                        urpMat.SetFloat("_DstBlend", (float)BlendMode.One);
                        urpMat.SetFloat("_AlphaClip", 1f);
                        urpMat.SetFloat("_Cutoff", 0.08f);
                        urpMat.EnableKeyword("_ALPHATEST_ON");
                        if (urpMat.HasProperty("_SoftParticlesEnabled"))
                        {
                            urpMat.SetFloat("_SoftParticlesEnabled", 1f);
                            urpMat.EnableKeyword("_SOFTPARTICLES_ON");
                            if (urpMat.HasProperty("_SoftParticleFadeParams"))
                                urpMat.SetVector("_SoftParticleFadeParams", new Vector4(0f, 1.5f, 0f, 0f));
                        }
                    }
                }

                EditorUtility.SetDirty(urpMat);
                matMap[srcMat] = urpMat;
                convertedCount++;
            }

            // Build managed URP prefab variants in Resources/PyroURP/Prefabs
            var catalog = AssetDatabase.LoadAssetAtPath<PyroEffectsCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<PyroEffectsCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            catalog.fireExplosionPrefab = CreateManagedPrefabVariant("FireExplosion", matMap, stripPyroScripts: true);
            catalog.smallFiresPrefab = CreateManagedPrefabVariant("SmallFires", matMap, stripPyroScripts: true);
            catalog.campFirePrefab = CreateManagedPrefabVariant("CampFire", matMap, stripPyroScripts: true);
            catalog.fireballPrefab = CreateManagedPrefabVariant("Fireball", matMap, stripPyroScripts: false);
            catalog.flamestrikePrefab = CreateManagedPrefabVariant("Flamestrike", matMap, stripPyroScripts: false);
            catalog.flamethrowerPrefab = CreateManagedPrefabVariant("Flamethrower", matMap, stripPyroScripts: true);
            catalog.smokeCloudTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PyroParticles/Prefab/Textures/FireParticleCloudWhite.png");
            catalog.smokeAlphaMaterial = AssetDatabase.LoadAssetAtPath<Material>(UrpMaterialsDir + "/FireParticalSmokeMaterial_URP.mat");

            var explosions = new List<AudioClip>();
            var fireLoops = new List<AudioClip>();
            var fireShoots = new List<AudioClip>();

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SourceAudioDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;

                string n = clip.name;
                if (n.StartsWith("FireExplosion")) explosions.Add(clip);
                else if (n.StartsWith("FireLoop") || n.StartsWith("LargeFire") || n.StartsWith("CampFire")) fireLoops.Add(clip);
                else if (n.StartsWith("FireShoot")) fireShoots.Add(clip);
            }

            catalog.explosionClips = explosions.ToArray();
            catalog.fireLoopClips = fireLoops.ToArray();
            catalog.fireShootClips = fireShoots.ToArray();

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Converted {convertedCount} materials to URP, built 6 prefab variants, and registered {explosions.Count} explosion + {fireLoops.Count} fire loop + {fireShoots.Count} shoot audio clips.";
        }

        private static GameObject CreateManagedPrefabVariant(string prefabName, Dictionary<Material, Material> matMap, bool stripPyroScripts)
        {
            string srcPath = $"{SourcePrefabsDir}/{prefabName}.prefab";
            string dstPath = $"{ResourcesPrefabsDir}/{prefabName}_URP.prefab";
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
            if (src == null) return null;

            GameObject temp = Object.Instantiate(src);
            temp.name = $"{prefabName}_URP";

            try
            {
                foreach (var rend in temp.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = rend.sharedMaterials;
                    bool dirty = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && matMap.TryGetValue(mats[i], out Material mapped))
                        {
                            mats[i] = mapped;
                            dirty = true;
                        }
                    }
                    if (dirty) rend.sharedMaterials = mats;
                }

                if (stripPyroScripts)
                {
                    // Managed directly by DestructionVfxController / InteractiveFireHazard so auto-destroy and global forces don't interfere
                    foreach (var mb in temp.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (mb == null) continue;
                        string ns = mb.GetType().Namespace;
                        if (ns == "DigitalRuby.PyroParticles")
                            Object.DestroyImmediate(mb);
                    }
                }

                // Clear FireLayer if unused on managed children so layer stays Default
                foreach (Transform t in temp.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = 0;
                }

                if (prefabName == "Flamethrower")
                {
                    // Prevent flamethrower loops from emitting while idle in hand before Left Click
                    foreach (var ps in temp.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var main = ps.main;
                        main.playOnAwake = false;
                    }
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, dstPath);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(temp);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folder))
            {
                if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, folder);
            }
        }
    }
}
