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

        // hitFlashTint y parryFailColor sustituyen a los antiguos campos de color rojo: el nombre nuevo hace que las
        // escenas guardadas tomen estos valores en vez de arrastrar los rojos serializados.
        [Header("Colores")]
        [Tooltip("Golpe recibido: blanco hueso (el rojo carmesí queda reservado al aviso letal y al remate).")]
        [SerializeField] private Color hitFlashTint = new Color(0.93f, 0.9f, 0.8f);
        [SerializeField] private Color deadColor = new Color(0.2f, 0.2f, 0.2f);
        [Tooltip("Parry fallido: gris hierro apagado.")]
        [SerializeField] private Color parryFailColor = new Color(0.36f, 0.37f, 0.4f);
        [SerializeField] private Color parryWindowColor = Color.cyan;
        [SerializeField] private Color parryRecoveryColor = new Color(0.45f, 0.55f, 0.7f);
        [SerializeField] private Color deflectFlashColor = Color.white;
        [SerializeField] private Color radianceFlashColor = new Color(1f, 1f, 0.8f);
        [SerializeField] private Color selfDamageFlashColor = new Color(0.8f, 0.2f, 0.9f);

        [Header("Tiempos")]
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.15f;
        [SerializeField, Min(0f)] private float deflectFlashDuration = 0.1f;

        private Color _baseColor = Color.white;
        private float _hitFlashTimer;
        private float _deflectFlashTimer;
        private float _radianceFlashTimer;
        private float _selfDamageFlashTimer;

        /// <summary>Color de la ventana de parry (lo reutiliza Malen en el flashback para hacer el mismo parry).</summary>
        public Color ParryWindowColor => parryWindowColor;

        /// <summary>Color de la postura de parry tras cerrarse la ventana.</summary>
        public Color ParryRecoveryColor => parryRecoveryColor;

        /// <summary>Color del destello al desviar un golpe (parry perfecto).</summary>
        public Color DeflectFlashColor => deflectFlashColor;

        /// <summary>Segundos que dura el destello al desviar un golpe.</summary>
        public float DeflectFlashDuration => deflectFlashDuration;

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
                controller.RadianceUsed += HandleRadianceUsed;
            }
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.HitReceived -= HandleHitReceived;
                controller.RadianceUsed -= HandleRadianceUsed;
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
            _radianceFlashTimer -= Time.deltaTime;
            _selfDamageFlashTimer -= Time.deltaTime;

            Color color;
            if (controller.IsDead)
            {
                color = deadColor;
            }
            else if (_selfDamageFlashTimer > 0f)
            {
                color = selfDamageFlashColor;
            }
            else if (_radianceFlashTimer > 0f)
            {
                color = radianceFlashColor;
            }
            else if (_deflectFlashTimer > 0f)
            {
                color = deflectFlashColor;
            }
            else if (_hitFlashTimer > 0f)
            {
                color = hitFlashTint;
            }
            else if (controller.IsExposed)
            {
                color = parryFailColor;
            }
            else if (controller.IsParryWindowActive)
            {
                color = parryWindowColor;
            }
            else if (controller.IsParryRecovery)
            {
                color = parryRecoveryColor;
            }
            else
            {
                color = _baseColor;
            }

            CurrentColor = color;
            spriteRenderer.color = color;
        }

        private void HandleRadianceUsed(float damage, float selfDamage, int hits)
        {
            _radianceFlashTimer = hitFlashDuration;
            if (selfDamage > 0f)
            {
                _selfDamageFlashTimer = hitFlashDuration;
            }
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
