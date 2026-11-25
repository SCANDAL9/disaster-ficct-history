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
        private const float InfoPanelWidth = 740f;

        private const string HelpControlsText =
            "<color=#93C5FD><b>Movimiento:</b></color> WASD / Stick Izq   ·   <color=#93C5FD><b>Correr:</b></color> Shift / L1   ·   <color=#93C5FD><b>Saltar:</b></color> Espacio / Cruz\n" +
            "<color=#93C5FD><b>Cámara:</b></color> Ratón / Flechas / Stick Der   ·   <color=#93C5FD><b>Agacharse:</b></color> C / Ctrl / Círculo\n" +
            "<color=#93C5FD><b>Vista:</b></color> V / R1 (1ra / 3ra)   ·   <color=#93C5FD><b>Interactuar:</b></color> E / Cuadrado   ·   <color=#93C5FD><b>Linterna:</b></color> F / Triángulo\n" +
            "<color=#93C5FD><b>Atajos de piso:</b></color> 0–4 (Piso 0..4)  |  5 (Exterior)   ·   <color=#93C5FD><b>Ratón:</b></color> Click / Esc";

        private FirstPersonController _controller;
        private bool _showHelp;

        private Canvas _canvas;
        private Image _infoPanel;
        private Text _headerText;
        private Image _divider;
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

            // Top-left info & controls panel (auto-sized via VerticalLayoutGroup so header and help never overlap)
            _infoPanel = CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "PlayerInfoPanel",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(18f, -18f),
                new Vector2(InfoPanelWidth, 44f),
                new Color(0.06f, 0.08f, 0.11f, 0.80f));

            var layout = _infoPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 10, 10);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = _infoPanel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _headerText = CanvasHUDBuilder.CreateText(
                _infoPanel.transform,
                "HeaderText",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                Vector2.zero,
                Vector2.zero,
                16,
                TextAnchor.MiddleLeft,
                Color.white);
            _headerText.supportRichText = true;
            _headerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _headerText.verticalOverflow = VerticalWrapMode.Overflow;

            var dividerGo = new GameObject("HeaderDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dividerGo.transform.SetParent(_infoPanel.transform, false);
            _divider = dividerGo.GetComponent<Image>();
            _divider.color = new Color(1f, 1f, 1f, 0.14f);
            _divider.raycastTarget = false;
            var dividerLayout = dividerGo.GetComponent<LayoutElement>();
            dividerLayout.minHeight = 1f;
            dividerLayout.preferredHeight = 1f;

            _helpText = CanvasHUDBuilder.CreateText(
                _infoPanel.transform,
                "HelpText",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                Vector2.zero,
                Vector2.zero,
                14,
                TextAnchor.UpperLeft,
                new Color(0.88f, 0.91f, 0.96f, 1f));
            _helpText.supportRichText = true;
            _helpText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _helpText.verticalOverflow = VerticalWrapMode.Overflow;
            _helpText.lineSpacing = 1.32f;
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
            string toggleHint = _showHelp
                ? "<color=#93C5FD>[H] Ocultar</color>"
                : "<color=#93C5FD>[H] Controles</color>";
            _headerText.text = $"<b>Módulo 236 - FICCT</b>  ·  {floorLabel}  ·  {camMode}  ·  {toggleHint}";

            string prompt = _controller.ActivePrompt;
            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            if (_promptPanel.gameObject.activeSelf != hasPrompt)
                _promptPanel.gameObject.SetActive(hasPrompt);

            if (hasPrompt)
                _promptText.text = prompt;
        }

        private void SyncHelpVisibility()
        {
            if (_divider != null)
                _divider.gameObject.SetActive(_showHelp);

            if (_helpText != null)
                _helpText.gameObject.SetActive(_showHelp);

            if (_infoPanel != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_infoPanel.rectTransform);
        }
    }
}
