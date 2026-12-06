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
        private const int MercyBufferSize = 16;

        [Header("Datos")]
        [SerializeField] private PlayerMovementData movementData = null;
        [SerializeField] private PlayerAttackData attackData = null;
        [SerializeField] private PlayerParryData parryData = null;
        [Tooltip("Opcional: sin estos datos no hay remate ni perdón.")]
        [SerializeField] private PlayerMercyData mercyData = null;
        [Tooltip("Opcional: sin estos datos no hay Resplandor ni embestida del dash.")]
        [SerializeField] private PlayerRadianceData radianceData = null;

        [Header("Referencias")]
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Health health;
        [Tooltip("Opcional: sin moralidad, remate y perdón ocurren pero no mueven la moral.")]
        [SerializeField] private DarkFantasyGD.Morality.PlayerMorality morality;

        private Rigidbody2D _body;
        private PlayerStateMachine _stateMachine;
        private float _lastDashTime = float.NegativeInfinity;
        private float _lastAttackTime = float.NegativeInfinity;
        private float _lastParryTime = float.NegativeInfinity;
        private float _counterWindowEnd = float.NegativeInfinity;
        private Vector2 _knockbackVelocity;
        private float _knockbackEndTime = float.NegativeInfinity;
        private bool _executeHoldArmed;
        private float _executeHoldStart;
        private readonly Collider2D[] _mercyBuffer = new Collider2D[MercyBufferSize];
        private ContactFilter2D _mercyFilter;
        private bool _dashInvulnerable;
        private float _extraInvulnerableUntil = float.NegativeInfinity;
        private float _lastRadianceTime = float.NegativeInfinity;
        private bool _radianceCharging;
        private float _radianceChargeStart;
        private readonly Collider2D[] _probeBuffer = new Collider2D[MercyBufferSize];
        private readonly System.Collections.Generic.List<IDamageable> _radianceTargets =
            new System.Collections.Generic.List<IDamageable>(MercyBufferSize);
        private readonly System.Collections.Generic.List<Vector2> _radiancePoints =
            new System.Collections.Generic.List<Vector2>(MercyBufferSize);

        public PlayerMovementData MovementData => movementData;
        public PlayerAttackData AttackData => attackData;
        public PlayerParryData ParryData => parryData;
        public PlayerMercyData MercyData => mercyData;
        public PlayerRadianceData RadianceData => radianceData;

        /// <summary>Perfil de estilo del nivel moral actual; neutral si no hay moralidad.</summary>
        public DarkFantasyGD.Morality.MoralStyleProfile Style =>
            morality != null ? morality.CurrentProfile : DarkFantasyGD.Morality.MoralStyleProfile.Neutral;
        public PlayerInputReader Input => inputReader;
        public Rigidbody2D Body => _body;

        /// <summary>Multiplicador externo de la velocidad de movimiento (1 = sin cambio). Solo afecta al caminar.</summary>
        public float ExternalSpeedMultiplier { get; set; } = 1f;
        public Vector2 MoveInput => inputReader != null ? inputReader.MoveInput : Vector2.zero;
        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        /// <summary>True durante el dash o mientras dure la invulnerabilidad extra por estilo moral.</summary>
        public bool IsInvulnerable => _dashInvulnerable || Time.time < _extraInvulnerableUntil;

        /// <summary>Multiplicador de daño del ataque en curso (>1 si es un contraataque).</summary>
        public float CurrentAttackDamageMultiplier { get; private set; } = 1f;

        public PlayerIdleState IdleState { get; private set; }
        public PlayerMoveState MoveState { get; private set; }
        public PlayerDashState DashState { get; private set; }
        public PlayerAttackState AttackState { get; private set; }
        public PlayerParryState ParryState { get; private set; }
        public PlayerExposedState ExposedState { get; private set; }
        public PlayerHurtState HurtState { get; private set; }
        public PlayerDeadState DeadState { get; private set; }
        public PlayerDownedState DownedState { get; private set; }
        public PlayerExecuteState ExecuteState { get; private set; }
        public PlayerSpareState SpareState { get; private set; }

        public Health Health => health;

        /// <summary>True una vez muerto March (estado Dead activo).</summary>
        public bool IsDead =>
            DeadState != null && _stateMachine != null && _stateMachine.CurrentState == DeadState;

        /// <summary>True mientras March está tendido (llegada al refugio).</summary>
        public bool IsDowned =>
            DownedState != null && _stateMachine != null && _stateMachine.CurrentState == DownedState;

        /// <summary>True mientras un agente externo (Kip) arrastra el cuerpo de March.</summary>
        public bool IsCarried { get; private set; }

        /// <summary>Se dispara cuando March se levanta del estado tendido (por tiempo o por input).</summary>
        public event Action RecoveredFromDowned;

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

        /// <summary>True mientras March está expuesto por un parry fallido.</summary>
        public bool IsExposed =>
            ExposedState != null && _stateMachine != null && _stateMachine.CurrentState == ExposedState;

        /// <summary>Se dispara al resolver un ataque con el número de golpes conectados.</summary>
        public event Action<int> AttackHitResolved;

        /// <summary>Se dispara al recibir un golpe con su resultado (Hit o Parried).</summary>
        public event Action<HitInfo, HitResult> HitReceived;

        /// <summary>Se dispara al resolver un golpe estando en parry.</summary>
        public event Action<ParryOutcome> ParryResolved;

        /// <summary>Se dispara al rematar o perdonar, con el delta de moral aplicado (0 si no hay moralidad).</summary>
        public event Action<MercyDecision, EnemyWeight, int> MercyDecisionMade;

        /// <summary>Se dispara al embestir con el dash (golpes conectados).</summary>
        public event Action<int> DashRamHit;

        /// <summary>Se dispara al usar el Resplandor: (daño por objetivo, autodaño aplicado, golpes).</summary>
        public event Action<float, float, int> RadianceUsed;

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

            if (health == null)
            {
                health = GetComponent<Health>();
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
            HurtState = new PlayerHurtState(this);
            DeadState = new PlayerDeadState(this);
            DownedState = new PlayerDownedState(this);
            ExecuteState = new PlayerExecuteState(this);
            SpareState = new PlayerSpareState(this);

            if (attackData != null)
            {
                _mercyFilter = new ContactFilter2D();
                _mercyFilter.SetLayerMask(attackData.HitMask);
                _mercyFilter.useTriggers = true;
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
            if (health != null)
            {
                health.Died += HandleDied;
            }

            if (inputReader != null)
            {
                inputReader.OnDashPressed += HandleDashPressed;
                inputReader.OnAttackPressed += HandleAttackPressed;
                inputReader.OnAttackReleased += HandleAttackReleased;
                inputReader.OnRadiancePressed += HandleRadiancePressed;
                inputReader.OnRadianceReleased += HandleRadianceReleased;
                inputReader.OnParryPressed += HandleParryPressed;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Died -= HandleDied;
            }

            if (inputReader != null)
            {
                inputReader.OnDashPressed -= HandleDashPressed;
                inputReader.OnAttackPressed -= HandleAttackPressed;
                inputReader.OnAttackReleased -= HandleAttackReleased;
                inputReader.OnRadiancePressed -= HandleRadiancePressed;
                inputReader.OnRadianceReleased -= HandleRadianceReleased;
                inputReader.OnParryPressed -= HandleParryPressed;
            }

            _executeHoldArmed = false;
            _radianceCharging = false;
        }

        private void Update()
        {
            if (!_stateMachine.CurrentState.LocksFacing)
            {
                UpdateFacingDirection();
            }

            _stateMachine.HandleUpdate();
            UpdateExecuteHold();
        }

        /// <summary>Si se mantiene ATAQUE el tiempo necesario (no escalado), intenta rematar una sola vez.</summary>
        private void UpdateExecuteHold()
        {
            if (!_executeHoldArmed)
            {
                return;
            }

            if (mercyData == null || inputReader == null || !inputReader.IsAttackHeld)
            {
                _executeHoldArmed = false;
                return;
            }

            if (Time.unscaledTime - _executeHoldStart >= mercyData.ExecuteHoldTime)
            {
                // Se desarma siempre: si el remate falla no se reintenta hasta la siguiente pulsación.
                _executeHoldArmed = false;
                TryExecute();
            }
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
        /// Recibe un golpe: dash e invulnerabilidad lo ignoran, el parry a tiempo lo desvía sin daño y
        /// cualquier otro golpe resta vida y aplica knockback.
        /// </summary>
        public HitResult ReceiveHit(in HitInfo hit)
        {
            if (_stateMachine == null || IsInvulnerable || IsDowned)
            {
                return HitResult.Ignored;
            }

            if (health != null && (health.IsDead || health.IsInvulnerable))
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

                // Parry fallido: castigo (Exposed) que también aplica el knockback.
                StartKnockback(hit.Direction);
                ChangeState(ExposedState);
                ApplyDamage(hit.Damage);
                ParryResolved?.Invoke(outcome);
                HitReceived?.Invoke(hit, HitResult.Hit);
                return HitResult.Hit;
            }

            StartKnockback(hit.Direction);
            ChangeState(HurtState);
            ApplyDamage(hit.Damage);
            HitReceived?.Invoke(hit, HitResult.Hit);
            return HitResult.Hit;
        }

        /// <summary>
        /// Aplica la velocidad de knockback si sigue activo. Devuelve true si la ha escrito
        /// (los estados lo usan en su FixedUpdate para no duplicar lógica).
        /// </summary>
        public bool ApplyKnockback()
        {
            if (Time.time >= _knockbackEndTime)
            {
                return false;
            }

            _body.linearVelocity = _knockbackVelocity;
            return true;
        }

        private void StartKnockback(Vector2 direction)
        {
            HealthData healthData = health != null ? health.Data : null;
            if (healthData == null || direction.sqrMagnitude <= 0.0001f)
            {
                _knockbackVelocity = Vector2.zero;
                _knockbackEndTime = float.NegativeInfinity;
                return;
            }

            _knockbackVelocity = direction.normalized * healthData.KnockbackSpeed;
            _knockbackEndTime = Time.time + healthData.KnockbackDuration;
        }

        private void ApplyDamage(float amount)
        {
            if (health != null)
            {
                // Si la vida llega a 0, Health.Died cambia a PlayerDeadState de forma síncrona.
                health.TryTakeDamage(amount * Style.DamageTakenMultiplier);
            }
        }

        /// <summary>
        /// Deja a March tendido: sin acciones y con el visual girado 90 grados. Sale a Idle al vencer
        /// <paramref name="duration"/> o antes si se pulsa movimiento pasados <paramref name="minBeforeInput"/> segundos.
        /// No hace nada si March está muerto.
        /// </summary>
        public void EnterDowned(float duration, float minBeforeInput = 0f)
        {
            if (_stateMachine == null || IsDead)
            {
                return;
            }

            _executeHoldArmed = false;
            _radianceCharging = false;
            DownedState.Configure(duration, minBeforeInput);
            _stateMachine.ChangeState(DownedState);
        }

        internal void CompleteDowned()
        {
            if (!IsDowned)
            {
                return;
            }

            // Al ir a Idle/Move, DownedState.Exit restaura el visual.
            ReturnToLocomotion();
            RecoveredFromDowned?.Invoke();
        }

        internal void SetDownedVisual(bool downed)
        {
            if (spriteRenderer != null)
            {
                // Solo gira el visual: el Rigidbody2D mantiene FreezeRotation.
                spriteRenderer.transform.localRotation = downed ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity;
            }
        }

        /// <summary>
        /// Arrastre desde fuera (rescate de Kip). Enfoque: mientras está arrastrado el Rigidbody2D pasa a
        /// Kinematic y quien arrastra lo mueve con <see cref="MoveCarried"/>; DeadState sigue fijando velocidad 0,
        /// lo que no afecta a un cuerpo kinematic movido por MovePosition. Al soltar vuelve a Dynamic.
        /// </summary>
        public void SetCarried(bool carried)
        {
            if (_body == null || IsCarried == carried)
            {
                return;
            }

            IsCarried = carried;
            _body.linearVelocity = Vector2.zero;
            _body.bodyType = carried ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
        }

        /// <summary>Mueve el cuerpo arrastrado a una posición (solo tiene efecto mientras IsCarried).</summary>
        public void MoveCarried(Vector2 position)
        {
            if (_body != null && IsCarried)
            {
                _body.MovePosition(position);
            }
        }

        private void HandleDied()
        {
            _knockbackEndTime = float.NegativeInfinity;
            ChangeState(DeadState);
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
                CurrentAttackDamageMultiplier = parryData.CounterDamageMultiplier * Style.DamageMultiplier;
            }
            else
            {
                CurrentAttackDamageMultiplier = Style.DamageMultiplier;
            }

            _stateMachine.ChangeState(AttackState);
            return true;
        }

        internal void SetInvulnerable(bool value)
        {
            _dashInvulnerable = value;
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
            if (_stateMachine == null || _stateMachine.CurrentState == DashState || IsDead || IsDowned)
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
            if (IsDowned)
            {
                return;
            }

            if (mercyData != null)
            {
                _executeHoldArmed = true;
                _executeHoldStart = Time.unscaledTime;
            }

            TryStartAttack();
        }

        private void HandleRadiancePressed()
        {
            if (radianceData == null || IsDowned || IsDead)
            {
                return;
            }

            if (Style.RadianceModulates)
            {
                _radianceCharging = true;
                _radianceChargeStart = Time.unscaledTime;
            }
            else
            {
                TryUseRadiance(1f);
            }
        }

        private void HandleRadianceReleased()
        {
            if (!_radianceCharging)
            {
                return;
            }

            _radianceCharging = false;
            if (radianceData == null || IsDowned || IsDead)
            {
                return;
            }

            float held = Time.unscaledTime - _radianceChargeStart;
            float charge01 = radianceData.MaxChargeTime > 0f ? Mathf.Clamp01(held / radianceData.MaxChargeTime) : 1f;
            TryUseRadiance(charge01);
        }

        /// <summary>
        /// Lanza el Resplandor: daño en área alrededor de March y autodaño según el estilo moral.
        /// Solo desde Idle o Move y respetando el cooldown.
        /// </summary>
        public bool TryUseRadiance(float charge01)
        {
            if (radianceData == null || attackData == null || _stateMachine == null || !IsLocomotionState(_stateMachine.CurrentState))
            {
                return false;
            }

            if (Time.time - _lastRadianceTime < radianceData.Cooldown)
            {
                return false;
            }

            _lastRadianceTime = Time.time;

            DarkFantasyGD.Morality.MoralStyleProfile style = Style;
            float modulation = style.RadianceModulates
                ? Mathf.Lerp(style.RadianceModulationMin, style.RadianceModulationMax, Mathf.Clamp01(charge01))
                : 1f;
            float damage = radianceData.BaseDamage * style.RadianceDamageMultiplier * modulation;

            Vector2 origin = transform.position;
            _radianceTargets.Clear();
            _radiancePoints.Clear();

            int count = Physics2D.OverlapCircle(origin, radianceData.Radius, _mercyFilter, _probeBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider2D other = _probeBuffer[i];
                _probeBuffer[i] = null;

                if (other == null || other.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable damageable = other.GetComponentInParent<IDamageable>();
                if (damageable == null || _radianceTargets.Contains(damageable))
                {
                    continue;
                }

                _radianceTargets.Add(damageable);
                _radiancePoints.Add(other.bounds.center);
            }

            int hits = 0;
            for (int i = 0; i < _radianceTargets.Count; i++)
            {
                Vector2 outward = _radiancePoints[i] - origin;
                outward = outward.sqrMagnitude > 0.0001f ? outward.normalized : FacingDirection;
                HitInfo hit = new HitInfo(transform, damage, outward);
                if (_radianceTargets[i].ReceiveHit(in hit) == HitResult.Hit)
                {
                    hits++;
                }
            }

            float selfDamage = 0f;
            if (health != null && style.RadianceSelfDamage > 0f)
            {
                selfDamage = health.ApplyDirectDamage(style.RadianceSelfDamage, 1f);
            }

            RadianceUsed?.Invoke(damage, selfDamage, hits);
            return true;
        }

        /// <summary>
        /// Sonda de la embestida del dash. Al primer contacto golpea una vez y devuelve true
        /// (el estado termina el dash). Solo actúa con DashRamDamage > 0 y datos de Resplandor.
        /// </summary>
        internal bool TryDashRam(Vector2 direction)
        {
            float ramDamage = Style.DashRamDamage;
            if (ramDamage <= 0f || radianceData == null || attackData == null)
            {
                return false;
            }

            Vector2 probe = (Vector2)transform.position + direction * radianceData.RamProbeOffset;
            int count = Physics2D.OverlapCircle(probe, radianceData.RamProbeRadius, _mercyFilter, _probeBuffer);

            IDamageable found = null;
            for (int i = 0; i < count; i++)
            {
                Collider2D other = _probeBuffer[i];
                _probeBuffer[i] = null;

                if (found != null || other == null || other.transform.IsChildOf(transform))
                {
                    continue;
                }

                found = other.GetComponentInParent<IDamageable>();
            }

            if (found == null)
            {
                return false;
            }

            HitInfo hit = new HitInfo(transform, ramDamage, direction);
            int connected = found.ReceiveHit(in hit) == HitResult.Hit ? 1 : 0;
            ReportAttackHits(connected);
            DashRamHit?.Invoke(connected);
            return true;
        }

        /// <summary>Mantiene a March invulnerable hasta ahora + segundos (independiente de SetInvulnerable).</summary>
        internal void GrantExtraInvulnerability(float seconds)
        {
            if (seconds > 0f)
            {
                _extraInvulnerableUntil = Mathf.Max(_extraInvulnerableUntil, Time.time + seconds);
            }
        }

        private void HandleAttackReleased()
        {
            _executeHoldArmed = false;
        }

        private void HandleParryPressed()
        {
            // Con un objetivo vulnerable a alcance, el botón perdona en vez de parar el golpe.
            if (mercyData != null && FindVulnerableTarget() != null && TrySpare())
            {
                return;
            }

            TryStartParry();
        }

        /// <summary>Devuelve el objetivo vulnerable más cercano dentro de mercyReach, o null.</summary>
        public IMercyTarget FindVulnerableTarget()
        {
            if (mercyData == null || attackData == null)
            {
                return null;
            }

            int count = Physics2D.OverlapCircle(transform.position, mercyData.MercyReach, _mercyFilter, _mercyBuffer);
            IMercyTarget best = null;
            float bestSqr = float.PositiveInfinity;

            for (int i = 0; i < count; i++)
            {
                Collider2D other = _mercyBuffer[i];
                _mercyBuffer[i] = null;

                if (other == null || other.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (!other.TryGetComponent(out IMercyTarget candidate))
                {
                    candidate = other.GetComponentInParent<IMercyTarget>();
                }

                if (candidate == null || !candidate.IsVulnerable)
                {
                    continue;
                }

                float sqr = ((Vector2)candidate.Transform.position - (Vector2)transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = candidate;
                }
            }

            return best;
        }

        /// <summary>Remata al objetivo vulnerable más cercano. Desde Idle, Move o Attack.</summary>
        public bool TryExecute()
        {
            if (!CanResolveMercy())
            {
                return false;
            }

            IMercyTarget target = FindVulnerableTarget();
            if (target == null || !target.TryExecute(transform))
            {
                return false;
            }

            SetFacingDirection((Vector2)target.Transform.position - (Vector2)transform.position);
            ChangeState(ExecuteState);
            ReportMercy(MercyDecision.Execute, target.Weight);
            return true;
        }

        /// <summary>Perdona al objetivo vulnerable más cercano, empujándolo. Desde Idle, Move o Attack.</summary>
        public bool TrySpare()
        {
            if (!CanResolveMercy())
            {
                return false;
            }

            IMercyTarget target = FindVulnerableTarget();
            if (target == null)
            {
                return false;
            }

            Vector2 direction = (Vector2)target.Transform.position - (Vector2)transform.position;
            if (!target.TrySpare(direction))
            {
                return false;
            }

            SetFacingDirection(direction);
            ChangeState(SpareState);
            ReportMercy(MercyDecision.Spare, target.Weight);
            return true;
        }

        private bool CanResolveMercy()
        {
            if (mercyData == null || _stateMachine == null)
            {
                return false;
            }

            PlayerState state = _stateMachine.CurrentState;
            return state == IdleState || state == MoveState || (AttackState != null && state == AttackState);
        }

        private void ReportMercy(MercyDecision decision, EnemyWeight weight)
        {
            int delta = morality != null ? morality.ApplyDecision(decision, weight) : 0;
            MercyDecisionMade?.Invoke(decision, weight, delta);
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
