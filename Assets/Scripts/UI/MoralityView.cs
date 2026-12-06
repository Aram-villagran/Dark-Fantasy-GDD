using DarkFantasyGD.Morality;
using UnityEngine;
using UnityEngine.UI;

namespace DarkFantasyGD.UI
{
    /// <summary>
    /// Indicador de moral: nombre del nivel actual y cinco marcas (la actual resaltada con el color del nivel).
    /// Muestra solo el nivel, nunca el valor numérico. Se oculta si no hay <see cref="PlayerMorality"/>.
    /// </summary>
    public sealed class MoralityView : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private Image[] marks = new Image[HudConfig.MoralLevelCount];

        private HudConfig _config;
        private PlayerMorality _morality;

        /// <summary>Índice (0 a 4) de la marca resaltada; -1 si no hay nivel.</summary>
        public int ActiveMarkIndex { get; private set; } = -1;

        /// <summary>Texto del nivel mostrado.</summary>
        public string LevelText => label != null ? label.text : string.Empty;

        /// <summary>Color del texto del nivel.</summary>
        public Color LevelColor => label != null ? label.color : Color.clear;

        /// <summary>Vincula la vista con la moral del jugador (null la oculta). topOffset = distancia desde el borde superior.</summary>
        public void Bind(HudConfig config, PlayerMorality morality, float topOffset)
        {
            Unbind();
            _config = config;
            _morality = morality;

            bool valid = _config != null && _config.ShowMorality && _morality != null && label != null
                && marks != null && marks.Length == HudConfig.MoralLevelCount;
            for (int i = 0; valid && i < marks.Length; i++)
            {
                valid &= marks[i] != null;
            }

            if (!valid)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            ApplyLayout(topOffset);
            _morality.LevelChanged += HandleLevelChanged;
            Refresh(_morality.Level);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (_morality != null)
            {
                _morality.LevelChanged -= HandleLevelChanged;
            }

            _morality = null;
        }

        private void ApplyLayout(float topOffset)
        {
            Vector2 markSize = _config.MoralityMarkSize;
            float spacing = _config.MoralityMarkSpacing;
            float rowWidth = HudConfig.MoralLevelCount * markSize.x + (HudConfig.MoralLevelCount - 1) * spacing;
            float labelHeight = _config.MoralityFontSize * 1.4f;
            float markRowHeight = markSize.y * _config.MoralityActiveMarkScale;

            HudFont.Place(
                (RectTransform)transform,
                new Vector2(0f, 1f),
                new Vector2(_config.Margin.x, -topOffset),
                new Vector2(rowWidth, labelHeight + markRowHeight));

            HudFont.EnsureFont(label);
            label.fontSize = _config.MoralityFontSize;
            label.alignment = TextAnchor.UpperLeft;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 1f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.pivot = new Vector2(0f, 1f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = new Vector2(0f, labelHeight);

            for (int i = 0; i < marks.Length; i++)
            {
                RectTransform markRect = marks[i].rectTransform;
                markRect.anchorMin = Vector2.zero;
                markRect.anchorMax = Vector2.zero;
                markRect.pivot = new Vector2(0.5f, 0f);
                markRect.anchoredPosition = new Vector2(markSize.x * 0.5f + i * (markSize.x + spacing), 0f);
                markRect.sizeDelta = markSize;
            }
        }

        private void HandleLevelChanged(MoralLevel previous, MoralLevel current)
        {
            Refresh(current);
        }

        private void Refresh(MoralLevel level)
        {
            Color levelColor = _config.GetLevelColor(level);
            label.text = string.Format(_config.MoralityLabelFormat, _config.GetLevelName(level));
            label.color = levelColor;
            ActiveMarkIndex = (int)level - 1;

            for (int i = 0; i < marks.Length; i++)
            {
                bool active = i == ActiveMarkIndex;
                marks[i].color = active ? levelColor : _config.MoralityInactiveMarkColor;
                marks[i].rectTransform.localScale = active
                    ? new Vector3(1f, _config.MoralityActiveMarkScale, 1f)
                    : Vector3.one;
            }
        }
    }
}
