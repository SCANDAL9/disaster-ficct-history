using FicctModulo236.Interaction;
using UnityEngine;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Builds and animates the recognizable 3D appearance of the experimental remote detonator:
    /// beveled industrial console housing, rubber side grips, yellow/black hazard button bezel,
    /// large central red button, small OLED status screen, telescopic antenna, and status LED.
    /// </summary>
    public sealed class RemoteDetonatorVisual : MonoBehaviour
    {
        private Transform _redButton;
        private Material _ledMat;

        public static GameObject CreateWorldModel(string name = "Pickup_MandoDestruccion")
        {
            var root = new GameObject(name);

            var housingMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.18f, 0.20f, 0.24f), 0.35f, 0.55f, "Metal008_AmbientCG");
            var rubberMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.09f, 0.10f, 0.11f), 0.08f, 0.35f);
            var hazardYellow = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.94f, 0.76f, 0.10f), 0.15f, 0.55f);
            var redBtnMat = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(0.92f, 0.10f, 0.10f), 0.08f, 0.75f, emission: new Color(0.45f, 0.04f, 0.04f));
            var chromeMat = ProceduralPropMeshUtility.MakePbrMaterial(new Color(0.80f, 0.83f, 0.87f), 0.90f, 0.85f);
            var screenMat = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(0.10f, 0.24f, 0.18f), 0.05f, 0.85f, emission: new Color(0.15f, 0.72f, 0.35f) * 0.9f);
            var ledMat = ProceduralPropMeshUtility.MakePbrMaterial(
                new Color(0.20f, 0.95f, 0.30f), 0f, 0.9f, emission: new Color(0.20f, 0.95f, 0.30f) * 1.8f);

            // 1. Beveled industrial casing + side rubber grips
            var bodyMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.24f, 0.36f, 0.088f, 0.025f, 4, "DetonatorBody", 0.010f);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "RemoteBody", bodyMesh, new Vector3(0f, 0.044f, 0f), Quaternion.identity, housingMat, keepCollider: true);

            var gripMesh = ProceduralPropMeshUtility.CreateRoundedRectExtrusionMesh(0.024f, 0.24f, 0.068f, 0.008f, 2, "DetonatorGrip");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Grip_L", gripMesh, new Vector3(-0.122f, 0.044f, -0.02f), Quaternion.identity, rubberMat);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Grip_R", gripMesh, new Vector3(0.122f, 0.044f, -0.02f), Quaternion.identity, rubberMat);

            // 2. Hazard yellow collar + large domed red button
            var collarMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.072f, 0.016f, 0.002f, 20, 1, "HazardCollar");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "HazardCollar", collarMesh, new Vector3(0f, 0.086f, -0.035f), Quaternion.identity, hazardYellow);

            var btnMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.056f, 0.020f, 0.014f, 20, 3, "RedButton");
            var btn = ProceduralPropMeshUtility.CreateMeshPart(root.transform, "RedButton", btnMesh, new Vector3(0f, 0.096f, -0.035f), Quaternion.identity, redBtnMat);

            // 3. Small armed OLED readout above button
            var screenMesh = ProceduralPropMeshUtility.CreateBeveledBoxMesh(new Vector3(0.11f, 0.008f, 0.055f), 0.002f, "ArmedScreen");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "StatusScreen", screenMesh, new Vector3(-0.02f, 0.090f, 0.095f), Quaternion.identity, screenMat);

            // 4. Telescopic metallic antenna with red tip
            var antBase = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.016f, 0.032f, 0.002f, 12, 1, "AntBase");
            var antRod = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.007f, 0.22f, 0.003f, 10, 1, "AntRod");
            var antTip = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.012f, 0.010f, 0.008f, 12, 2, "AntTip");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "AntennaBase", antBase, new Vector3(0.085f, 0.086f, 0.14f), Quaternion.identity, rubberMat);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "Antenna", antRod, new Vector3(0.085f, 0.115f, 0.14f), Quaternion.identity, chromeMat);
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "AntennaTip", antTip, new Vector3(0.085f, 0.335f, 0.14f), Quaternion.identity, redBtnMat);

            // 5. Status LED
            var ledMesh = ProceduralPropMeshUtility.CreateDomedCylinderMesh(0.015f, 0.008f, 0.008f, 14, 2, "StatusLED");
            ProceduralPropMeshUtility.CreateMeshPart(root.transform, "StatusLED", ledMesh, new Vector3(-0.085f, 0.088f, 0.135f), Quaternion.identity, ledMat);

            var vis = root.AddComponent<RemoteDetonatorVisual>();
            vis._redButton = btn.transform;
            vis._ledMat = ledMat;
            return root;
        }

        public void SetActivatedVisual(bool active)
        {
            if (_redButton != null)
                _redButton.localPosition = new Vector3(0f, active ? 0.086f : 0.096f, -0.035f);
            if (_ledMat != null)
            {
                Color c = active ? new Color(1f, 0.15f, 0.1f) : new Color(0.2f, 0.95f, 0.3f);
                _ledMat.color = c;
                if (_ledMat.HasProperty("_BaseColor")) _ledMat.SetColor("_BaseColor", c);
                if (_ledMat.HasProperty("_EmissionColor"))
                    _ledMat.SetColor("_EmissionColor", c * 2.4f);
            }
        }
    }
}
