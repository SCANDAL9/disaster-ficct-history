using UnityEngine;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Decoupled Presentation/HUD component for the player character.
    /// Renders floor location badge, camera mode, crosshair, interaction prompt, and controls overlay.
    /// </summary>
    [RequireComponent(typeof(FirstPersonController))]
    public sealed class PlayerHUD : MonoBehaviour
    {
        private FirstPersonController _controller;
        private bool _showHelp = true;

        public bool ShowHelp
        {
            get => _showHelp;
            set => _showHelp = value;
        }

        public void ToggleHelp()
        {
            _showHelp = !_showHelp;
        }

        private void Awake()
        {
            _controller = GetComponent<FirstPersonController>();
        }

        private void OnGUI()
        {
            if (_controller == null || !_controller.enabled) return;

            int currentFloor = Mathf.Clamp(Mathf.FloorToInt((transform.position.y + 0.5f) / BuildingSpec.FloorHeight), 0, 4);
            string floorLabel = currentFloor == 0 ? "Planta Baja (0)" : $"Piso {currentFloor}";
            if (transform.position.z < 0f || Mathf.Abs(transform.position.x) > BuildingSpec.HalfWidth)
                floorLabel = "Exterior (Campus / Parqueo / Plaza)";

            string camMode = _controller.IsThirdPerson ? "3ra Persona" : "1ra Persona";
            GUI.Box(new Rect(14, 14, 380, _showHelp ? 162 : 34), "");
            GUI.Label(new Rect(24, 20, 360, 24), $"<b>Módulo 236 - FICCT</b> | {floorLabel} | {camMode}");

            if (_showHelp)
            {
                GUI.Label(new Rect(24, 46, 360, 120),
                    "WASD: Caminar | Shift: Correr | Espacio: Saltar\n" +
                    "Ratón / Flechas [← ↑ ↓ →]: Girar cámara libremente\n" +
                    "C / Ctrl: Agacharse | V: Cambiar 1ra / 3ra Persona\n" +
                    "E: Puertas / Ascensores | F: Linterna | H: Ocultar\n" +
                    "Teclas 0-4: Ir a Piso 0..4 | 5: Entrada Exterior\n" +
                    "Click: Capturar ratón | Esc: Liberar ratón");
            }

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.Box(new Rect(cx - 2f, cy - 2f, 4f, 4f), "");

            string prompt = _controller.ActivePrompt;
            if (!string.IsNullOrEmpty(prompt))
                GUI.Box(new Rect(cx - 170f, cy + 22f, 340f, 30f), prompt);
        }
    }
}
