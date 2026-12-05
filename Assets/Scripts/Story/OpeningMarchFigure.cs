using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// March en la apertura: un desconocido medio muerto bajo los escombros. Es solo un visual (sin PlayerController,
    /// porque no es jugable ni necesita datos de combate): una figura oscura con un halo pálido pulsante y una
    /// Light2D pequeña que brillan con el Resplandor. Placeholder visual.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OpeningMarchFigure : MonoBehaviour
    {
        [SerializeField] private Act1Data data;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer halo;
        [SerializeField] private Light2D glowLight;

        private const float SortingOrderFactor = 100f;

        /// <summary>Pulso actual entre 0 y 1 (para checks y efectos).</summary>
        public float CurrentPulse { get; private set; }

        private void Awake()
        {
            if (data == null || halo == null || body == null)
            {
                Debug.LogError("[OpeningMarchFigure] Faltan referencias (data, body, halo).", this);
                enabled = false;
            }
        }

        private void Update()
        {
            CurrentPulse = 0.5f + 0.5f * Mathf.Sin(Time.time * data.GlowPulseSpeed * Mathf.PI * 2f);

            Color color = data.HaloColor;
            color.a = Mathf.Lerp(data.HaloAlphaMin, data.HaloAlphaMax, CurrentPulse);
            halo.color = color;

            if (glowLight != null)
            {
                glowLight.color = data.HaloColor;
                glowLight.intensity = Mathf.Lerp(data.GlowLightIntensityMin, data.GlowLightIntensityMax, CurrentPulse);
            }
        }

        private void LateUpdate()
        {
            // Orden por profundidad (como el resto de personajes) para que los escombros lo cubran en su sitio.
            int order = Mathf.RoundToInt(-transform.position.y * SortingOrderFactor);
            body.sortingOrder = order;
            halo.sortingOrder = order - 1;
        }
    }
}
