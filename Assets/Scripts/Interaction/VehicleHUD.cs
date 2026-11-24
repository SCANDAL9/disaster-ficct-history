using UnityEngine;
using UnityEngine.UI;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Decoupled Canvas (uGUI) Presentation/HUD component for drivable vehicles.
    /// Renders dashboard instruments: speed, gear, RPM, headlights status, and driving controls.
    /// </summary>
    [RequireComponent(typeof(DriveableVehicle))]
    public sealed class VehicleHUD : MonoBehaviour
    {
        private const string DrivingHintsText =
            "WASD / R2-L2: Conducir | Espacio / Círculo: Freno de mano | L / Triángulo: Luces | H / L1: Bocina | <b>[E / Cuadrado] Salir</b>";

        private DriveableVehicle _vehicle;
        private Canvas _canvas;
        private Text _statusText;
        private Text _speedText;

        public Canvas HudCanvas => _canvas;
        public string StatusLabel => _statusText != null ? _statusText.text : string.Empty;
        public string SpeedLabel => _speedText != null ? _speedText.text : string.Empty;

        public void EnsureUI()
        {
            if (_canvas != null) return;

            _canvas = CanvasHUDBuilder.CreateOverlayCanvas(transform, "VehicleHUD_Canvas", 15);

            var dashPanel = CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "VehicleDashboardPanel",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 22f),
                new Vector2(640f, 128f),
                new Color(0.05f, 0.07f, 0.10f, 0.84f));

            _statusText = CanvasHUDBuilder.CreateText(
                dashPanel.transform,
                "VehicleStatusText",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(16f, -38f),
                new Vector2(-16f, -8f),
                18,
                TextAnchor.MiddleLeft,
                Color.white);

            _speedText = CanvasHUDBuilder.CreateText(
                dashPanel.transform,
                "VehicleSpeedText",
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(16f, 38f),
                new Vector2(-16f, -40f),
                20,
                TextAnchor.MiddleLeft,
                new Color(0.92f, 0.96f, 1f, 1f));

            var hintsText = CanvasHUDBuilder.CreateText(
                dashPanel.transform,
                "VehicleHintsText",
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(16f, 8f),
                new Vector2(-16f, 36f),
                14,
                TextAnchor.MiddleLeft,
                new Color(0.82f, 0.86f, 0.92f, 1f));
            hintsText.text = DrivingHintsText;

            _canvas.gameObject.SetActive(false);
        }

        private void Awake()
        {
            _vehicle = GetComponent<DriveableVehicle>();
            EnsureUI();
        }

        private void LateUpdate()
        {
            if (_vehicle == null) _vehicle = GetComponent<DriveableVehicle>();
            EnsureUI();

            bool driving = _vehicle != null && _vehicle.IsBeingDriven;
            if (_canvas.gameObject.activeSelf != driving)
                _canvas.gameObject.SetActive(driving);

            if (!driving) return;

            float speedKmh = _vehicle.CurrentSpeedKmh;
            string gear = _vehicle.CurrentGear;
            string lightsText = _vehicle.HeadlightsOn ? "<color=#88FF88>ON</color>" : "<color=#888888>OFF</color>";

            _statusText.text = $"<b>{_vehicle.VehicleName.ToUpper()}</b>  |  Marcha: <b>[{gear}]</b>  |  Luces: {lightsText}";
            _speedText.text = $"<size=28><b>{speedKmh:0}</b></size> <size=16>KM/H</size>    |  RPM: {_vehicle.EngineRpm:0}";
        }
    }
}
