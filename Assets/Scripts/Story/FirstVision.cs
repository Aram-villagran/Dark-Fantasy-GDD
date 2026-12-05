using System;
using DarkFantasyGD.Core;
using DarkFantasyGD.Player;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Primera visión de Tessa en Camp: aparece sin aviso en un momento tranquilo (March levantado, quieto
    /// <c>stillTime</c> segundos y al menos <c>calmDelay</c> en el campamento), solo una vez y solo antes de la primera
    /// incursión del Acto I. Es borrosa, corta y no jugable: se bloquea el input de March (se apaga su PlayerInputReader).
    /// Contenido (GDD v1.7): Tessa sonriendo mientras planta brotes y un pañuelo con una mancha pálida que March «no ve»
    /// (no se resalta). Placeholder: overlay cálido y desaturado, figuras con sprites blancos de baja opacidad, varias
    /// copias desplazadas con temblor para simular el desenfoque. Sin texto.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FirstVision : MonoBehaviour
    {
        private const float StillInputSqr = 0.01f;
        private const float SproutGrowSpan = 0.15f;

        [SerializeField] private RunSession session;
        [SerializeField] private Act1Data data;
        [SerializeField] private PlayerController march;
        [Tooltip("Raíz de los visuales de la visión (se activa solo mientras dura).")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private SpriteRenderer overlay;
        [Tooltip("Una copia desplazada por elemento; todas se mueven con el temblor.")]
        [SerializeField] private Transform[] layers = new Transform[0];
        [SerializeField] private SpriteRenderer[] tessaRenderers = new SpriteRenderer[0];
        [Tooltip("Orden: capa 0 (brote 0..n-1), capa 1, ...")]
        [SerializeField] private SpriteRenderer[] sproutRenderers = new SpriteRenderer[0];
        [SerializeField, Min(1)] private int sproutsPerLayer = 4;
        [SerializeField] private SpriteRenderer[] handkerchiefRenderers = new SpriteRenderer[0];
        [SerializeField] private SpriteRenderer[] stainRenderers = new SpriteRenderer[0];

        private VisionPhase _phase = VisionPhase.Waiting;
        private float _campStart;
        private float _stillTimer;
        private float _visionStart;
        private Vector3[] _sproutBaseScales = new Vector3[0];
        private bool _inputBlocked;

        public VisionPhase Phase => _phase;
        public bool IsPlaying => _phase == VisionPhase.Playing;
        public bool HasPlayed => _phase == VisionPhase.Done;

        /// <summary>Segundos que lleva quieto March (sin input de movimiento).</summary>
        public float StillTimer => _stillTimer;

        /// <summary>Duración real de la última visión (0 si no ha terminado).</summary>
        public float LastDuration { get; private set; }

        /// <summary>Opacidad actual del overlay (0 fuera de la visión).</summary>
        public float OverlayAlpha => overlay != null ? overlay.color.a : 0f;

        public event Action VisionStarted;
        public event Action VisionEnded;

        /// <summary>
        /// True si la visión aún puede aparecer: el Acto I no ha pasado de la apertura y no ha empezado ninguna
        /// incursión. Una sesión nueva (Camp abierto directo) cuenta como primera visita.
        /// </summary>
        public static bool IsEligible(RunSession session)
        {
            return session != null && session.Act1Step < Act1Step.VisionSeen && session.RaidsBegun == 0;
        }

        private void Awake()
        {
            if (session == null || data == null || march == null || visualRoot == null || overlay == null)
            {
                Debug.LogError("[FirstVision] Faltan referencias (session, data, march, visualRoot, overlay).", this);
                enabled = false;
                return;
            }

            _sproutBaseScales = new Vector3[sproutRenderers.Length];
            for (int i = 0; i < sproutRenderers.Length; i++)
            {
                _sproutBaseScales[i] = sproutRenderers[i] != null ? sproutRenderers[i].transform.localScale : Vector3.one;
            }

            visualRoot.SetActive(false);
        }

        private void Start()
        {
            _campStart = Time.time;
            if (!IsEligible(session))
            {
                _phase = VisionPhase.Done;
            }
        }

        private void OnDisable()
        {
            // Si la escena se descarga durante la visión, no se deja el input apagado.
            RestoreInput();
        }

        private void Update()
        {
            if (_phase == VisionPhase.Waiting)
            {
                UpdateWaiting();
            }
            else if (_phase == VisionPhase.Playing)
            {
                UpdatePlaying();
            }
        }

        private void UpdateWaiting()
        {
            if (!IsEligible(session))
            {
                _phase = VisionPhase.Done;
                return;
            }

            bool free = !march.IsDowned && !march.IsDead && !march.IsCarried;
            bool moving = march.MoveInput.sqrMagnitude > StillInputSqr;
            if (!free || moving)
            {
                _stillTimer = 0f;
                return;
            }

            _stillTimer += Time.deltaTime;
            if (_stillTimer >= data.StillTime && Time.time - _campStart >= data.CalmDelay)
            {
                BeginVision();
            }
        }

        private void BeginVision()
        {
            // El paso se marca al empezar: aunque algo interrumpa la visión, no vuelve a aparecer.
            session.AdvanceAct1(Act1Step.VisionSeen);
            _phase = VisionPhase.Playing;
            _visionStart = Time.time;

            if (march.Input != null)
            {
                march.Input.enabled = false;
                _inputBlocked = true;
            }

            visualRoot.SetActive(true);
            ApplyVisuals(0f);
            VisionStarted?.Invoke();
        }

        private void UpdatePlaying()
        {
            float elapsed = Time.time - _visionStart;
            if (elapsed >= data.VisionDuration)
            {
                EndVision(elapsed);
                return;
            }

            ApplyVisuals(elapsed);
        }

        private void EndVision(float elapsed)
        {
            LastDuration = elapsed;
            _phase = VisionPhase.Done;
            ApplyVisuals(data.VisionDuration);
            visualRoot.SetActive(false);
            RestoreInput();
            VisionEnded?.Invoke();
        }

        private void RestoreInput()
        {
            if (_inputBlocked && march != null && march.Input != null)
            {
                march.Input.enabled = true;
            }

            _inputBlocked = false;
        }

        private void ApplyVisuals(float elapsed)
        {
            float duration = Mathf.Max(0.0001f, data.VisionDuration);
            float fadeIn = Mathf.Max(0.0001f, data.VisionFadeIn);
            float fadeOut = Mathf.Max(0.0001f, data.VisionFadeOut);
            float envelope = Mathf.Min(Mathf.Clamp01(elapsed / fadeIn), Mathf.Clamp01((duration - elapsed) / fadeOut));
            float progress = Mathf.Clamp01(elapsed / duration);

            SetAlpha(overlay, data.VisionOverlayColor, data.VisionOverlayAlpha * envelope);

            float figureAlpha = data.VisionFigureAlpha * envelope;
            SetAll(tessaRenderers, data.VisionFigureColor, figureAlpha);
            SetAll(handkerchiefRenderers, data.VisionHandkerchiefColor, figureAlpha);
            SetAll(stainRenderers, data.VisionStainColor, figureAlpha);
            SetAll(sproutRenderers, data.VisionSproutColor, figureAlpha);

            // Brotes: aparecen escalonados a lo largo de la visión.
            int perLayer = Mathf.Max(1, sproutsPerLayer);
            for (int i = 0; i < sproutRenderers.Length; i++)
            {
                if (sproutRenderers[i] == null)
                {
                    continue;
                }

                float start = (i % perLayer) / (float)perLayer * data.VisionSproutSpan;
                float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - start) / SproutGrowSpan));
                sproutRenderers[i].transform.localScale = _sproutBaseScales[i] * grow;
            }

            // Desenfoque: copias separadas en círculo, con un temblor suave.
            int count = layers.Length;
            for (int i = 0; i < count; i++)
            {
                if (layers[i] == null)
                {
                    continue;
                }

                float angle = (90f + 360f * i / Mathf.Max(1, count)) * Mathf.Deg2Rad;
                Vector2 baseOffset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * data.VisionBlurOffset;
                float t = Time.time * data.VisionShakeFrequency;
                Vector2 shake = new Vector2(
                    Mathf.PerlinNoise(t, i * 7.3f) - 0.5f,
                    Mathf.PerlinNoise(t, i * 7.3f + 100f) - 0.5f) * (2f * data.VisionShakeAmplitude);
                layers[i].localPosition = baseOffset + shake;
            }
        }

        private static void SetAll(SpriteRenderer[] renderers, Color color, float alpha)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                SetAlpha(renderers[i], color, alpha);
            }
        }

        private static void SetAlpha(SpriteRenderer renderer, Color color, float alpha)
        {
            if (renderer != null)
            {
                renderer.color = new Color(color.r, color.g, color.b, alpha);
            }
        }
    }
}
