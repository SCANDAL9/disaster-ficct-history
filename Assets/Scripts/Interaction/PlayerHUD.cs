using UnityEngine;
using UnityEngine.UI;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Decoupled Canvas (uGUI) Presentation/HUD component for the player character.
    /// Renders floor location badge, camera mode, crosshair, interaction prompt, and controls overlay.
    /// </summary>
    [RequireComponent(typeof(FirstPersonController))]
    public sealed class PlayerHUD : MonoBehaviour
    {
        private const string HelpControlsText =
            "WASD / Stick Izq: Caminar | Shift / L1: Correr | Espacio / Cruz: Saltar\n" +
            "Ratón / Flechas / Stick Der: Girar cámara libremente\n" +
            "C / Ctrl / Círculo: Agacharse | V / R1: Cambiar 1ra / 3ra Persona\n" +
            "E / Cuadrado: Puertas / Ascensores | F / Triángulo: Linterna | H: Ocultar\n" +
            "Teclas 0-4: Ir a Piso 0..4 | 5: Entrada Exterior\n" +
            "Click: Capturar ratón | Esc / Start: Liberar ratón";

        private FirstPersonController _controller;
        private bool _showHelp = true;

        private Canvas _canvas;
        private Image _infoPanel;
        private Text _headerText;
        private Text _helpText;
        private Image _promptPanel;
        private Text _promptText;

        public bool ShowHelp
        {
            get => _showHelp;
            set
            {
                _showHelp = value;
                SyncHelpVisibility();
            }
        }

        public Canvas HudCanvas => _canvas;
        public string HeaderLabel => _headerText != null ? _headerText.text : string.Empty;
        public string PromptLabel => _promptText != null ? _promptText.text : string.Empty;
        public bool IsPromptVisible => _promptPanel != null && _promptPanel.gameObject.activeSelf;

        public void ToggleHelp()
        {
            ShowHelp = !_showHelp;
        }

        public void EnsureUI()
        {
            if (_canvas != null) return;

            _canvas = CanvasHUDBuilder.CreateOverlayCanvas(transform, "PlayerHUD_Canvas", 10);

            // Top-left info & controls panel
            _infoPanel = CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "PlayerInfoPanel",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(18f, -18f),
                new Vector2(540f, 215f),
                new Color(0.06f, 0.08f, 0.11f, 0.76f));

            _headerText = CanvasHUDBuilder.CreateText(
                _infoPanel.transform,
                "HeaderText",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(14f, -38f),
                new Vector2(-14f, -8f),
                18,
                TextAnchor.UpperLeft,
                Color.white);

            _helpText = CanvasHUDBuilder.CreateText(
                _infoPanel.transform,
                "HelpText",
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(14f, 10f),
                new Vector2(-14f, -42f),
                15,
                TextAnchor.UpperLeft,
                new Color(0.88f, 0.91f, 0.96f, 1f));
            _helpText.text = HelpControlsText;

            // Center crosshair
            CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "Crosshair",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(5f, 5f),
                new Color(1f, 1f, 1f, 0.9f));

            // Center interaction prompt
            _promptPanel = CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "PromptPanel",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -26f),
                new Vector2(420f, 38f),
                new Color(0.06f, 0.08f, 0.11f, 0.82f));

            _promptText = CanvasHUDBuilder.CreateText(
                _promptPanel.transform,
                "PromptText",
                Vector2.zero,
                Vector2.one,
                new Vector2(10f, 4f),
                new Vector2(-10f, -4f),
                17,
                TextAnchor.MiddleCenter,
                Color.white);

            _promptPanel.gameObject.SetActive(false);
            SyncHelpVisibility();
        }

        private void Awake()
        {
            _controller = GetComponent<FirstPersonController>();
            EnsureUI();
        }

        private void LateUpdate()
        {
            if (_controller == null) _controller = GetComponent<FirstPersonController>();
            EnsureUI();

            bool active = _controller != null && _controller.enabled;
            if (_canvas.gameObject.activeSelf != active)
                _canvas.gameObject.SetActive(active);

            if (!active) return;

            int currentFloor = Mathf.Clamp(Mathf.FloorToInt((transform.position.y + 0.5f) / BuildingSpec.FloorHeight), 0, 4);
            string floorLabel = currentFloor == 0 ? "Planta Baja (0)" : $"Piso {currentFloor}";
            if (transform.position.z < 0f || Mathf.Abs(transform.position.x) > BuildingSpec.HalfWidth)
                floorLabel = "Exterior (Campus / Parqueo / Plaza)";

            string camMode = _controller.IsThirdPerson ? "3ra Persona" : "1ra Persona";
            _headerText.text = $"<b>Módulo 236 - FICCT</b> | {floorLabel} | {camMode}";

            string prompt = _controller.ActivePrompt;
            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            if (_promptPanel.gameObject.activeSelf != hasPrompt)
                _promptPanel.gameObject.SetActive(hasPrompt);

            if (hasPrompt)
                _promptText.text = prompt;
        }

        private void SyncHelpVisibility()
        {
            if (_helpText != null)
                _helpText.gameObject.SetActive(_showHelp);

            if (_infoPanel != null)
            {
                var rt = _infoPanel.rectTransform;
                rt.sizeDelta = new Vector2(540f, _showHelp ? 215f : 44f);
            }
        }
    }
}
