using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShadowResolution = UnityEngine.Rendering.Universal.ShadowResolution;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Creates, configures, and activates the balanced Universal Render Pipeline (URP) asset,
    /// renderer data, and Global Volume post-processing profile, with a clean fallback to Built-in.
    /// </summary>
    public static class FicctUrpPipelineSetup
    {
        public const string UrpFolder = "Assets/Settings/URP";
        public const string RendererAssetPath = UrpFolder + "/URP_Balanced_Renderer.asset";
        public const string PipelineAssetPath = UrpFolder + "/URP_Balanced_Pipeline.asset";
        public const string VolumeProfilePath = UrpFolder + "/FICCT_PostProcess_Profile.asset";

        [MenuItem("FICCT/Rendering/Enable URP Balanced Pipeline")]
        public static UniversalRenderPipelineAsset EnsureUrpPipelineConfigured()
        {
            EnsureFolder(UrpFolder);

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
            }

            var pipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipelineAsset == null)
            {
                pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipelineAsset, PipelineAssetPath);
            }

            // Configure balanced PBR profile (HDR for ACES/Bloom, 2x MSAA, 2-cascade shadows)
            pipelineAsset.supportsHDR = true;
            pipelineAsset.msaaSampleCount = 2;
            pipelineAsset.shadowDistance = 55f;
            pipelineAsset.shadowCascadeCount = 2;
            pipelineAsset.mainLightShadowmapResolution = (int)ShadowResolution._2048;
            pipelineAsset.additionalLightsShadowmapResolution = (int)ShadowResolution._1024;
            pipelineAsset.supportsCameraOpaqueTexture = false;
            pipelineAsset.supportsCameraDepthTexture = false;
            EditorUtility.SetDirty(pipelineAsset);

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            QualitySettings.renderPipeline = pipelineAsset;
            UpgradeGeneratedMaterialsToUrp();
            AssetDatabase.SaveAssets();

            Debug.Log($"[FICCT-URP] Active render pipeline set to {PipelineAssetPath}");
            return pipelineAsset;
        }

        public static int UpgradeGeneratedMaterialsToUrp()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return 0;

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Generated/Materials" });
            int upgraded = 0;
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null || mat.shader == urpLit) continue;

                Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Vector2 texScale = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : Vector2.one;
                float smoothness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.25f;
                float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
                bool isTransparent = mat.HasProperty("_Mode") && mat.GetFloat("_Mode") >= 2.5f;
                bool hasEmission = mat.IsKeywordEnabled("_EMISSION") && mat.HasProperty("_EmissionColor");
                Color emission = hasEmission ? mat.GetColor("_EmissionColor") : Color.black;

                mat.shader = urpLit;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mainTex != null && mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", mainTex);
                    mat.SetTextureScale("_BaseMap", texScale);
                }
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

                if (isTransparent && mat.HasProperty("_Surface"))
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                }

                if (hasEmission && mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emission);
                }

                EditorUtility.SetDirty(mat);
                upgraded++;
            }

            if (upgraded > 0)
                Debug.Log($"[FICCT-URP] Upgraded {upgraded} material(s) in Assets/Generated/Materials to URP/Lit.");
            return upgraded;
        }

        [MenuItem("FICCT/Rendering/Switch to Built-in Pipeline (Fallback)")]
        public static void SwitchToBuiltInFallback()
        {
            GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
            AssetDatabase.SaveAssets();
            Debug.Log("[FICCT-URP] Reverted active render pipeline to Built-in (fallback).");
        }

        public static Volume EnsureGlobalPostProcessVolume(Transform parent)
        {
            EnsureFolder(UrpFolder);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet(out Tonemapping tonemapping))
                tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet(out Bloom bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.65f);

            if (!profile.TryGet(out Vignette vignette))
                vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var volObj = new GameObject("GlobalPostProcessVolume");
            volObj.transform.SetParent(parent, false);
            var volume = volObj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
            return volume;
        }

        public static void ConfigureCameraForUrp(Camera cam)
        {
            if (cam == null) return;
            var camData = cam.GetComponent<UniversalAdditionalCameraData>()
                          ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.None;
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string[] parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
