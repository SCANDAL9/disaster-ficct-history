using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Shared helper for placing fluorescent light fixtures and optional point lights across interior spaces.
    /// </summary>
    public static class InteriorLightingHelper
    {
        public static void AddCeilingLight(Transform parent, Vector3 pos, Material glowMaterial, bool withPointLight)
        {
            MeshHelper.CreateBox("FluorescentTube", parent, pos, new Vector3(0.18f, 0.05f, 1.25f), glowMaterial, false);
            if (withPointLight)
            {
                var lightObj = new GameObject("CeilingPointLight");
                lightObj.transform.SetParent(parent, false);
                lightObj.transform.localPosition = pos - new Vector3(0f, 0.45f, 0f);
                var light = lightObj.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.96f, 0.98f, 1.0f);
                light.intensity = 1.05f;
                light.range = 15f;
            }
        }
    }
}
