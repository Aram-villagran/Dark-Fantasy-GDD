using System;
using UnityEngine;

namespace DarkFantasyGD.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputReader))]
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        private const float SortingOrderFactor = 100f;
        private const float InputThresholdSqr = 0.01f;

        [Header("Datos")]
        [SerializeField] private PlayerMovementData movementData = null;
        [SerializeField] private PlayerAttackData attackData = null;

        [Header("Referencias")]
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Rigidbody2D _body;
        private PlayerStateMachine _stateMachine;
        private float _lastDashTime = float.NegativeInfinity;
        private float _lastAttackTime = float.NegativeInfinity;

        public PlayerMovementData MovementData => movementData;
        public PlayerAttackData AttackData => attackData;
        public PlayerInputReader Input => inputReader;
        public Rigidbody2D Body => _body;
        public Vector2 MoveInput => inputReader != null ? inputReader.MoveInput : Vector2.zero;
        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public bool IsInvulnerable { get; private set; }

        public PlayerIdleState IdleState { get; private set; }
        public PlayerMoveState MoveState { get; private set; }
        public PlayerDashState DashState { get; private set; }
        public PlayerAttackState AttackState { get; private set; }

        /// <summary>Se dispara al resolver un ataque con el número de golpes conectados.</summary>
        public event Action<int> AttackHitResolved;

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

            _stateMachine.Initialize(IdleState);
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnDashPressed += HandleDashPressed;
                inputReader.OnAttackPressed += HandleAttackPressed;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnDashPressed -= HandleDashPressed;
                inputReader.OnAttackPressed -= HandleAttackPressed;
            }
        }

        private void Update()
        {
            if (_stateMachine.CurrentState != DashState && _stateMachine.CurrentState != AttackState)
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

        public void SetFacingDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude > InputThresholdSqr)
            {
                FacingDirection = direction.normalized;
            }
        }

        internal void SetInvulnerable(bool value)
        {
            IsInvulnerable = value;
        }

        internal void ReportAttackHits(int connected)
        {
            AttackHitResolved?.Invoke(connected);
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

            if (Time.time - _lastDashTime < movementData.DashCooldown)
            {
                return;
            }

            _lastDashTime = Time.time;
            _stateMachine.ChangeState(DashState);
        }

        private void HandleAttackPressed()
        {
            if (_stateMachine == null || AttackState == null)
            {
                return;
            }

            PlayerState current = _stateMachine.CurrentState;
            if (current != IdleState && current != MoveState)
            {
                return;
            }

            if (Time.time - _lastAttackTime < attackData.AttackCooldown)
            {
                return;
            }

            _lastAttackTime = Time.time;
            _stateMachine.ChangeState(AttackState);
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
