using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Decoupled Presentation/HUD component for drivable vehicles.
    /// Renders dashboard instruments: speed, gear, RPM, headlights status, and driving controls.
    /// </summary>
    [RequireComponent(typeof(DriveableVehicle))]
    public sealed class VehicleHUD : MonoBehaviour
    {
        private DriveableVehicle _vehicle;

        private void Awake()
        {
            _vehicle = GetComponent<DriveableVehicle>();
        }

        private void OnGUI()
        {
            if (_vehicle == null || !_vehicle.IsBeingDriven) return;

            float speedKmh = _vehicle.CurrentSpeedKmh;
            string gear = _vehicle.CurrentGear;
            string lightsText = _vehicle.HeadlightsOn ? "<color=#88FF88>ON</color>" : "<color=#888888>OFF</color>";

            // Dashboard HUD Box
            GUI.Box(new Rect(Screen.width * 0.5f - 210, Screen.height - 110, 420, 95), "");

            GUI.Label(new Rect(Screen.width * 0.5f - 195, Screen.height - 105, 390, 26),
                $"<b>{_vehicle.VehicleName.ToUpper()}</b>  |  Marcha: <b>[{gear}]</b>  |  Luces: {lightsText}");

            GUI.Label(new Rect(Screen.width * 0.5f - 195, Screen.height - 78, 390, 32),
                $"<size=22><b>{speedKmh:0}</b></size> <size=13>KM/H</size>    |  RPM: {_vehicle.EngineRpm:0}");

            GUI.Label(new Rect(Screen.width * 0.5f - 195, Screen.height - 46, 390, 26),
                "<size=11>WASD: Conducir | Espacio: Freno de mano | F: Luces | H: Bocina | <b>[E] Salir</b></size>");
        }
    }
}
