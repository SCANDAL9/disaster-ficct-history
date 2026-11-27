using System;
using UnityEngine;
using UnityEngine.UI;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Decoupled Canvas (uGUI) Presentation/HUD component for the player character.
    /// Renders floor location badge, camera mode, crosshair, interaction prompt,
    /// and a full-featured commercial-grade modal Settings & Pause Menu (ESC / Gamepad Start).
    /// </summary>
    [RequireComponent(typeof(FirstPersonController))]
    public sealed class PlayerHUD : MonoBehaviour
    {
        private const float InfoPanelWidth = 740f;

        private const string HelpControlsText =
            "<color=#93C5FD><b>Movimiento:</b></color> WASD / Stick Izq   ·   <color=#93C5FD><b>Correr:</b></color> Shift / L1   ·   <color=#93C5FD><b>Saltar:</b></color> Espacio / Cruz\n" +
            "<color=#93C5FD><b>Cámara:</b></color> Ratón / Flechas / Stick Der   ·   <color=#93C5FD><b>Agacharse:</b></color> C / Ctrl / Círculo\n" +
            "<color=#93C5FD><b>Vista:</b></color> V / R1 (1ra / 3ra)   ·   <color=#93C5FD><b>Interactuar:</b></color> E / Cuadrado   ·   <color=#93C5FD><b>Linterna:</b></color> F / Triángulo\n" +
            "<color=#93C5FD><b>Menú / Opciones:</b></color> ESC / Start   ·   <color=#93C5FD><b>Texturas:</b></color> T   ·   <color=#93C5FD><b>Atajos piso:</b></color> 0–4 (P0..4) | 5 (Ext)";

        private FirstPersonController _controller;
        private bool _showHelp;

        private Canvas _canvas;
        private Image _infoPanel;
        private Text _headerText;
        private Image _divider;
        private Text _helpText;
        private Image _promptPanel;
        private Text _promptText;

        // Modal Settings / Pause Menu elements
        private Image _modalDimmer;
        private Image _optionsPanel;
        private Text _optionsTitle;
        private Text _optionsSubtitle;
        private Button _closeBtn;

        // Tabs
        private Button[] _tabButtons;
        private Image[] _tabButtonImgs;
        private Text[] _tabButtonTexts;
        private int _currentTab = 0;

        // Tab 0: Texturas y Shaders
        private GameObject _tab0Group;
        private Button _opt1Btn;
        private Image _opt1BtnImg;
        private Text _opt1BtnText;
        private Button _opt2Btn;
        private Image _opt2BtnImg;
        private Text _opt2BtnText;
        private Text _themeStatusText;
        private Button _flashlightBtn;
        private Text _flashlightBtnText;
        private Button _shadowsBtn;
        private Text _shadowsBtnText;
        private Button _camModeBtn;
        private Text _camModeBtnText;
        private TextureThemeSwitcher _themeSwitcher;

        // Tab 1: Pantalla y Calidad
        private GameObject _tab1Group;
        private Button[] _qualityBtns;
        private Image[] _qualityBtnImgs;
        private Button _fullscreenBtn;
        private Text _fullscreenBtnText;
        private Button _vsyncBtn;
        private Text _vsyncBtnText;
        private Button[] _fovBtns;
        private Image[] _fovBtnImgs;

        // Tab 2: Audio y Sonido
        private GameObject _tab2Group;
        private Button[] _volumeBtns;
        private Image[] _volumeBtnImgs;
        private Text _volumeStatusText;

        // Tab 3: Controles y Atajos
        private GameObject _tab3Group;

        // Footer buttons
        private Button _resumeBtn;
        private Button _quitBtn;

        public bool IsSettingsOpen => _optionsPanel != null && _optionsPanel.gameObject.activeSelf;

        public TextureThemeProfile CurrentTextureTheme
        {
            get
            {
                EnsureThemeSwitcher();
                return _themeSwitcher != null
                    ? _themeSwitcher.CurrentProfile
                    : TextureThemeProfile.ProceduralOriginal;
            }
        }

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

        public void OpenSettingsMenu()
        {
            EnsureUI();
            if (_modalDimmer != null) _modalDimmer.gameObject.SetActive(true);
            if (_optionsPanel != null) _optionsPanel.gameObject.SetActive(true);

            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_controller != null && _controller.ViewController != null)
                _controller.ViewController.SetCursorLock(false);

            SelectTab(_currentTab);
            UpdateAllSettingsVisuals();
        }

        public void CloseSettingsMenu()
        {
            if (_modalDimmer != null) _modalDimmer.gameObject.SetActive(false);
            if (_optionsPanel != null) _optionsPanel.gameObject.SetActive(false);

            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (_controller != null && _controller.ViewController != null)
                _controller.ViewController.SetCursorLock(true);
        }

        public void ToggleSettingsMenu()
        {
            if (IsSettingsOpen)
                CloseSettingsMenu();
            else
                OpenSettingsMenu();
        }

        public void EnsureUI()
        {
            if (_canvas != null) return;

            _canvas = CanvasHUDBuilder.CreateOverlayCanvas(transform, "PlayerHUD_Canvas", 10);

            // 1. Top-left info & controls panel
            BuildInfoPanel();

            // 2. Center crosshair
            CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "Crosshair",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(5f, 5f),
                new Color(1f, 1f, 1f, 0.9f));

            // 3. Center interaction prompt
            BuildPromptPanel();

            // 4. Modal Settings & Pause Menu
            BuildSettingsModal();

            EnsureThemeSwitcher();
            UpdateAllSettingsVisuals();
            SyncHelpVisibility();
        }

        private void BuildInfoPanel()
        {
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
        }

        private void BuildPromptPanel()
        {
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
        }

        private void BuildSettingsModal()
        {
            // 1. Fullscreen Raycast-Blocking Dimmer
            _modalDimmer = CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "ModalDimmer",
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.02f, 0.04f, 0.07f, 0.88f));
            _modalDimmer.raycastTarget = true;

            // 2. Centered Modal Window (Named "OptionsPanel" for 100% seam-test compatibility)
            _optionsPanel = CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "OptionsPanel",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(920f, 600f),
                new Color(0.07f, 0.09f, 0.13f, 0.98f));
            _optionsPanel.raycastTarget = true;

            // Top Cyan Accent Strip
            CreateDialogPanel(_optionsPanel.transform, "TopAccentStrip", new Vector2(0f, 298f), new Vector2(920f, 4f), new Color(0.01f, 0.52f, 0.78f, 1f));

            // Window Header
            _optionsTitle = CreateLabel(_optionsPanel.transform, "OptionsTitle", new Vector2(-420f, 264f), new Vector2(500f, 32f), "<b>CONFIGURACIÓN Y PAUSA</b>", 20, TextAnchor.MiddleLeft, Color.white);
            _optionsSubtitle = CreateLabel(_optionsPanel.transform, "OptionsSubtitle", new Vector2(-420f, 238f), new Vector2(600f, 22f), "Módulo 236 FICCT · Universidad Autónoma Gabriel René Moreno", 12, TextAnchor.MiddleLeft, new Color(0.58f, 0.64f, 0.72f, 1f));

            // Close button [✕]
            _closeBtn = CreateDialogButton(_optionsPanel.transform, "CloseBtn", new Vector2(425f, 256f), new Vector2(34f, 34f), "✕", new Color(0.20f, 0.24f, 0.32f, 0.95f), CloseSettingsMenu, 16);

            // Divider below header
            CreateDialogPanel(_optionsPanel.transform, "HeaderDivider", new Vector2(0f, 218f), new Vector2(860f, 1f), new Color(0.20f, 0.25f, 0.35f, 0.8f));

            // Tabs Navigation Bar (4 tabs)
            _tabButtons = new Button[4];
            _tabButtonImgs = new Image[4];
            _tabButtonTexts = new Text[4];

            string[] tabLabels = { "1. Gráficos y Texturas", "2. Pantalla y Calidad", "3. Audio y Sonido", "4. Controles y Atajos" };
            float[] tabXPositions = { -327f, -109f, 109f, 327f };

            for (int i = 0; i < 4; i++)
            {
                int tabIdx = i;
                _tabButtons[i] = CreateDialogButton(
                    _optionsPanel.transform,
                    $"TabBtn_{i}",
                    new Vector2(tabXPositions[i], 190f),
                    new Vector2(210f, 36f),
                    tabLabels[i],
                    new Color(0.12f, 0.16f, 0.23f, 0.90f),
                    () => SelectTab(tabIdx),
                    12);
                _tabButtonImgs[i] = _tabButtons[i].GetComponent<Image>();
                _tabButtonTexts[i] = _tabButtons[i].GetComponentInChildren<Text>();
            }

            // Divider below tabs
            CreateDialogPanel(_optionsPanel.transform, "TabsDivider", new Vector2(0f, 164f), new Vector2(860f, 1f), new Color(0.20f, 0.25f, 0.35f, 0.8f));

            // Build Tab 0: Texturas y Shaders (Contains Opt1_ActualBtn and Opt2_PbrBtn as direct children of _optionsPanel)
            BuildTab0Textures();

            // Build Tab 1: Pantalla y Calidad
            BuildTab1Display();

            // Build Tab 2: Audio y Sonido
            BuildTab2Audio();

            // Build Tab 3: Controles y Atajos
            BuildTab3Controls();

            // Footer Divider
            CreateDialogPanel(_optionsPanel.transform, "FooterDivider", new Vector2(0f, -230f), new Vector2(860f, 1f), new Color(0.20f, 0.25f, 0.35f, 0.8f));

            // Footer Action Buttons
            _resumeBtn = CreateDialogButton(_optionsPanel.transform, "ResumeBtn", new Vector2(-140f, -262f), new Vector2(360f, 44f), "<b>▶ REANUDAR PARTIDA (ESC)</b>", new Color(0.01f, 0.52f, 0.78f, 0.95f), CloseSettingsMenu, 14);
            _quitBtn = CreateDialogButton(_optionsPanel.transform, "QuitBtn", new Vector2(240f, -262f), new Vector2(240f, 44f), "<b>✕ SALIR AL ESCRITORIO</b>", new Color(0.86f, 0.15f, 0.15f, 0.95f), QuitApplication, 13);

            // Initially inactive until triggered
            SelectTab(0);
            _modalDimmer.gameObject.SetActive(false);
            _optionsPanel.gameObject.SetActive(false);
        }

        private void BuildTab0Textures()
        {
            _tab0Group = new GameObject("Tab0_ContentGroup", typeof(RectTransform));
            _tab0Group.transform.SetParent(_optionsPanel.transform, false);
            var rtGroup = _tab0Group.GetComponent<RectTransform>();
            rtGroup.anchorMin = new Vector2(0.5f, 0.5f);
            rtGroup.anchorMax = new Vector2(0.5f, 0.5f);
            rtGroup.sizeDelta = new Vector2(860f, 380f);
            rtGroup.anchoredPosition = new Vector2(0f, -30f);

            CreateLabel(_tab0Group.transform, "Sec1Title", new Vector2(-420f, 135f), new Vector2(500f, 24f), "<b>PERFIL DE MATERIALES DEL CAMPUS</b>", 14, TextAnchor.MiddleLeft, new Color(0.22f, 0.74f, 0.97f, 1f));
            CreateLabel(_tab0Group.transform, "Sec1Desc", new Vector2(-420f, 110f), new Vector2(840f, 20f), "Selecciona el motor de texturas y materiales para el edificio de 5 plantas y exteriores:", 12, TextAnchor.MiddleLeft, new Color(0.70f, 0.76f, 0.84f, 1f));

            // CRITICAL: Opt1_ActualBtn and Opt2_PbrBtn are direct children of _optionsPanel for seam-test compatibility!
            _opt1Btn = CreateDialogButton(
                _optionsPanel.transform,
                "Opt1_ActualBtn",
                new Vector2(-215f, 45f),
                new Vector2(410f, 62f),
                "<b>1. Procedural Original (Optimizado)</b>\n<size=11>Materiales matemáticos livianos generados en runtime</size>",
                new Color(0.01f, 0.52f, 0.78f, 0.95f),
                () => SwitchTheme(TextureThemeProfile.ProceduralOriginal),
                13);
            _opt1BtnImg = _opt1Btn.GetComponent<Image>();
            _opt1BtnText = _opt1Btn.GetComponentInChildren<Text>();

            _opt2Btn = CreateDialogButton(
                _optionsPanel.transform,
                "Opt2_PbrBtn",
                new Vector2(215f, 45f),
                new Vector2(410f, 62f),
                "<b>2. PBR Open-Source CC0 (Realista)</b>\n<size=11>Texturas fotogramétricas con Albedo, Normal y Roughness</size>",
                new Color(0.12f, 0.16f, 0.23f, 0.90f),
                () => SwitchTheme(TextureThemeProfile.PbrOpenSource),
                13);
            _opt2BtnImg = _opt2Btn.GetComponent<Image>();
            _opt2BtnText = _opt2Btn.GetComponentInChildren<Text>();

            // Active Theme Status Banner
            var statusPanel = CreateDialogPanel(_tab0Group.transform, "ThemeStatusPanel", new Vector2(0f, -15f), new Vector2(840f, 34f), new Color(0.04f, 0.06f, 0.09f, 0.9f));
            _themeStatusText = CreateLabel(statusPanel.transform, "ThemeStatusText", Vector2.zero, new Vector2(820f, 28f), "Perfil Activo: <b>Procedural Original</b>   ·   Atajo en juego: [Tecla T]", 12, TextAnchor.MiddleCenter, new Color(0.85f, 0.90f, 0.98f, 1f));

            // Lighting & Extra Options
            CreateLabel(_tab0Group.transform, "Sec2Title", new Vector2(-420f, -65f), new Vector2(500f, 24f), "<b>ILUMINACIÓN Y SOMBRAS</b>", 14, TextAnchor.MiddleLeft, new Color(0.22f, 0.74f, 0.97f, 1f));

            _flashlightBtn = CreateDialogButton(_tab0Group.transform, "FlashlightBtn", new Vector2(-215f, -115f), new Vector2(410f, 46f), "Linterna del Jugador [F]: APAGADA", new Color(0.12f, 0.16f, 0.23f, 0.90f), ToggleFlashlight, 12);
            _flashlightBtnText = _flashlightBtn.GetComponentInChildren<Text>();

            _shadowsBtn = CreateDialogButton(_tab0Group.transform, "ShadowsBtn", new Vector2(215f, -115f), new Vector2(410f, 46f), "Calidad de Sombras: ALTA", new Color(0.12f, 0.16f, 0.23f, 0.90f), CycleShadows, 12);
            _shadowsBtnText = _shadowsBtn.GetComponentInChildren<Text>();

            _camModeBtn = CreateDialogButton(_tab0Group.transform, "CamModeBtn", new Vector2(0f, -172f), new Vector2(840f, 40f), "Modo de Vista [V]: PRIMERA PERSONA", new Color(0.12f, 0.16f, 0.23f, 0.90f), ToggleViewMode, 12);
            _camModeBtnText = _camModeBtn.GetComponentInChildren<Text>();
        }

        private void BuildTab1Display()
        {
            _tab1Group = new GameObject("Tab1_ContentGroup", typeof(RectTransform));
            _tab1Group.transform.SetParent(_optionsPanel.transform, false);
            var rtGroup = _tab1Group.GetComponent<RectTransform>();
            rtGroup.anchorMin = new Vector2(0.5f, 0.5f);
            rtGroup.anchorMax = new Vector2(0.5f, 0.5f);
            rtGroup.sizeDelta = new Vector2(860f, 380f);
            rtGroup.anchoredPosition = new Vector2(0f, -30f);

            CreateLabel(_tab1Group.transform, "SecQualityTitle", new Vector2(-420f, 135f), new Vector2(500f, 24f), "<b>NIVEL DE CALIDAD GENERAL DE UNITY</b>", 14, TextAnchor.MiddleLeft, new Color(0.22f, 0.74f, 0.97f, 1f));

            _qualityBtns = new Button[4];
            _qualityBtnImgs = new Image[4];
            string[] qNames = { "1. Bajo", "2. Medio", "3. Alto", "4. Ultra" };
            float[] qX = { -324f, -108f, 108f, 324f };

            for (int i = 0; i < 4; i++)
            {
                int qIdx = i;
                _qualityBtns[i] = CreateDialogButton(
                    _tab1Group.transform,
                    $"QualityBtn_{i}",
                    new Vector2(qX[i], 85f),
                    new Vector2(200f, 48f),
                    qNames[i],
                    new Color(0.12f, 0.16f, 0.23f, 0.90f),
                    () => SetQualityLevel(qIdx),
                    12);
                _qualityBtnImgs[i] = _qualityBtns[i].GetComponent<Image>();
            }

            CreateLabel(_tab1Group.transform, "SecScreenTitle", new Vector2(-420f, 30f), new Vector2(500f, 24f), "<b>PANTALLA Y RENDIMIENTO</b>", 14, TextAnchor.MiddleLeft, new Color(0.22f, 0.74f, 0.97f, 1f));

            _fullscreenBtn = CreateDialogButton(_tab1Group.transform, "FullscreenBtn", new Vector2(-215f, -25f), new Vector2(410f, 46f), "Pantalla Completa: ACTIVADA", new Color(0.12f, 0.16f, 0.23f, 0.90f), ToggleFullscreen, 12);
            _fullscreenBtnText = _fullscreenBtn.GetComponentInChildren<Text>();

            _vsyncBtn = CreateDialogButton(_tab1Group.transform, "VsyncBtn", new Vector2(215f, -25f), new Vector2(410f, 46f), "V-Sync (Sincronización): ACTIVADO", new Color(0.12f, 0.16f, 0.23f, 0.90f), ToggleVsync, 12);
            _vsyncBtnText = _vsyncBtn.GetComponentInChildren<Text>();

            CreateLabel(_tab1Group.transform, "SecFovTitle", new Vector2(-420f, -85f), new Vector2(500f, 24f), "<b>CAMPO DE VISIÓN DE LA CÁMARA (FOV)</b>", 14, TextAnchor.MiddleLeft, new Color(0.22f, 0.74f, 0.97f, 1f));

            _fovBtns = new Button[3];
            _fovBtnImgs = new Image[3];
            float[] fovValues = { 65f, 75f, 85f };
            string[] fovLabels = { "Estándar (65°)", "Recomendado (75°)", "Amplio (85°)" };
            float[] fovX = { -280f, 0f, 280f };

            for (int i = 0; i < 3; i++)
            {
                float fov = fovValues[i];
                _fovBtns[i] = CreateDialogButton(
                    _tab1Group.transform,
                    $"FovBtn_{i}",
                    new Vector2(fovX[i], -135f),
                    new Vector2(260f, 44f),
                    fovLabels[i],
                    new Color(0.12f, 0.16f, 0.23f, 0.90f),
                    () => SetFov(fov),
                    12);
                _fovBtnImgs[i] = _fovBtns[i].GetComponent<Image>();
            }
        }

        private void BuildTab2Audio()
        {
            _tab2Group = new GameObject("Tab2_ContentGroup", typeof(RectTransform));
            _tab2Group.transform.SetParent(_optionsPanel.transform, false);
            var rtGroup = _tab2Group.GetComponent<RectTransform>();
            rtGroup.anchorMin = new Vector2(0.5f, 0.5f);
            rtGroup.anchorMax = new Vector2(0.5f, 0.5f);
            rtGroup.sizeDelta = new Vector2(860f, 380f);
            rtGroup.anchoredPosition = new Vector2(0f, -30f);

            CreateLabel(_tab2Group.transform, "SecVolTitle", new Vector2(-420f, 135f), new Vector2(500f, 24f), "<b>VOLUMEN MAESTRO GENERAL</b>", 14, TextAnchor.MiddleLeft, new Color(0.22f, 0.74f, 0.97f, 1f));

            _volumeBtns = new Button[5];
            _volumeBtnImgs = new Image[5];
            float[] volValues = { 0f, 0.25f, 0.50f, 0.75f, 1f };
            string[] volLabels = { "Silencio (0%)", "25%", "50%", "75%", "100% Máx" };
            float[] volX = { -336f, -168f, 0f, 168f, 336f };

            for (int i = 0; i < 5; i++)
            {
                float vol = volValues[i];
                _volumeBtns[i] = CreateDialogButton(
                    _tab2Group.transform,
                    $"VolBtn_{i}",
                    new Vector2(volX[i], 85f),
                    new Vector2(155f, 48f),
                    volLabels[i],
                    new Color(0.12f, 0.16f, 0.23f, 0.90f),
                    () => SetVolume(vol),
                    12);
                _volumeBtnImgs[i] = _volumeBtns[i].GetComponent<Image>();
            }

            var volStatusPanel = CreateDialogPanel(_tab2Group.transform, "VolStatusPanel", new Vector2(0f, 20f), new Vector2(840f, 36f), new Color(0.04f, 0.06f, 0.09f, 0.9f));
            _volumeStatusText = CreateLabel(volStatusPanel.transform, "VolStatusText", Vector2.zero, new Vector2(820f, 28f), "Nivel de Audio Maestro: <b>100%</b>", 12, TextAnchor.MiddleCenter, new Color(0.85f, 0.90f, 0.98f, 1f));

            CreateLabel(_tab2Group.transform, "SecAudioInfoTitle", new Vector2(-420f, -40f), new Vector2(500f, 24f), "<b>DETALLES DE AMBIENTE Y EFECTOS</b>", 14, TextAnchor.MiddleLeft, new Color(0.22f, 0.74f, 0.97f, 1f));

            var infoPanel = CreateDialogPanel(_tab2Group.transform, "AudioInfoBox", new Vector2(0f, -120f), new Vector2(840f, 110f), new Color(0.04f, 0.06f, 0.09f, 0.85f));
            CreateLabel(
                infoPanel.transform,
                "AudioInfoText",
                Vector2.zero,
                new Vector2(800f, 96f),
                "• <b>Efectos de Pasos:</b> Audio procedural sincronizado con el ciclo de marcha y tipo de suelo (cerámica, pasto, asfalto).\n" +
                "• <b>Acústica de Salas:</b> Reverberación y oclusión en auditorios, aulas y pasillos cerrados.\n" +
                "• <b>Interactuables:</b> Interruptores eléctricos de iluminación, apertura de puertas de vaivén y botoneras de ascensor.",
                12,
                TextAnchor.MiddleLeft,
                new Color(0.70f, 0.76f, 0.84f, 1f));
        }

        private void BuildTab3Controls()
        {
            _tab3Group = new GameObject("Tab3_ContentGroup", typeof(RectTransform));
            _tab3Group.transform.SetParent(_optionsPanel.transform, false);
            var rtGroup = _tab3Group.GetComponent<RectTransform>();
            rtGroup.anchorMin = new Vector2(0.5f, 0.5f);
            rtGroup.anchorMax = new Vector2(0.5f, 0.5f);
            rtGroup.sizeDelta = new Vector2(860f, 380f);
            rtGroup.anchoredPosition = new Vector2(0f, -30f);

            CreateLabel(_tab3Group.transform, "SecCtrlTitle", new Vector2(-420f, 135f), new Vector2(500f, 24f), "<b>MAPA COMPLETO DE CONTROLES Y ATAJOS</b>", 14, TextAnchor.MiddleLeft, new Color(0.22f, 0.74f, 0.97f, 1f));

            var tablePanel = CreateDialogPanel(_tab3Group.transform, "ControlsTablePanel", new Vector2(0f, -25f), new Vector2(840f, 280f), new Color(0.04f, 0.06f, 0.09f, 0.92f));

            string colLeft =
                "<color=#38BDF8><b>LOCOMOCIÓN Y CÁMARA</b></color>\n\n" +
                "• <b>Desplazamiento:</b> WASD  /  Stick Izquierdo\n" +
                "• <b>Correr / Sprint:</b> Shift Izquierdo  /  L1\n" +
                "• <b>Saltar:</b> Barra Espaciadora  /  Botón Cruz\n" +
                "• <b>Agacharse:</b> Tecla C  /  Ctrl  /  Botón Círculo\n" +
                "• <b>Mirar / Cámara:</b> Ratón  /  Stick Derecho\n" +
                "• <b>Alternar Vista:</b> Tecla V  /  R1 (1ra y 3ra persona)";

            string colRight =
                "<color=#38BDF8><b>INTERACCIÓN Y ATAJOS</b></color>\n\n" +
                "• <b>Interactuar:</b> Tecla E  /  Botón Cuadrado\n" +
                "• <b>Linterna:</b> Tecla F  /  Botón Triángulo\n" +
                "• <b>Pausa / Opciones:</b> Tecla ESC  /  Botón Start\n" +
                "• <b>Alternar Texturas:</b> Tecla T (Procedural / PBR)\n" +
                "• <b>Teletransporte rápido:</b> Teclas 0 a 4 (P0..4), 5 (Ext)\n" +
                "• <b>Ayuda en HUD:</b> Tecla H (Mostrar / Ocultar)";

            CreateLabel(tablePanel.transform, "ColLeft", new Vector2(-210f, 0f), new Vector2(380f, 240f), colLeft, 13, TextAnchor.UpperLeft, new Color(0.85f, 0.90f, 0.98f, 1f));
            CreateLabel(tablePanel.transform, "ColRight", new Vector2(210f, 0f), new Vector2(380f, 240f), colRight, 13, TextAnchor.UpperLeft, new Color(0.85f, 0.90f, 0.98f, 1f));
        }

        public void SelectTab(int tabIndex)
        {
            _currentTab = Mathf.Clamp(tabIndex, 0, 3);

            bool isTab0 = _currentTab == 0;
            if (_tab0Group != null) _tab0Group.SetActive(isTab0);
            if (_opt1Btn != null) _opt1Btn.gameObject.SetActive(isTab0);
            if (_opt2Btn != null) _opt2Btn.gameObject.SetActive(isTab0);

            if (_tab1Group != null) _tab1Group.SetActive(_currentTab == 1);
            if (_tab2Group != null) _tab2Group.SetActive(_currentTab == 2);
            if (_tab3Group != null) _tab3Group.SetActive(_currentTab == 3);

            Color activeBg = new Color(0.01f, 0.52f, 0.78f, 0.95f);
            Color inactiveBg = new Color(0.12f, 0.16f, 0.23f, 0.90f);
            Color activeText = Color.white;
            Color inactiveText = new Color(0.60f, 0.67f, 0.77f, 1f);

            for (int i = 0; i < 4; i++)
            {
                if (_tabButtonImgs != null && _tabButtonImgs[i] != null)
                    _tabButtonImgs[i].color = (i == _currentTab) ? activeBg : inactiveBg;
                if (_tabButtonTexts != null && _tabButtonTexts[i] != null)
                    _tabButtonTexts[i].color = (i == _currentTab) ? activeText : inactiveText;
            }

            UpdateAllSettingsVisuals();
        }

        public void UpdateAllSettingsVisuals()
        {
            UpdateTextureButtonsState();

            // Flashlight
            if (_flashlightBtnText != null && _controller != null)
            {
                bool flOn = _controller.IsFlashlightOn;
                _flashlightBtnText.text = flOn ? "Linterna del Jugador [F]: <color=#4ADE80><b>ENCENDIDA</b></color>" : "Linterna del Jugador [F]: <b>APAGADA</b>";
            }

            // Shadows
            if (_shadowsBtnText != null)
            {
                string sName = QualitySettings.shadows == ShadowQuality.All ? "<color=#4ADE80>ALTA (SUAVES)</color>" : (QualitySettings.shadows == ShadowQuality.HardOnly ? "MEDIA (DURAS)" : "DESACTIVADA");
                _shadowsBtnText.text = $"Calidad de Sombras: <b>{sName}</b>";
            }

            // Camera View Mode
            if (_camModeBtnText != null && _controller != null)
            {
                string vMode = _controller.IsThirdPerson ? "3RA PERSONA" : "1RA PERSONA";
                _camModeBtnText.text = $"Modo de Cámara [V]: <b>{vMode}</b>";
            }

            // Quality Presets
            int currentQuality = QualitySettings.GetQualityLevel();
            Color activeBtnBg = new Color(0.01f, 0.52f, 0.78f, 0.95f);
            Color inactiveBtnBg = new Color(0.12f, 0.16f, 0.23f, 0.90f);

            if (_qualityBtnImgs != null)
            {
                for (int i = 0; i < _qualityBtnImgs.Length; i++)
                {
                    if (_qualityBtnImgs[i] != null)
                        _qualityBtnImgs[i].color = (i == currentQuality) ? activeBtnBg : inactiveBtnBg;
                }
            }

            // Fullscreen
            if (_fullscreenBtnText != null)
            {
                _fullscreenBtnText.text = Screen.fullScreen
                    ? "Pantalla Completa: <color=#4ADE80><b>ACTIVADA</b></color>"
                    : "Pantalla Completa: <b>EN VENTANA</b>";
            }

            // V-Sync
            if (_vsyncBtnText != null)
            {
                bool vsyncOn = QualitySettings.vSyncCount > 0;
                _vsyncBtnText.text = vsyncOn
                    ? "V-Sync: <color=#4ADE80><b>ACTIVADO (60 FPS)</b></color>"
                    : "V-Sync: <b>DESACTIVADO</b>";
            }

            // FOV
            Camera activeCam = _controller != null && _controller.PlayerCamera != null ? _controller.PlayerCamera : Camera.main;
            float currentFov = activeCam != null ? activeCam.fieldOfView : 75f;
            float[] fovValues = { 65f, 75f, 85f };
            if (_fovBtnImgs != null)
            {
                for (int i = 0; i < _fovBtnImgs.Length; i++)
                {
                    if (_fovBtnImgs[i] != null)
                        _fovBtnImgs[i].color = Mathf.Abs(currentFov - fovValues[i]) < 2f ? activeBtnBg : inactiveBtnBg;
                }
            }

            // Volume
            float vol = AudioListener.volume;
            float[] volValues = { 0f, 0.25f, 0.50f, 0.75f, 1f };
            if (_volumeBtnImgs != null)
            {
                for (int i = 0; i < _volumeBtnImgs.Length; i++)
                {
                    if (_volumeBtnImgs[i] != null)
                        _volumeBtnImgs[i].color = Mathf.Abs(vol - volValues[i]) < 0.10f ? activeBtnBg : inactiveBtnBg;
                }
            }

            if (_volumeStatusText != null)
            {
                int pct = Mathf.RoundToInt(vol * 100f);
                _volumeStatusText.text = $"Nivel de Audio Maestro: <b>{pct}%</b>";
            }
        }

        public void UpdateTextureButtonsState()
        {
            if (_opt1BtnImg == null || _opt2BtnImg == null) return;
            var current = CurrentTextureTheme;

            Color activeBg = new Color(0.01f, 0.52f, 0.78f, 0.95f);
            Color inactiveBg = new Color(0.12f, 0.16f, 0.23f, 0.90f);
            Color activeText = Color.white;
            Color inactiveText = new Color(0.70f, 0.76f, 0.84f, 1f);

            bool isOpt1 = current == TextureThemeProfile.ProceduralOriginal;
            _opt1BtnImg.color = isOpt1 ? activeBg : inactiveBg;
            if (_opt1BtnText != null) _opt1BtnText.color = isOpt1 ? activeText : inactiveText;

            bool isOpt2 = current == TextureThemeProfile.PbrOpenSource;
            _opt2BtnImg.color = isOpt2 ? activeBg : inactiveBg;
            if (_opt2BtnText != null) _opt2BtnText.color = isOpt2 ? activeText : inactiveText;

            if (_themeStatusText != null)
            {
                string themeName = isOpt2
                    ? "<color=#38BDF8>Texturas PBR CC0 Fotogramétricas</color>"
                    : "<color=#38BDF8>Texturas Procedurales Matemáticas</color>";
                _themeStatusText.text = $"Perfil Activo: <b>{themeName}</b>   ·   Atajo en juego: [Tecla T]";
            }
        }

        private void ToggleFlashlight()
        {
            if (_controller != null)
            {
                _controller.ToggleFlashlight();
                UpdateAllSettingsVisuals();
            }
        }

        private void CycleShadows()
        {
            if (QualitySettings.shadows == ShadowQuality.All)
                QualitySettings.shadows = ShadowQuality.Disable;
            else if (QualitySettings.shadows == ShadowQuality.Disable)
                QualitySettings.shadows = ShadowQuality.HardOnly;
            else
                QualitySettings.shadows = ShadowQuality.All;

            UpdateAllSettingsVisuals();
        }

        private void ToggleViewMode()
        {
            if (_controller != null && _controller.ViewController != null)
            {
                _controller.ViewController.TogglePerspective();
                UpdateAllSettingsVisuals();
            }
        }

        private void SetQualityLevel(int level)
        {
            QualitySettings.SetQualityLevel(Mathf.Clamp(level, 0, 3), true);
            UpdateAllSettingsVisuals();
        }

        private void ToggleFullscreen()
        {
            Screen.fullScreen = !Screen.fullScreen;
            UpdateAllSettingsVisuals();
        }

        private void ToggleVsync()
        {
            QualitySettings.vSyncCount = QualitySettings.vSyncCount > 0 ? 0 : 1;
            UpdateAllSettingsVisuals();
        }

        private void SetFov(float fov)
        {
            Camera activeCam = _controller != null && _controller.PlayerCamera != null ? _controller.PlayerCamera : Camera.main;
            if (activeCam != null)
                activeCam.fieldOfView = fov;
            UpdateAllSettingsVisuals();
        }

        private void SetVolume(float volume)
        {
            AudioListener.volume = Mathf.Clamp01(volume);
            UpdateAllSettingsVisuals();
        }

        private void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnEnable()
        {
            TextureThemeSwitcher.OnProfileChanged += HandleProfileChanged;
        }

        private void OnDisable()
        {
            TextureThemeSwitcher.OnProfileChanged -= HandleProfileChanged;
        }

        private void HandleProfileChanged(TextureThemeProfile profile)
        {
            UpdateAllSettingsVisuals();
        }

        public void SwitchTheme(TextureThemeProfile profile)
        {
            EnsureThemeSwitcher();
            if (_themeSwitcher != null)
            {
                _themeSwitcher.ApplyTheme(profile);
                UpdateAllSettingsVisuals();
            }
        }

        public void BindThemeSwitcher(TextureThemeSwitcher switcher)
        {
            _themeSwitcher = switcher;
            UpdateAllSettingsVisuals();
        }

        public void EnsureThemeSwitcher()
        {
            if (_themeSwitcher != null) return;
            _themeSwitcher = GetComponent<TextureThemeSwitcher>() ?? TextureThemeSwitcher.Instance ?? FindObjectOfType<TextureThemeSwitcher>();
            if (_themeSwitcher == null)
            {
                _themeSwitcher = gameObject.AddComponent<TextureThemeSwitcher>();
            }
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

            // In-game floor & mode info
            int currentFloor = Mathf.Clamp(Mathf.FloorToInt((transform.position.y + 0.5f) / BuildingSpec.FloorHeight), 0, 4);
            string floorLabel = currentFloor == 0 ? "Planta Baja (0)" : $"Piso {currentFloor}";
            if (transform.position.z < 0f || Mathf.Abs(transform.position.x) > BuildingSpec.HalfWidth)
                floorLabel = "Exterior (Campus / Parqueo / Plaza)";

            string camMode = _controller.IsThirdPerson ? "3ra Persona" : "1ra Persona";
            string toggleHint = _showHelp
                ? "<color=#93C5FD>[H] Ocultar</color>"
                : "<color=#93C5FD>[H] Controles</color>";
            _headerText.text = $"<b>Módulo 236 - FICCT</b>  ·  {floorLabel}  ·  {camMode}  ·  {toggleHint}  ·  <color=#93C5FD>[ESC] Opciones</color>";

            string prompt = _controller.ActivePrompt;
            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            if (_promptPanel.gameObject.activeSelf != hasPrompt)
                _promptPanel.gameObject.SetActive(hasPrompt);

            if (hasPrompt)
                _promptText.text = prompt;

            // Quick theme switch shortcut (T)
            if (Input.GetKeyDown(KeyCode.T))
            {
                EnsureThemeSwitcher();
                if (_themeSwitcher != null)
                {
                    _themeSwitcher.ToggleProfile();
                    UpdateAllSettingsVisuals();
                }
            }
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

        private Text CreateLabel(Transform parent, string name, Vector2 pos, Vector2 size, string text, int fontSize, TextAnchor alignment, Color color, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var txt = go.GetComponent<Text>();
            txt.font = CanvasHUDBuilder.GetDefaultFont();
            txt.text = text;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.fontStyle = style;
            txt.supportRichText = true;
            txt.raycastTarget = false;
            return txt;
        }

        private Button CreateDialogButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, Color bg, Action onClick, int fontSize = 13)
        {
            var btn = CanvasHUDBuilder.CreateButton(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, bg, label, fontSize);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        private Image CreateDialogPanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color, bool raycast = false)
        {
            var img = CanvasHUDBuilder.CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, color);
            img.raycastTarget = raycast;
            return img;
        }
    }
}
