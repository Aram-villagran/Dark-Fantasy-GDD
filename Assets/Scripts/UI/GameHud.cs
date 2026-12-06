using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using DarkFantasyGD.Story;
using UnityEngine;
using UnityEngine.UI;

namespace DarkFantasyGD.UI
{
    /// <summary>
    /// Raíz del HUD uGUI (Canvas Screen Space Overlay, sin EventSystem: no hay interacción). Aplica la configuración
    /// del Canvas desde <see cref="HudConfig"/> y vincula cada vista con su fuente de datos. PlayerMorality, los
    /// MercyHint y la sesión son opcionales: sin ellos la vista correspondiente se oculta.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private HudConfig config;

        [Header("Datos")]
        [SerializeField] private Health marchHealth;
        [Tooltip("Opcional: sin moral en la escena el indicador se oculta.")]
        [SerializeField] private PlayerMorality morality;
        [Tooltip("Opcional: March, para la viñeta del Veredicto.")]
        [SerializeField] private PlayerController march;
        [Tooltip("Opcional: avisos de rematar o perdonar de la escena.")]
        [SerializeField] private MercyHint[] mercyHints = new MercyHint[0];
        [Tooltip("Opcional: sin sesión la chatarra se oculta.")]
        [SerializeField] private RunSession session;

        [Header("Vistas")]
        [SerializeField] private HealthBarView healthView;
        [SerializeField] private MoralityView moralityView;
        [SerializeField] private ScrapView scrapView;
        [SerializeField] private MercyPromptView mercyView;
        [Tooltip("Viñeta del Veredicto (se vincula a March; si falta, el Veredicto no la muestra).")]
        [SerializeField] private VerdictVignetteView verdictView;

        public HudConfig Config => config;
        public HealthBarView HealthView => healthView;
        public MoralityView MoralityView => moralityView;
        public ScrapView ScrapView => scrapView;
        public MercyPromptView MercyView => mercyView;
        public VerdictVignetteView VerdictView => verdictView;

        private void Awake()
        {
            if (config == null || marchHealth == null || healthView == null || moralityView == null
                || scrapView == null || mercyView == null)
            {
                Debug.LogError("[GameHud] Faltan referencias (config, marchHealth o vistas).", this);
                enabled = false;
                return;
            }

            ApplyCanvas();
        }

        // Start: para entonces Health y PlayerMorality ya han inicializado su estado en su Awake.
        private void Start()
        {
            if (!enabled)
            {
                return;
            }

            healthView.Bind(config, marchHealth);

            float moralityTop = config.Margin.y;
            if (config.ShowHealth)
            {
                moralityTop += config.HealthBarSize.y + config.PanelSpacing;
            }

            moralityView.Bind(config, morality, moralityTop);
            scrapView.Bind(config, session);
            mercyView.Bind(config, mercyHints);

            if (verdictView != null)
            {
                verdictView.Bind(config, march);
            }
        }

        private void ApplyCanvas()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = config.SortingOrder;
            }

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = config.ReferenceResolution;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = config.MatchWidthOrHeight;
            }
        }
    }
}
