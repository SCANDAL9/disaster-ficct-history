using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Creates and caches physically plausible materials matching the reference photos
    /// of Módulo 236 (coral-red frame, white concrete, charcoal elevator wall, tiles, etc.).
    /// Automatically adapts to Built-in Standard or URP Lit shaders.
    /// </summary>
    public sealed class MaterialLibrary
    {
        private readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();
        private readonly Shader _opaqueShader;

        public IReadOnlyDictionary<string, Material> CachedMaterials => _cache;

        public MaterialLibrary()
        {
            _opaqueShader = DetectLitShader();
        }

        public Material CoralRed => GetOrCreate("CoralRed", new Color(0.87f, 0.34f, 0.28f), 0.22f, 0.0f);
        public Material WhiteConcrete => GetOrCreate("WhiteConcrete", new Color(0.93f, 0.92f, 0.89f), 0.18f, 0.0f);
        public Material WarmWall => GetOrCreate("WarmWall", new Color(0.96f, 0.96f, 0.94f), 0.15f, 0.0f);
        public Material CharcoalGray => GetOrCreate("CharcoalGray", new Color(0.22f, 0.24f, 0.26f), 0.25f, 0.05f);
        public Material PorticoGray => GetOrCreate("PorticoGray", new Color(0.30f, 0.32f, 0.34f), 0.22f, 0.02f);
        public Material TileFloor => GetOrCreate("TileFloor", new Color(0.75f, 0.77f, 0.78f), 0.55f, 0.05f);
        public Material BathroomTile => GetOrCreate("BathroomTile", new Color(0.84f, 0.87f, 0.89f), 0.65f, 0.05f);
        public Material AluminumMetal => GetOrCreate("AluminumMetal", new Color(0.72f, 0.74f, 0.76f), 0.70f, 0.80f);
        public Material DarkMetal => GetOrCreate("DarkMetal", new Color(0.16f, 0.17f, 0.19f), 0.55f, 0.75f);
        public Material WoodBrown => GetOrCreate("WoodBrown", new Color(0.36f, 0.21f, 0.12f), 0.38f, 0.0f);
        public Material DarkWoodDoor => GetOrCreate("DarkWoodDoor", new Color(0.28f, 0.16f, 0.10f), 0.35f, 0.0f);
        public Material CreamElevatorDoor => GetOrCreate("CreamElevatorDoor", new Color(0.86f, 0.85f, 0.79f), 0.50f, 0.35f);
        public Material RoyalBlue => GetOrCreate("RoyalBlue", new Color(0.10f, 0.28f, 0.66f), 0.20f, 0.0f);
        public Material CampusBlueRoof => GetOrCreate("CampusBlueRoof", new Color(0.16f, 0.43f, 0.72f), 0.45f, 0.35f);
        public Material DeskWhite => GetOrCreate("DeskWhite", new Color(0.95f, 0.96f, 0.97f), 0.40f, 0.05f);
        public Material MonitorScreen => GetOrCreate("MonitorScreen", new Color(0.08f, 0.13f, 0.20f), 0.80f, 0.10f);
        public Material BlackboardGreen => GetOrCreate("BlackboardGreen", new Color(0.12f, 0.28f, 0.19f), 0.25f, 0.0f);
        public Material Whiteboard => GetOrCreate("Whiteboard", new Color(0.96f, 0.97f, 0.98f), 0.78f, 0.0f);
        public Material CeramicWhite => GetOrCreate("CeramicWhite", new Color(0.96f, 0.97f, 0.98f), 0.82f, 0.05f);
        public Material CorrugatedRoof => GetOrCreate("CorrugatedRoof", new Color(0.76f, 0.77f, 0.75f), 0.35f, 0.45f);
        public Material RedBrickPlaza => GetOrCreate("RedBrickPlaza", new Color(0.67f, 0.31f, 0.23f), 0.15f, 0.0f);
        public Material DirtParking => GetOrCreate("DirtParking", new Color(0.55f, 0.43f, 0.31f), 0.08f, 0.0f);
        public Material AsphaltRoad => GetOrCreate("AsphaltRoad", new Color(0.24f, 0.25f, 0.26f), 0.18f, 0.0f);
        public Material YellowCurb => GetOrCreate("YellowCurb", new Color(0.92f, 0.74f, 0.16f), 0.20f, 0.0f);
        public Material GrassGreen => GetOrCreate("GrassGreen", new Color(0.24f, 0.47f, 0.19f), 0.10f, 0.0f);
        public Material FoliageGreen => GetOrCreate("FoliageGreen", new Color(0.17f, 0.39f, 0.15f), 0.12f, 0.0f);
        public Material TreeTrunk => GetOrCreate("TreeTrunk", new Color(0.35f, 0.25f, 0.17f), 0.10f, 0.0f);
        public Material CorkBoard => GetOrCreate("CorkBoard", new Color(0.72f, 0.54f, 0.35f), 0.10f, 0.0f);
        public Material BolivianRed => GetOrCreate("BolivianRed", new Color(0.82f, 0.13f, 0.14f), 0.2f, 0f);
        public Material BolivianYellow => GetOrCreate("BolivianYellow", new Color(0.96f, 0.81f, 0.14f), 0.2f, 0f);
        public Material BolivianGreen => GetOrCreate("BolivianGreen", new Color(0.08f, 0.48f, 0.22f), 0.2f, 0f);
        public Material MuralBlue => GetOrCreate("MuralBlue", new Color(0.10f, 0.23f, 0.55f), 0.2f, 0f);
        public Material MuralGold => GetOrCreate("MuralGold", new Color(0.84f, 0.67f, 0.22f), 0.35f, 0.2f);

        public Material ClearGlass => GetTransparent("ClearGlass", new Color(0.64f, 0.78f, 0.86f, 0.36f), 0.90f);
        public Material GreenGlass => GetTransparent("GreenGlass", new Color(0.34f, 0.60f, 0.54f, 0.48f), 0.88f);
        public Material FluorescentGlow => GetEmissive("FluorescentGlow", Color.white, new Color(0.95f, 0.98f, 1.0f) * 1.6f);

        public Material GetCarPaint(int index)
        {
            Color[] colors =
            {
                new Color(0.88f, 0.89f, 0.91f),
                new Color(0.20f, 0.22f, 0.25f),
                new Color(0.72f, 0.15f, 0.16f),
                new Color(0.16f, 0.32f, 0.58f),
                new Color(0.55f, 0.58f, 0.60f)
            };
            int idx = Mathf.Abs(index) % colors.Length;
            return GetOrCreate($"CarPaint_{idx}", colors[idx], 0.78f, 0.35f);
        }

        private Material GetOrCreate(string key, Color color, float smoothness, float metallic)
        {
            if (_cache.TryGetValue(key, out Material existing))
                return existing;

            var mat = new Material(_opaqueShader) { name = key };
            SetColor(mat, color);
            SetSurfaceParams(mat, smoothness, metallic);
            _cache[key] = mat;
            return mat;
        }

        private Material GetTransparent(string key, Color color, float smoothness)
        {
            if (_cache.TryGetValue(key, out Material existing))
                return existing;

            var mat = new Material(_opaqueShader) { name = key };
            SetColor(mat, color);
            SetSurfaceParams(mat, smoothness, 0.08f);
            ConfigureTransparency(mat);
            _cache[key] = mat;
            return mat;
        }

        private Material GetEmissive(string key, Color color, Color emission)
        {
            if (_cache.TryGetValue(key, out Material existing))
                return existing;

            var mat = new Material(_opaqueShader) { name = key };
            SetColor(mat, color);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emission);
            _cache[key] = mat;
            return mat;
        }

        private static Shader DetectLitShader()
        {
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLit != null) return urpLit;
            }
            Shader standard = Shader.Find("Standard");
            return standard != null ? standard : Shader.Find("Diffuse");
        }

        private static void SetColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        private static void SetSurfaceParams(Material mat, float smoothness, float metallic)
        {
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        }

        private static void ConfigureTransparency(Material mat)
        {
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
            }
            if (mat.HasProperty("_Mode"))
            {
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
