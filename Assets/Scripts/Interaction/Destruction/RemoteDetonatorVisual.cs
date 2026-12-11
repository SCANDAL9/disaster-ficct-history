using UnityEngine;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Builds and animates the recognizable 3D appearance of the experimental remote detonator:
    /// rectangular body, large central red button, metallic antenna, and status LED.
    /// </summary>
    public sealed class RemoteDetonatorVisual : MonoBehaviour
    {
        private Transform _redButton;
        private Renderer _ledRenderer;
        private Material _ledMat;
        private bool _activated;

        public static GameObject CreateWorldModel(string name = "Pickup_MandoDestruccion")
        {
            var root = new GameObject(name);
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material MakeMat(Color c, float metallic = 0.1f, float smoothness = 0.5f)
            {
                var m = new Material(sh) { color = c };
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
                return m;
            }

            // 1. Rectangular body
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "RemoteBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            body.transform.localScale = new Vector3(0.24f, 0.10f, 0.38f);
            body.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(0.14f, 0.15f, 0.18f), 0.2f, 0.45f);

            // 2. Large central red button
            var btn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            btn.name = "RedButton";
            btn.transform.SetParent(root.transform, false);
            btn.transform.localPosition = new Vector3(0f, 0.12f, -0.02f);
            btn.transform.localScale = new Vector3(0.12f, 0.03f, 0.12f);
            btn.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(0.88f, 0.10f, 0.10f), 0.05f, 0.7f);
            DestroyImmediate(btn.GetComponent<Collider>());

            // 3. Metallic antenna
            var ant = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ant.name = "Antenna";
            ant.transform.SetParent(root.transform, false);
            ant.transform.localPosition = new Vector3(0.07f, 0.22f, 0.14f);
            ant.transform.localScale = new Vector3(0.022f, 0.16f, 0.022f);
            ant.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(0.75f, 0.78f, 0.82f), 0.85f, 0.85f);
            DestroyImmediate(ant.GetComponent<Collider>());

            // 4. Indicator LED
            var led = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            led.name = "StatusLED";
            led.transform.SetParent(root.transform, false);
            led.transform.localPosition = new Vector3(-0.07f, 0.115f, 0.12f);
            led.transform.localScale = new Vector3(0.045f, 0.035f, 0.045f);
            var ledMat = MakeMat(new Color(0.2f, 0.95f, 0.3f), 0f, 0.9f);
            if (ledMat.HasProperty("_EmissionColor"))
            {
                ledMat.EnableKeyword("_EMISSION");
                ledMat.SetColor("_EmissionColor", new Color(0.2f, 0.95f, 0.3f) * 1.5f);
            }
            led.GetComponent<Renderer>().sharedMaterial = ledMat;
            DestroyImmediate(led.GetComponent<Collider>());

            var vis = root.AddComponent<RemoteDetonatorVisual>();
            vis._redButton = btn.transform;
            vis._ledRenderer = led.GetComponent<Renderer>();
            vis._ledMat = ledMat;
            return root;
        }

        public void SetActivatedVisual(bool active)
        {
            _activated = active;
            if (_redButton != null)
                _redButton.localPosition = new Vector3(0f, active ? 0.10f : 0.12f, -0.02f);
            if (_ledMat != null)
            {
                Color c = active ? new Color(1f, 0.15f, 0.1f) : new Color(0.2f, 0.95f, 0.3f);
                _ledMat.color = c;
                if (_ledMat.HasProperty("_EmissionColor"))
                    _ledMat.SetColor("_EmissionColor", c * 2.2f);
            }
        }
    }
}
