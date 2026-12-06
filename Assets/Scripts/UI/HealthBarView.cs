using DarkFantasyGD.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace DarkFantasyGD.UI
{
    /// <summary>
    /// Barra de vida del HUD: fondo + relleno (se recorta por anclas, sin sprite) y texto opcional «actual/máx».
    /// Se actualiza con <see cref="Health.Changed"/>. Aspecto y colores salen de <see cref="HudConfig"/>.
    /// </summary>
    public sealed class HealthBarView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Image fill;
        [SerializeField] private Text label;

        private HudConfig _config;
        private Health _health;

        /// <summary>Fracción de relleno actual (0 a 1).</summary>
        public float FillRatio { get; private set; }

        /// <summary>Texto mostrado en la etiqueta (vacío si está oculta).</summary>
        public string LabelText => label != null ? label.text : string.Empty;

        /// <summary>Color actual del relleno.</summary>
        public Color FillColor => fill != null ? fill.color : Color.clear;

        /// <summary>Vincula la vista con la vida del jugador y aplica el aspecto.</summary>
        public void Bind(HudConfig config, Health health)
        {
            Unbind();
            _config = config;
            _health = health;

            if (_config == null || !_config.ShowHealth || _health == null || background == null || fill == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            ApplyLayout();
            _health.Changed += HandleChanged;
            HandleChanged(_health.Current, _health.Max);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (_health != null)
            {
                _health.Changed -= HandleChanged;
            }

            _health = null;
        }

        private void ApplyLayout()
        {
            RectTransform root = (RectTransform)transform;
            HudFont.Place(root, new Vector2(0f, 1f), new Vector2(_config.Margin.x, -_config.Margin.y), _config.HealthBarSize);

            background.color = _config.HealthBackgroundColor;
            RectTransform backgroundRect = background.rectTransform;
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;

            if (label != null)
            {
                HudFont.EnsureFont(label);
                label.gameObject.SetActive(_config.ShowHealthLabel);
                label.fontSize = _config.HealthLabelFontSize;
                label.color = _config.TextColor;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                RectTransform labelRect = label.rectTransform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
            }
        }

        private void HandleChanged(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            FillRatio = ratio;

            float border = _config.HealthBorder;
            float innerWidth = Mathf.Max(0f, _config.HealthBarSize.x - 2f * border);
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(border, border);
            fillRect.offsetMax = new Vector2(-border - (1f - ratio) * innerWidth, -border);
            fill.color = ratio <= _config.HealthLowThreshold ? _config.HealthLowFillColor : _config.HealthFillColor;

            if (label != null && _config.ShowHealthLabel)
            {
                label.text = string.Format(_config.HealthLabelFormat, Mathf.CeilToInt(current), Mathf.CeilToInt(max));
            }
        }
    }
}
