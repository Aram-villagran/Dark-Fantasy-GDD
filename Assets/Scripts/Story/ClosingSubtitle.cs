using System;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Texto placeholder dibujado con OnGUI: un subtítulo (parte baja) o una tarjeta centrada, según la configuración.
    /// Muestra un texto durante unos segundos y se oculta solo. Es el ÚNICO medio de texto de historia del cierre.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ClosingSubtitle : MonoBehaviour
    {
        [SerializeField] private bool centered;
        [SerializeField, Min(8)] private int fontSize = 26;

        private GUIStyle _style;
        private string _text = string.Empty;
        private float _endTime;

        /// <summary>Texto visible ahora (cadena vacía si no hay).</summary>
        public string CurrentText => IsVisible ? _text : string.Empty;

        public bool IsVisible => !string.IsNullOrEmpty(_text) && Time.unscaledTime < _endTime;

        /// <summary>Se emite al mostrar un texto.</summary>
        public event Action<string> Shown;

        /// <summary>Se emite al ocultarse (por tiempo o por <see cref="Hide"/>).</summary>
        public event Action Hidden;

        /// <summary>Muestra el texto durante <paramref name="duration"/> segundos (tiempo real).</summary>
        public void Show(string text, float duration)
        {
            _text = text ?? string.Empty;
            _endTime = Time.unscaledTime + Mathf.Max(0f, duration);
            Shown?.Invoke(_text);
        }

        public void Hide()
        {
            if (string.IsNullOrEmpty(_text))
            {
                return;
            }

            _text = string.Empty;
            Hidden?.Invoke();
        }

        private void Update()
        {
            if (!string.IsNullOrEmpty(_text) && Time.unscaledTime >= _endTime)
            {
                Hide();
            }
        }

        private void OnGUI()
        {
            if (!IsVisible)
            {
                return;
            }

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = fontSize,
                    fontStyle = centered ? FontStyle.Bold : FontStyle.Italic,
                    wordWrap = true
                };
                _style.normal.textColor = Color.white;
            }

            float height = centered ? 80f : 70f;
            float y = centered ? (Screen.height - height) * 0.5f : Screen.height - height - 40f;
            Rect area = new Rect(Screen.width * 0.1f, y, Screen.width * 0.8f, height);

            // Sombra simple para legibilidad sobre cualquier fondo.
            Color previous = _style.normal.textColor;
            _style.normal.textColor = Color.black;
            GUI.Label(new Rect(area.x + 2f, area.y + 2f, area.width, area.height), _text, _style);
            _style.normal.textColor = previous;
            GUI.Label(area, _text, _style);
        }
    }
}
