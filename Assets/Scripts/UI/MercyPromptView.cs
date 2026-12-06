using DarkFantasyGD.Story;
using UnityEngine;
using UnityEngine.UI;

namespace DarkFantasyGD.UI
{
    /// <summary>
    /// Aviso de rematar o perdonar: pinta el estado de uno o varios <see cref="MercyHint"/> (texto y opacidad);
    /// la lógica de cuándo aparece sigue en MercyHint. Color, tamaño y posición salen de <see cref="HudConfig"/>.
    /// </summary>
    public sealed class MercyPromptView : MonoBehaviour
    {
        [SerializeField] private Text label;

        private HudConfig _config;
        private MercyHint[] _hints;

        /// <summary>Texto mostrado ahora mismo (vacío si el aviso está oculto).</summary>
        public string DisplayedText => label != null && label.enabled ? label.text : string.Empty;

        /// <summary>Opacidad actual del texto.</summary>
        public float DisplayedAlpha => label != null && label.enabled ? label.color.a : 0f;

        /// <summary>Vincula la vista con los avisos (puede ser un array vacío: la vista queda inerte).</summary>
        public void Bind(HudConfig config, MercyHint[] hints)
        {
            _config = config;
            _hints = hints;

            bool valid = _config != null && _config.ShowMercyPrompt && label != null && hints != null && hints.Length > 0;
            if (!valid)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            HudFont.EnsureFont(label);
            label.fontSize = _config.MercyFontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            HudFont.Place(
                (RectTransform)transform,
                new Vector2(0.5f, 1f - _config.MercyScreenY),
                Vector2.zero,
                _config.MercyAreaSize);

            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            label.enabled = false;
        }

        private void LateUpdate()
        {
            if (_config == null || _hints == null || label == null)
            {
                return;
            }

            MercyHint best = null;
            for (int i = 0; i < _hints.Length; i++)
            {
                MercyHint hint = _hints[i];
                if (hint != null && hint.Visible && (best == null || hint.Alpha > best.Alpha))
                {
                    best = hint;
                }
            }

            if (best == null)
            {
                label.enabled = false;
                return;
            }

            Color color = _config.MercyColor;
            color.a = best.Alpha;
            label.text = best.Text;
            label.color = color;
            label.enabled = true;
        }
    }
}
