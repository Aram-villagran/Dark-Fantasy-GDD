using System;
using DarkFantasyGD.Combat;
using UnityEngine;

namespace DarkFantasyGD.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputReader))]
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour, IDamageable
    {
        private const float SortingOrderFactor = 100f;
        private const float InputThresholdSqr = 0.01f;

        [Header("Datos")]
        [SerializeField] private PlayerMovementData movementData = null;
        [SerializeField] private PlayerAttackData attackData = null;
        [SerializeField] private PlayerParryData parryData = null;

        [Header("Referencias")]
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Rigidbody2D _body;
        private PlayerStateMachine _stateMachine;
        private float _lastDashTime = float.NegativeInfinity;
        private float _lastAttackTime = float.NegativeInfinity;
        private float _lastParryTime = float.NegativeInfinity;
        private float _counterWindowEnd = float.NegativeInfinity;

        public PlayerMovementData MovementData => movementData;
        public PlayerAttackData AttackData => attackData;
        public PlayerParryData ParryData => parryData;
        public PlayerInputReader Input => inputReader;
        public Rigidbody2D Body => _body;
        public Vector2 MoveInput => inputReader != null ? inputReader.MoveInput : Vector2.zero;
        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public bool IsInvulnerable { get; private set; }

        /// <summary>Multiplicador de daño del ataque en curso (>1 si es un contraataque).</summary>
        public float CurrentAttackDamageMultiplier { get; private set; } = 1f;

        public PlayerIdleState IdleState { get; private set; }
        public PlayerMoveState MoveState { get; private set; }
        public PlayerDashState DashState { get; private set; }
        public PlayerAttackState AttackState { get; private set; }
        public PlayerParryState ParryState { get; private set; }
        public PlayerExposedState ExposedState { get; private set; }

        /// <summary>Estado actual de la máquina de estados (solo lectura, para feedback y checks).</summary>
        public PlayerState CurrentState => _stateMachine?.CurrentState;

        /// <summary>True mientras la ventana de desvío del parry está activa.</summary>
        public bool IsParryWindowActive =>
            ParryState != null
            && _stateMachine != null
            && _stateMachine.CurrentState == ParryState
            && ParryState.TimeSinceStart <= parryData.ParryWindow;

        /// <summary>True en la postura de parry una vez cerrada la ventana de desvío.</summary>
        public bool IsParryRecovery =>
            ParryState != null
            && _stateMachine != null
            && _stateMachine.CurrentState == ParryState
            && !IsParryWindowActive;

        /// <summary>True mientras se puede lanzar un contraataque tras un parry exitoso.</summary>
        public bool IsCounterWindowOpen => Time.time <= _counterWindowEnd;

        /// <summary>True mientras Varen está expuesto por un parry fallido.</summary>
        public bool IsExposed =>
            ExposedState != null && _stateMachine != null && _stateMachine.CurrentState == ExposedState;

        /// <summary>Se dispara al resolver un ataque con el número de golpes conectados.</summary>
        public event Action<int> AttackHitResolved;

        /// <summary>Se dispara al recibir un golpe con su resultado (Hit o Parried).</summary>
        public event Action<HitInfo, HitResult> HitReceived;

        /// <summary>Se dispara al resolver un golpe estando en parry.</summary>
        public event Action<ParryOutcome> ParryResolved;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();

            if (inputReader == null)
            {
                inputReader = GetComponent<PlayerInputReader>();
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (movementData == null)
            {
                Debug.LogError("[PlayerController] Falta asignar PlayerMovementData.", this);
                enabled = false;
                return;
            }

            _stateMachine = new PlayerStateMachine(this);
            IdleState = new PlayerIdleState(this);
            MoveState = new PlayerMoveState(this);
            DashState = new PlayerDashState(this);

            if (attackData != null)
            {
                AttackState = new PlayerAttackState(this);
            }
            else
            {
                Debug.LogError("[PlayerController] Falta asignar PlayerAttackData; el ataque queda desactivado.", this);
            }

            if (parryData != null)
            {
                ParryState = new PlayerParryState(this);
                ExposedState = new PlayerExposedState(this);
            }
            else
            {
                Debug.LogError("[PlayerController] Falta asignar PlayerParryData; el parry queda desactivado.", this);
            }

            _stateMachine.Initialize(IdleState);
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnDashPressed += HandleDashPressed;
                inputReader.OnAttackPressed += HandleAttackPressed;
                inputReader.OnParryPressed += HandleParryPressed;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnDashPressed -= HandleDashPressed;
                inputReader.OnAttackPressed -= HandleAttackPressed;
                inputReader.OnParryPressed -= HandleParryPressed;
            }
        }

        private void Update()
        {
            if (!_stateMachine.CurrentState.LocksFacing)
            {
                UpdateFacingDirection();
            }

            _stateMachine.HandleUpdate();
        }

        private void FixedUpdate()
        {
            _stateMachine.HandleFixedUpdate();
        }

        private void LateUpdate()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * SortingOrderFactor);
        }

        public void ChangeState(PlayerState nextState)
        {
            _stateMachine.ChangeState(nextState);
        }

        /// <summary>Vuelve a Move o Idle según el input actual.</summary>
        public void ReturnToLocomotion()
        {
            ChangeState(MoveInput.sqrMagnitude > InputThresholdSqr ? (PlayerState)MoveState : IdleState);
        }

        public void MoveTowards(Vector2 targetVelocity, float rate)
        {
            _body.linearVelocity = Vector2.MoveTowards(
                _body.linearVelocity,
                targetVelocity,
                rate * Time.fixedDeltaTime);
        }

        public void Decelerate()
        {
            MoveTowards(Vector2.zero, movementData.Deceleration);
        }

        public void SetVelocity(Vector2 velocity)
        {
            _body.linearVelocity = velocity;
        }

        /// <summary>
        /// Fija la dirección de mirada (ignora vectores casi nulos). Útil para orientar al jugador sin input.
        /// </summary>
        public void SetFacingDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude > InputThresholdSqr)
            {
                FacingDirection = direction.normalized;
            }
        }

        /// <summary>
        /// Recibe un golpe. Sin vida ni daño real: solo resuelve el parry y emite eventos.
        /// </summary>
        public HitResult ReceiveHit(in HitInfo hit)
        {
            if (_stateMachine == null || IsInvulnerable)
            {
                return HitResult.Ignored;
            }

            if (ParryState != null && _stateMachine.CurrentState == ParryState)
            {
                ParryOutcome outcome = ParryResolver.Resolve(
                    true,
                    ParryState.TimeSinceStart,
                    parryData.ParryWindow,
                    FacingDirection,
                    hit.Direction,
                    parryData.FrontalHalfAngle);

                if (outcome == ParryOutcome.Deflected)
                {
                    _counterWindowEnd = Time.time + parryData.CounterWindowDuration;
                    // El éxito no consume el cooldown del parry.
                    _lastParryTime = float.NegativeInfinity;
                    ReturnToLocomotion();
                    ParryResolved?.Invoke(outcome);
                    HitReceived?.Invoke(hit, HitResult.Parried);
                    return HitResult.Parried;
                }

                ChangeState(ExposedState);
                ParryResolved?.Invoke(outcome);
                HitReceived?.Invoke(hit, HitResult.Hit);
                return HitResult.Hit;
            }

            HitReceived?.Invoke(hit, HitResult.Hit);
            return HitResult.Hit;
        }

        /// <summary>Intenta iniciar un parry. Solo desde Idle/Move y respetando el cooldown.</summary>
        public bool TryStartParry()
        {
            if (_stateMachine == null || ParryState == null || !IsLocomotionState(_stateMachine.CurrentState))
            {
                return false;
            }

            if (Time.time - _lastParryTime < parryData.ParryCooldown)
            {
                return false;
            }

            _lastParryTime = Time.time;
            _stateMachine.ChangeState(ParryState);
            return true;
        }

        /// <summary>
        /// Intenta iniciar un ataque. Con la ventana de contraataque abierta ignora el cooldown,
        /// consume la ventana y multiplica el daño.
        /// </summary>
        public bool TryStartAttack()
        {
            if (_stateMachine == null || AttackState == null || !IsLocomotionState(_stateMachine.CurrentState))
            {
                return false;
            }

            bool counter = ParryState != null && IsCounterWindowOpen;

            if (!counter && Time.time - _lastAttackTime < attackData.AttackCooldown)
            {
                return false;
            }

            _lastAttackTime = Time.time;

            if (counter)
            {
                _counterWindowEnd = float.NegativeInfinity;
                CurrentAttackDamageMultiplier = parryData.CounterDamageMultiplier;
            }
            else
            {
                CurrentAttackDamageMultiplier = 1f;
            }

            _stateMachine.ChangeState(AttackState);
            return true;
        }

        internal void SetInvulnerable(bool value)
        {
            IsInvulnerable = value;
        }

        internal void ReportAttackHits(int connected)
        {
            AttackHitResolved?.Invoke(connected);
        }

        private bool IsLocomotionState(PlayerState state)
        {
            return state == IdleState || state == MoveState;
        }

        private void UpdateFacingDirection()
        {
            SetFacingDirection(MoveInput);
        }

        private void HandleDashPressed()
        {
            if (_stateMachine == null || _stateMachine.CurrentState == DashState)
            {
                return;
            }

            // No se puede hacer dash mientras se parría o se está expuesto.
            if (_stateMachine.CurrentState == ParryState || _stateMachine.CurrentState == ExposedState)
            {
                return;
            }

            if (Time.time - _lastDashTime < movementData.DashCooldown)
            {
                return;
            }

            _lastDashTime = Time.time;
            _stateMachine.ChangeState(DashState);
        }

        private void HandleAttackPressed()
        {
            TryStartAttack();
        }

        private void HandleParryPressed()
        {
            TryStartParry();
        }

        private void OnDrawGizmosSelected()
        {
            if (attackData == null)
            {
                return;
            }

            Vector2 center = PlayerAttackHitbox.GetCenter(transform.position, FacingDirection, attackData.HitboxOffset);
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(center, attackData.HitboxSize);
        }
    }
}
