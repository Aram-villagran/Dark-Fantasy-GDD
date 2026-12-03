using DarkFantasyGD.Combat;
using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// Feedback placeholder: tiñe el sprite del jugador según el estado de combate. Se sustituirá por arte final.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerFeedbackTint : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private PlayerController controller;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Colores")]
        [SerializeField] private Color hitColor = new Color(1f, 0.15f, 0.15f);
        [SerializeField] private Color deadColor = new Color(0.2f, 0.2f, 0.2f);
        [SerializeField] private Color exposedColor = new Color(0.5f, 0.05f, 0.05f);
        [SerializeField] private Color parryWindowColor = Color.cyan;
        [SerializeField] private Color parryRecoveryColor = new Color(0.45f, 0.55f, 0.7f);
        [SerializeField] private Color counterWindowColor = Color.yellow;
        [SerializeField] private Color deflectFlashColor = Color.white;

        [Header("Tiempos")]
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.15f;
        [SerializeField, Min(0f)] private float deflectFlashDuration = 0.1f;

        private Color _baseColor = Color.white;
        private float _hitFlashTimer;
        private float _deflectFlashTimer;

        /// <summary>Color aplicado en el último Update (para checks).</summary>
        public Color CurrentColor { get; private set; } = Color.white;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<PlayerController>();
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                _baseColor = spriteRenderer.color;
            }
        }

        private void OnEnable()
        {
            if (controller != null)
            {
                controller.HitReceived += HandleHitReceived;
            }
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.HitReceived -= HandleHitReceived;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = _baseColor;
            }
        }

        private void Update()
        {
            if (spriteRenderer == null || controller == null)
            {
                return;
            }

            _hitFlashTimer -= Time.deltaTime;
            _deflectFlashTimer -= Time.deltaTime;

            Color color;
            if (controller.IsDead)
            {
                color = deadColor;
            }
            else if (_deflectFlashTimer > 0f)
            {
                color = deflectFlashColor;
            }
            else if (_hitFlashTimer > 0f)
            {
                color = hitColor;
            }
            else if (controller.IsExposed)
            {
                color = exposedColor;
            }
            else if (controller.IsParryWindowActive)
            {
                color = parryWindowColor;
            }
            else if (controller.IsParryRecovery)
            {
                color = parryRecoveryColor;
            }
            else if (controller.IsCounterWindowOpen)
            {
                color = counterWindowColor;
            }
            else
            {
                color = _baseColor;
            }

            CurrentColor = color;
            spriteRenderer.color = color;
        }

        private void HandleHitReceived(HitInfo hit, HitResult result)
        {
            if (result == HitResult.Hit)
            {
                _hitFlashTimer = hitFlashDuration;
            }
            else if (result == HitResult.Parried)
            {
                _deflectFlashTimer = deflectFlashDuration;
            }
        }
    }
}
