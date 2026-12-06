using UnityEngine;
using UnityEngine.UI;

namespace DarkFantasyGD.UI
{
    /// <summary>Utilidades internas del HUD: fuente integrada y configuración común de textos.</summary>
    internal static class HudFont
    {
        private static Font s_font;

        /// <summary>Fuente integrada de Unity (no hace falta importar TextMeshPro).</summary>
        public static Font Get()
        {
            if (s_font == null)
            {
                s_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            return s_font;
        }

        /// <summary>Deja el texto con la fuente integrada si no tiene ninguna.</summary>
        public static void EnsureFont(Text text)
        {
            if (text != null && text.font == null)
            {
                text.font = Get();
            }
        }

        /// <summary>Coloca un RectTransform anclado a un punto, con pivote igual al ancla.</summary>
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
