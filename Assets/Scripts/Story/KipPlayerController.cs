using DarkFantasyGD.Player;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Kip controlado por el jugador (apertura del Acto I). Se mueve con el mismo esquema de entrada que March
    /// (PlayerInputReader). NO tiene dash ni ataque: no se suscribe a esos eventos, así que pulsarlos no hace nada
    /// (es intencional: el dash viene del Resplandor). Mientras está bloqueado sigue una velocidad guionizada.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputReader))]
    [DisallowMultipleComponent]
    public sealed class KipPlayerController : MonoBehaviour
    {
        private const float SortingOrderFactor = 100f;
        private const float FacingThresholdSqr = 0.04f;

        [SerializeField] private Act1Data data;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private SpriteRenderer visual;

        private Rigidbody2D _body;

        /// <summary>Con true se ignora la entrada del jugador y se usa <see cref="ScriptedVelocity"/>.</summary>
        public bool ControlLocked { get; set; }

        /// <summary>Velocidad impuesta por la escena mientras el control está bloqueado.</summary>
        public Vector2 ScriptedVelocity { get; set; }

        /// <summary>Multiplicador de la velocidad (menor que 1 mientras arrastra).</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        public Rigidbody2D Body => _body;
        public PlayerInputReader Input => inputReader;
        public Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;
        public Vector2 Velocity => _body != null ? _body.linearVelocity : Vector2.zero;
        public Vector2 FacingDirection { get; private set; } = Vector2.down;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            if (inputReader == null)
            {
                inputReader = GetComponent<PlayerInputReader>();
            }

            if (data == null)
            {
                Debug.LogError("[KipPlayerController] Falta Act1Data.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            Vector2 input = ControlLocked || inputReader == null ? Vector2.zero : Vector2.ClampMagnitude(inputReader.MoveInput, 1f);
            if (input.sqrMagnitude > FacingThresholdSqr)
            {
                FacingDirection = input.normalized;
            }
        }

        private void FixedUpdate()
        {
            if (ControlLocked)
            {
                _body.linearVelocity = ScriptedVelocity;
                return;
            }

            Vector2 input = inputReader != null ? Vector2.ClampMagnitude(inputReader.MoveInput, 1f) : Vector2.zero;
            Vector2 target = input * (data.KipMoveSpeed * SpeedMultiplier);
            _body.linearVelocity = Vector2.MoveTowards(_body.linearVelocity, target, data.KipAcceleration * Time.fixedDeltaTime);
        }

        private void LateUpdate()
        {
            if (visual != null)
            {
                visual.sortingOrder = Mathf.RoundToInt(-transform.position.y * SortingOrderFactor);
            }
        }

        /// <summary>Coloca a Kip al instante (parada total).</summary>
        public void PlaceAt(Vector2 position)
        {
            transform.position = position;
            _body.position = position;
            _body.linearVelocity = Vector2.zero;
        }
    }
}
