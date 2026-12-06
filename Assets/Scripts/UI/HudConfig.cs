using DarkFantasyGD.Morality;
using UnityEngine;

namespace DarkFantasyGD.UI
{
    /// <summary>
    /// Datos de diseño del HUD uGUI: resolución de referencia, márgenes, barra de vida, indicador de moral,
    /// chatarra y aviso de piedad. Toda cifra, color o texto visual de las vistas sale de aquí.
    /// </summary>
    [CreateAssetMenu(menuName = "DarkFantasyGD/UI/Hud Config", fileName = "HudConfig")]
    public sealed class HudConfig : ScriptableObject
    {
        public const int MoralLevelCount = 5;

        [Header("Canvas")]
        [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);
        [Tooltip("0 = ajusta al ancho, 1 = ajusta al alto.")]
        [SerializeField, Range(0f, 1f)] private float matchWidthOrHeight = 0.5f;
        [Tooltip("Orden del Canvas (el fundido OnGUI siempre se dibuja por encima).")]
        [SerializeField] private int sortingOrder = 100;
        [Tooltip("Margen respecto a los bordes de la pantalla (píxeles de referencia).")]
        [SerializeField] private Vector2 margin = new Vector2(32f, 28f);
        [Tooltip("Separación vertical entre paneles apilados.")]
        [SerializeField, Min(0f)] private float panelSpacing = 10f;
        [SerializeField] private Color textColor = new Color(0.9f, 0.88f, 0.83f, 1f);
        [SerializeField, Min(6)] private int baseFontSize = 20;

        [Header("Barra de vida")]
        [SerializeField] private bool showHealth = true;
        [SerializeField] private Vector2 healthBarSize = new Vector2(340f, 26f);
        [Tooltip("Grosor del borde del fondo alrededor del relleno.")]
        [SerializeField, Min(0f)] private float healthBorder = 3f;
        [SerializeField] private Color healthBackgroundColor = new Color(0.07f, 0.06f, 0.06f, 0.85f);
        [SerializeField] private Color healthFillColor = new Color(0.62f, 0.14f, 0.12f, 1f);
        [SerializeField] private Color healthLowFillColor = new Color(0.9f, 0.32f, 0.12f, 1f);
        [Tooltip("Por debajo de esta fracción de vida (0 a 1) el relleno usa el color de vida baja.")]
        [SerializeField, Range(0f, 1f)] private float healthLowThreshold = 0.3f;
        [SerializeField] private bool showHealthLabel = true;
        [Tooltip("Formato del texto: {0} = vida actual, {1} = vida máxima.")]
        [SerializeField] private string healthLabelFormat = "{0}/{1}";
        [SerializeField, Min(6)] private int healthLabelFontSize = 16;

        [Header("Moral (solo nivel, nunca el valor numérico)")]
        [SerializeField] private bool showMorality = true;
        [Tooltip("Formato del texto: {0} = nombre del nivel.")]
        [SerializeField] private string moralityLabelFormat = "{0}";
        [Tooltip("Nombres de los niveles 1 a 5 (Luz Blanca ... Vigilia del Alba).")]
        [SerializeField] private string[] moralityLevelNames =
        {
            "Luz Blanca", "Hierro Oxidado", "Ceniza Tibia", "Rescoldo Sereno", "Vigilia del Alba"
        };
        [Tooltip("Colores de los niveles 1 a 5.")]
        [SerializeField] private Color[] moralityLevelColors =
        {
            new Color(0.95f, 0.95f, 0.9f, 1f),
            new Color(0.62f, 0.4f, 0.28f, 1f),
            new Color(0.62f, 0.6f, 0.58f, 1f),
            new Color(0.9f, 0.55f, 0.25f, 1f),
            new Color(1f, 0.82f, 0.45f, 1f)
        };
        [SerializeField] private Color moralityInactiveMarkColor = new Color(0.25f, 0.24f, 0.23f, 0.8f);
        [SerializeField] private Vector2 moralityMarkSize = new Vector2(26f, 8f);
        [SerializeField, Min(0f)] private float moralityMarkSpacing = 6f;
        [Tooltip("Multiplicador de tamaño de la marca del nivel actual.")]
        [SerializeField, Min(1f)] private float moralityActiveMarkScale = 1.35f;
        [SerializeField, Min(6)] private int moralityFontSize = 18;

        [Header("Chatarra")]
        [SerializeField] private bool showScrap = true;
        [Tooltip("Formato de la bolsa de la incursión: {0} = total.")]
        [SerializeField] private string scrapBagFormat = "Bolsa: {0}";
        [Tooltip("Formato del alijo del campamento: {0} = total.")]
        [SerializeField] private string scrapStashFormat = "Alijo: {0}";
        [Tooltip("Formato de cada tipo: {0} = nombre, {1} = cantidad.")]
        [SerializeField] private string scrapEntryFormat = "  {0} x{1}";
        [SerializeField] private Vector2 scrapPanelSize = new Vector2(320f, 240f);
        [SerializeField, Min(6)] private int scrapFontSize = 18;

        [Header("Aviso de piedad")]
        [SerializeField] private bool showMercyPrompt = true;
        [Tooltip("Color base del texto (el alfa lo marca MercyHint).")]
        [SerializeField] private Color mercyColor = new Color(0.78f, 0.76f, 0.72f, 1f);
        [SerializeField, Min(6)] private int mercyFontSize = 22;
        [Tooltip("Posición vertical desde arriba (0 a 1).")]
        [SerializeField, Range(0f, 1f)] private float mercyScreenY = 0.9f;
        [SerializeField] private Vector2 mercyAreaSize = new Vector2(1200f, 60f);

        [Header("Viñeta del Veredicto (azul medianoche con foco lunar)")]
        [SerializeField] private bool showVerdictVignette = true;
        [Tooltip("Color de los bordes de la viñeta (azul medianoche). Su alfa se ignora: lo marca verdictMaxAlpha.")]
        [SerializeField] private Color verdictEdgeColor = new Color(0.05f, 0.07f, 0.18f, 1f);
        [Tooltip("Opacidad de los bordes con la viñeta completamente visible.")]
        [SerializeField, Range(0f, 1f)] private float verdictMaxAlpha = 0.85f;
        [Tooltip("Radio del foco lunar transparente del centro (0 a 1; 1 = hasta la esquina). Se aplica al generar la textura.")]
        [SerializeField, Range(0f, 0.95f)] private float verdictMoonInnerRadius = 0.35f;
        [Tooltip("Exponente de la caída desde el foco hasta el borde (mayor = transición más brusca). Se aplica al generar la textura.")]
        [SerializeField, Range(0.5f, 6f)] private float verdictMoonFalloff = 1.8f;
        [Tooltip("Segundos (sin escalar) que tarda en aparecer al abrirse el Veredicto.")]
        [SerializeField, Min(0.01f)] private float verdictFadeInDuration = 0.25f;
        [Tooltip("Segundos (sin escalar) que tarda en desaparecer al cerrarse.")]
        [SerializeField, Min(0.01f)] private float verdictFadeOutDuration = 0.4f;
        [Tooltip("Color del destello al rematar (carmesí). Solo se usa con Executed.")]
        [SerializeField] private Color verdictFlashColor = new Color(0.86f, 0.08f, 0.24f, 1f);
        [Tooltip("Opacidad máxima del destello carmesí.")]
        [SerializeField, Range(0f, 1f)] private float verdictFlashAlpha = 0.6f;
        [Tooltip("Segundos (sin escalar) que tarda el destello en desvanecerse.")]
        [SerializeField, Min(0.01f)] private float verdictFlashDuration = 0.5f;

        public bool ShowVerdictVignette => showVerdictVignette;
        public Color VerdictEdgeColor => verdictEdgeColor;
        public float VerdictMaxAlpha => verdictMaxAlpha;
        public float VerdictMoonInnerRadius => verdictMoonInnerRadius;
        public float VerdictMoonFalloff => verdictMoonFalloff;
        public float VerdictFadeInDuration => verdictFadeInDuration;
        public float VerdictFadeOutDuration => verdictFadeOutDuration;
        public Color VerdictFlashColor => verdictFlashColor;
        public float VerdictFlashAlpha => verdictFlashAlpha;
        public float VerdictFlashDuration => verdictFlashDuration;

        public Vector2 ReferenceResolution => referenceResolution;
        public float MatchWidthOrHeight => matchWidthOrHeight;
        public int SortingOrder => sortingOrder;
        public Vector2 Margin => margin;
        public float PanelSpacing => panelSpacing;
        public Color TextColor => textColor;
        public int BaseFontSize => baseFontSize;

        public bool ShowHealth => showHealth;
        public Vector2 HealthBarSize => healthBarSize;
        public float HealthBorder => healthBorder;
        public Color HealthBackgroundColor => healthBackgroundColor;
        public Color HealthFillColor => healthFillColor;
        public Color HealthLowFillColor => healthLowFillColor;
        public float HealthLowThreshold => healthLowThreshold;
        public bool ShowHealthLabel => showHealthLabel;
        public string HealthLabelFormat => healthLabelFormat;
        public int HealthLabelFontSize => healthLabelFontSize;

        public bool ShowMorality => showMorality;
        public string MoralityLabelFormat => moralityLabelFormat;
        public Color MoralityInactiveMarkColor => moralityInactiveMarkColor;
        public Vector2 MoralityMarkSize => moralityMarkSize;
        public float MoralityMarkSpacing => moralityMarkSpacing;
        public float MoralityActiveMarkScale => moralityActiveMarkScale;
        public int MoralityFontSize => moralityFontSize;

        public bool ShowScrap => showScrap;
        public string ScrapBagFormat => scrapBagFormat;
        public string ScrapStashFormat => scrapStashFormat;
        public string ScrapEntryFormat => scrapEntryFormat;
        public Vector2 ScrapPanelSize => scrapPanelSize;
        public int ScrapFontSize => scrapFontSize;

        public bool ShowMercyPrompt => showMercyPrompt;
        public Color MercyColor => mercyColor;
        public int MercyFontSize => mercyFontSize;
        public float MercyScreenY => mercyScreenY;
        public Vector2 MercyAreaSize => mercyAreaSize;

        /// <summary>Nombre del nivel moral (vacío si faltan datos).</summary>
        public string GetLevelName(MoralLevel level)
        {
            int index = (int)level - 1;
            return moralityLevelNames != null && index >= 0 && index < moralityLevelNames.Length
                ? moralityLevelNames[index]
                : string.Empty;
        }

        /// <summary>Color del nivel moral (blanco si faltan datos).</summary>
        public Color GetLevelColor(MoralLevel level)
        {
            int index = (int)level - 1;
            return moralityLevelColors != null && index >= 0 && index < moralityLevelColors.Length
                ? moralityLevelColors[index]
                : Color.white;
        }

        /// <summary>True si los datos son coherentes (los usa el check del editor).</summary>
        public bool IsValid()
        {
            if (referenceResolution.x <= 0f || referenceResolution.y <= 0f) return false;
            if (healthBarSize.x <= 0f || healthBarSize.y <= 0f) return false;
            if (verdictFadeInDuration <= 0f || verdictFadeOutDuration <= 0f || verdictFlashDuration <= 0f) return false;
            if (verdictMaxAlpha <= 0f || verdictFlashAlpha <= 0f || verdictMoonInnerRadius >= 1f || verdictMoonFalloff <= 0f) return false;
            if (moralityLevelNames == null || moralityLevelNames.Length != MoralLevelCount) return false;
            if (moralityLevelColors == null || moralityLevelColors.Length != MoralLevelCount) return false;
            for (int i = 0; i < MoralLevelCount; i++)
            {
                if (string.IsNullOrEmpty(moralityLevelNames[i])) return false;
            }

            return !string.IsNullOrEmpty(healthLabelFormat) && !string.IsNullOrEmpty(scrapBagFormat)
                && !string.IsNullOrEmpty(scrapStashFormat) && !string.IsNullOrEmpty(scrapEntryFormat);
        }

        private void OnValidate()
        {
            referenceResolution.x = Mathf.Max(1f, referenceResolution.x);
            referenceResolution.y = Mathf.Max(1f, referenceResolution.y);

            if (moralityLevelNames == null || moralityLevelNames.Length != MoralLevelCount)
            {
                System.Array.Resize(ref moralityLevelNames, MoralLevelCount);
            }

            if (moralityLevelColors == null || moralityLevelColors.Length != MoralLevelCount)
            {
                System.Array.Resize(ref moralityLevelColors, MoralLevelCount);
            }
        }
    }
}
