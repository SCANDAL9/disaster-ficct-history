using System;
using UnityEngine;
using UnityEngine.UI;
using FicctModulo236.Interaction.UI;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Renders the player's compact health bar, red damage vignette flash / critical pulse,
    /// and clean death overlay with quick [R] restart action.
    /// </summary>
    public sealed class HealthHUDView
    {
        private readonly Transform _canvasRoot;
        private readonly Action _onRestartRequested;
        private readonly Action _onQuitRequested;

        private PlayerHealth _boundHealth;

        // Compact bottom-left health bar
        private Image _barPanel;
        private Image _accentBar;
        private Image _fillBg;
        private Image _fillBar;
        private Text _healthLabel;
        private Text _healthTitle;
        private Text _criticalBadge;

        // Edge vignette flash
        private Image _vignetteTop;
        private Image _vignetteBottom;
        private Image _vignetteLeft;
        private Image _vignetteRight;
        private float _damageFlashAlpha;
        private bool _horrorAlertActive;

        // Death overlay
        private Image _deathDimmer;
        private Image _deathPanel;
        private Text _deathCauseText;

        private static readonly Color HealthyColor = new Color(0.18f, 0.78f, 0.45f, 1f);
        private static readonly Color WarnColor = new Color(0.95f, 0.70f, 0.15f, 1f);
        private static readonly Color CriticalColor = new Color(0.90f, 0.18f, 0.18f, 1f);

        public bool IsDeathVisible => _deathPanel != null && _deathPanel.gameObject.activeSelf;

        public HealthHUDView(Transform canvasRoot, Action onRestartRequested, Action onQuitRequested = null)
        {
            _canvasRoot = canvasRoot;
            _onRestartRequested = onRestartRequested;
            _onQuitRequested = onQuitRequested;
            BuildVignette();
            BuildHealthBar();
            BuildDeathOverlay();
        }

        public void Bind(PlayerHealth health)
        {
            if (_boundHealth == health) return;
            if (_boundHealth != null)
            {
                _boundHealth.OnHealthChanged -= HandleHealthChanged;
                _boundHealth.OnDamaged -= HandleDamaged;
                _boundHealth.OnDied -= HandleDied;
                _boundHealth.OnRevived -= HandleRevived;
            }
            _boundHealth = health;
            if (_boundHealth != null)
            {
                _boundHealth.OnHealthChanged += HandleHealthChanged;
                _boundHealth.OnDamaged += HandleDamaged;
                _boundHealth.OnDied += HandleDied;
                _boundHealth.OnRevived += HandleRevived;
                HandleHealthChanged(_boundHealth.CurrentHealth, _boundHealth.MaxHealth);
                if (_boundHealth.IsDead) HandleDied();
                else HandleRevived();
            }
        }

        public void SetHorrorAlert(bool active)
        {
            _horrorAlertActive = active;
        }

        public void Tick(bool hideForModal)
        {
            if (_barPanel != null)
                _barPanel.gameObject.SetActive(!hideForModal && !IsDeathVisible);

            if (_damageFlashAlpha > 0f)
                _damageFlashAlpha = Mathf.Max(0f, _damageFlashAlpha - Time.unscaledDeltaTime * 1.9f);

            float criticalPulse = 0f;
            if (_boundHealth != null && _boundHealth.IsCritical)
                criticalPulse = 0.14f + 0.10f * Mathf.Sin(Time.unscaledTime * 5.2f);
            else if (_boundHealth != null && _boundHealth.IsDead)
                criticalPulse = 0.08f;

            float horrorFlicker = 0f;
            if (_horrorAlertActive && (_boundHealth == null || !_boundHealth.IsDead))
            {
                horrorFlicker = 0.24f
                    + 0.34f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8.5f))
                    + 0.16f * Mathf.Abs(Mathf.Cos(Time.unscaledTime * 19.0f));
            }

            float alpha = Mathf.Clamp01(Mathf.Max(_damageFlashAlpha, Mathf.Max(criticalPulse, horrorFlicker)));
            SetVignetteAlpha(alpha);
        }

        private void HandleHealthChanged(float current, float max)
        {
            float norm = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            Color stateCol = norm > 0.55f ? HealthyColor : (norm > 0.25f ? WarnColor : CriticalColor);
            if (_fillBar != null)
            {
                _fillBar.rectTransform.anchorMax = new Vector2(norm, 1f);
                _fillBar.color = stateCol;
            }
            if (_accentBar != null)
                _accentBar.color = stateCol;
            if (_healthLabel != null)
                _healthLabel.text = $"<b>{Mathf.CeilToInt(current)}</b> <color=#94A3B8>/ {Mathf.CeilToInt(max)}</color>";

            if (_criticalBadge != null)
                _criticalBadge.gameObject.SetActive(norm > 0f && norm <= 0.25f);
        }

        private void HandleDamaged(DamageEventInfo info)
        {
            float spike = info.Type == DamageType.Fire ? 0.28f : Mathf.Clamp(0.28f + info.Amount * 0.012f, 0.30f, 0.65f);
            _damageFlashAlpha = Mathf.Max(_damageFlashAlpha, spike);
        }

        private void HandleDied()
        {
            if (_deathDimmer != null) _deathDimmer.gameObject.SetActive(true);
            if (_deathPanel != null) _deathPanel.gameObject.SetActive(true);
            if (_deathCauseText != null && _boundHealth != null)
                _deathCauseText.text = $"Causa: {_boundHealth.LastDamageCause}";
        }

        private void HandleRevived()
        {
            _damageFlashAlpha = 0f;
            SetVignetteAlpha(0f);
            if (_deathDimmer != null) _deathDimmer.gameObject.SetActive(false);
            if (_deathPanel != null) _deathPanel.gameObject.SetActive(false);
        }

        private void SetVignetteAlpha(float alpha)
        {
            Color c = new Color(0.75f, 0.04f, 0.04f, alpha);
            if (_vignetteTop != null) _vignetteTop.color = c;
            if (_vignetteBottom != null) _vignetteBottom.color = c;
            if (_vignetteLeft != null) _vignetteLeft.color = c;
            if (_vignetteRight != null) _vignetteRight.color = c;
        }

        private void BuildVignette()
        {
            const float thickness = 44f;
            _vignetteTop = CreateEdgePanel("DamageVignette_Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero);
            _vignetteBottom = CreateEdgePanel("DamageVignette_Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness));
            _vignetteLeft = CreateEdgePanel("DamageVignette_Left", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f));
            _vignetteRight = CreateEdgePanel("DamageVignette_Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero);
            SetVignetteAlpha(0f);
        }

        private Image CreateEdgePanel(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_canvasRoot, false);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return img;
        }

        private void BuildHealthBar()
        {
            _barPanel = CanvasHUDBuilder.CreatePanel(
                _canvasRoot,
                "HealthBarPanel",
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(18f, 16f),
                new Vector2(256f, 58f),
                new Color(0.05f, 0.07f, 0.10f, 0.88f),
                CanvasHUDBuilder.GetRoundedPanelSprite());

            _accentBar = CanvasHUDBuilder.CreatePanel(
                _barPanel.transform,
                "HealthAccent",
                new Vector2(0f, 0.14f),
                new Vector2(0f, 0.86f),
                new Vector2(0f, 0.5f),
                new Vector2(6f, 0f),
                new Vector2(4f, 0f),
                HealthyColor);

            _healthTitle = CanvasHUDBuilder.CreateText(
                _barPanel.transform,
                "HealthTitle",
                new Vector2(0f, 0.48f),
                new Vector2(0.45f, 1f),
                new Vector2(18f, 0f),
                new Vector2(0f, -4f),
                11,
                TextAnchor.MiddleLeft,
                new Color(0.72f, 0.79f, 0.90f, 0.95f),
                FontStyle.Bold);
            _healthTitle.text = "SALUD";

            _healthLabel = CanvasHUDBuilder.CreateText(
                _barPanel.transform,
                "HealthLabel",
                new Vector2(0.35f, 0.48f),
                new Vector2(0.84f, 1f),
                Vector2.zero,
                new Vector2(-4f, -4f),
                15,
                TextAnchor.MiddleRight,
                FicctUITheme.TextPrimary,
                FontStyle.Normal);
            _healthLabel.supportRichText = true;
            _healthLabel.text = "<b>100</b> <color=#94A3B8>/ 100</color>";

            _criticalBadge = CanvasHUDBuilder.CreateText(
                _barPanel.transform,
                "CriticalBadge",
                new Vector2(0.72f, 0.48f),
                new Vector2(1f, 1f),
                Vector2.zero,
                new Vector2(-12f, -4f),
                10,
                TextAnchor.MiddleRight,
                CriticalColor,
                FontStyle.Bold);
            _criticalBadge.text = "CRÍTICO";
            _criticalBadge.gameObject.SetActive(false);

            _fillBg = CanvasHUDBuilder.CreatePanel(
                _barPanel.transform,
                "HealthFillBg",
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(6f, 11f),
                new Vector2(-30f, 10f),
                new Color(0.12f, 0.15f, 0.20f, 0.95f),
                CanvasHUDBuilder.GetRoundedPanelSprite());

            var fillGo = new GameObject("HealthFill");
            fillGo.transform.SetParent(_fillBg.transform, false);
            _fillBar = fillGo.AddComponent<Image>();
            _fillBar.sprite = CanvasHUDBuilder.GetRoundedPanelSprite();
            _fillBar.type = Image.Type.Sliced;
            _fillBar.color = HealthyColor;
            _fillBar.raycastTarget = false;
            var rt = _fillBar.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void BuildDeathOverlay()
        {
            // Subtle transparent reddish tint (no blur, leaves live 3rd-person scene & Godzilla retreating visible)
            _deathDimmer = new GameObject("DeathDimmer").AddComponent<Image>();
            _deathDimmer.transform.SetParent(_canvasRoot, false);
            _deathDimmer.color = new Color(0.28f, 0.02f, 0.03f, 0.18f);
            _deathDimmer.raycastTarget = true;
            var dRt = _deathDimmer.rectTransform;
            dRt.anchorMin = Vector2.zero;
            dRt.anchorMax = Vector2.one;
            dRt.offsetMin = Vector2.zero;
            dRt.offsetMax = Vector2.zero;

            // Transparent container leaving the center clear so the fallen body is visible
            _deathPanel = CanvasHUDBuilder.CreatePanel(
                _deathDimmer.transform,
                "DeathPanel",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(720f, 520f),
                Color.clear);
            _deathPanel.raycastTarget = false;

            var title = CanvasHUDBuilder.CreateText(
                _deathPanel.transform,
                "DeathTitle",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-280f, 149f),
                new Vector2(280f, 221f),
                38,
                TextAnchor.MiddleCenter,
                new Color(0.96f, 0.24f, 0.24f, 0.96f),
                FontStyle.Bold);
            title.text = "HAS MUERTO";
            title.verticalOverflow = VerticalWrapMode.Overflow;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            var titleShadow = title.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            titleShadow.effectDistance = new Vector2(2f, -2f);

            var divider = CanvasHUDBuilder.CreatePanel(
                _deathPanel.transform,
                "DeathDivider",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 148f),
                new Vector2(360f, 2f),
                new Color(0.92f, 0.26f, 0.26f, 0.70f),
                CanvasHUDBuilder.GetGradientLineSprite());
            divider.raycastTarget = false;

            _deathCauseText = CanvasHUDBuilder.CreateText(
                _deathPanel.transform,
                "DeathCause",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-310f, 94f),
                new Vector2(310f, 142f),
                17,
                TextAnchor.MiddleCenter,
                new Color(0.92f, 0.94f, 0.97f, 0.92f),
                FontStyle.Normal);
            _deathCauseText.verticalOverflow = VerticalWrapMode.Overflow;
            _deathCauseText.text = "Causa: Impacto fatal";
            var causeShadow = _deathCauseText.gameObject.AddComponent<Shadow>();
            causeShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            causeShadow.effectDistance = new Vector2(1.5f, -1.5f);

            // Same button styling as Pause Menu: Left = REINICIAR | Right = SALIR
            var restartBtn = CanvasHUDBuilder.CreateButton(
                _deathPanel.transform,
                "RestartBtn",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-132f, -185f),
                new Vector2(220f, 58f),
                new Color(0.24f, 0.08f, 0.10f, 0.94f),
                "<b>REINICIAR</b>",
                18,
                CanvasHUDBuilder.GetRoundedButtonSprite());
            var restartOutline = restartBtn.gameObject.GetComponent<Outline>() ?? restartBtn.gameObject.AddComponent<Outline>();
            restartOutline.effectColor = new Color(0.92f, 0.32f, 0.34f, 0.85f);
            restartOutline.effectDistance = new Vector2(1.5f, -1.5f);
            restartBtn.onClick.AddListener(() => _onRestartRequested?.Invoke());

            var quitBtn = CanvasHUDBuilder.CreateButton(
                _deathPanel.transform,
                "QuitBtn",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(132f, -185f),
                new Vector2(220f, 58f),
                new Color(0.11f, 0.13f, 0.18f, 0.94f),
                "<b>SALIR</b>",
                18,
                CanvasHUDBuilder.GetRoundedButtonSprite());
            var quitOutline = quitBtn.gameObject.GetComponent<Outline>() ?? quitBtn.gameObject.AddComponent<Outline>();
            quitOutline.effectColor = new Color(0.62f, 0.68f, 0.78f, 0.80f);
            quitOutline.effectDistance = new Vector2(1.5f, -1.5f);
            quitBtn.onClick.AddListener(() =>
            {
                if (_onQuitRequested != null) _onQuitRequested.Invoke();
                else
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
            });

            _deathDimmer.gameObject.SetActive(false);
            _deathPanel.gameObject.SetActive(false);
        }
    }
}
