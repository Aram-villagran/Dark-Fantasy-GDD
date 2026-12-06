using System;
using DarkFantasyGD.Combat;
using UnityEngine;

namespace DarkFantasyGD.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputReader))]
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour, IDamageable, IVerdictHost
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
        private Vector2 _knockbackVelocity;
        private float _knockbackEndTime = float.NegativeInfinity;
        private float _parryBlockedUntil = float.NegativeInfinity;
        private bool _verdictActive;
        private TrainingAttacker _verdictTarget;
        private float _verdictStart;
        private float _originalTimeScale = 1f;
        private float _originalFixedDeltaTime = 0.02f;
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

        /// <summary>Multiplicador de daño del ataque en curso (el del estilo moral; ya no hay contraataque).</summary>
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
        public PlayerSpareState SpareState { get; private set; }
        public PlayerVerdictState VerdictState { get; private set; }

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

        /// <summary>True mientras el Veredicto está abierto (cámara lenta; solo se puede rematar o perdonar).</summary>
        public bool IsInVerdict => _verdictActive;

        /// <summary>Enemigo sobre el que se decide durante el Veredicto (null fuera de él).</summary>
        public TrainingAttacker VerdictTarget => _verdictTarget;

        /// <summary>True en los primeros instantes del Veredicto, cuando Q y R se descartan.</summary>
        public bool IsVerdictInputLocked =>
            _verdictActive && mercyData != null && Time.unscaledTime - _verdictStart < mercyData.VerdictInputLock;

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

        /// <summary>Se dispara al abrirse el Veredicto sobre un enemigo consciente.</summary>
        public event Action<TrainingAttacker> VerdictStarted;

        /// <summary>Se dispara al cerrarse el Veredicto, con cómo terminó (decisión, agotado o interrumpido).</summary>
        public event Action<TrainingAttacker, VerdictOutcome> VerdictEnded;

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
            SpareState = new PlayerSpareState(this);
            VerdictState = new PlayerVerdictState(this);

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
                inputReader.OnRadiancePressed += HandleRadiancePressed;
                inputReader.OnRadianceReleased += HandleRadianceReleased;
                inputReader.OnParryPressed += HandleParryPressed;
                inputReader.OnVerdictExecutePressed += HandleVerdictExecutePressed;
                inputReader.OnVerdictSparePressed += HandleVerdictSparePressed;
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
                inputReader.OnRadiancePressed -= HandleRadiancePressed;
                inputReader.OnRadianceReleased -= HandleRadianceReleased;
                inputReader.OnParryPressed -= HandleParryPressed;
                inputReader.OnVerdictExecutePressed -= HandleVerdictExecutePressed;
                inputReader.OnVerdictSparePressed -= HandleVerdictSparePressed;
            }

            // La cámara lenta nunca debe quedarse aplicada si March se desactiva o se destruye.
            EndVerdict(VerdictOutcome.Interrupted, false);
            _radianceCharging = false;
        }

        private void OnDestroy()
        {
            // Sin avisar: en la destrucción los suscriptores pueden haberse destruido ya.
            EndVerdict(VerdictOutcome.Interrupted, false, false);
        }

        private void Update()
        {
            if (!_stateMachine.CurrentState.LocksFacing)
            {
                UpdateFacingDirection();
            }

            _stateMachine.HandleUpdate();
            UpdateVerdict();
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
                    // El éxito no consume el cooldown del parry. El Veredicto lo abre después el enemigo (IVerdictHost).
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

            // Un golpe de otro enemigo durante el Veredicto lo interrumpe sin decisión.
            EndVerdict(VerdictOutcome.Interrupted, false);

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

            EndVerdict(VerdictOutcome.Interrupted, false);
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

        /// <summary>
        /// Como <see cref="EnterDowned"/>, pero March despierta asustado de una pesadilla (tras el rescate de Kip):
        /// sobresalto, respiración agitada y pausa. El movimiento no lo levanta hasta que acaba la secuencia
        /// (<see cref="NightmareWakeSettings.TotalDuration"/>); la duración total nunca baja de esa secuencia.
        /// </summary>
        public void EnterNightmareWake(float duration, NightmareWakeSettings settings)
        {
            if (_stateMachine == null || IsDead)
            {
                return;
            }

            EndVerdict(VerdictOutcome.Interrupted, false);
            _radianceCharging = false;
            float total = settings.TotalDuration;
            DownedState.Configure(Mathf.Max(duration, total), total);
            DownedState.ConfigureNightmare(settings);
            _stateMachine.ChangeState(DownedState);
        }

        /// <summary>Expresión actual de March (Neutral salvo durante el despertar asustado).</summary>
        public MarchExpression CurrentExpression { get; private set; }

        /// <summary>
        /// PUNTO DE ENGANCHE de la expresión de March: se emite al cambiar (Frightened al despertar de la pesadilla,
        /// Worried al levantarse, Neutral al recuperar el control). Cuando exista el arte, el sprite de cada
        /// expresión se conecta aquí; mientras tanto no hay efecto visual.
        /// </summary>
        public event Action<MarchExpression> ExpressionRequested;

        internal void RequestExpression(MarchExpression expression)
        {
            if (_neutralRoutine != null)
            {
                StopCoroutine(_neutralRoutine);
                _neutralRoutine = null;
            }

            CurrentExpression = expression;
            ExpressionRequested?.Invoke(expression);
        }

        /// <summary>Vuelve a Neutral tras <paramref name="delay"/> segundos si nadie pidió otra expresión antes.</summary>
        internal void RequestNeutralAfter(float delay)
        {
            if (_neutralRoutine != null)
            {
                StopCoroutine(_neutralRoutine);
                _neutralRoutine = null;
            }

            if (delay <= 0f || !isActiveAndEnabled)
            {
                RequestExpression(MarchExpression.Neutral);
                return;
            }

            _neutralRoutine = StartCoroutine(NeutralAfterRoutine(delay));
        }

        private System.Collections.IEnumerator NeutralAfterRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            _neutralRoutine = null;
            RequestExpression(MarchExpression.Neutral);
        }

        private Coroutine _neutralRoutine;
        private Vector3 _downedBaseScale = Vector3.one;

        internal void SetDownedVisual(bool downed)
        {
            if (spriteRenderer != null)
            {
                // Solo gira el visual: el Rigidbody2D mantiene FreezeRotation.
                if (downed)
                {
                    _downedBaseScale = spriteRenderer.transform.localScale;
                }
                else
                {
                    spriteRenderer.transform.localScale = _downedBaseScale;
                }

                spriteRenderer.transform.localRotation = downed ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity;
            }
        }

        /// <summary>Pose del visual tendido durante el despertar asustado: giro en Z y escala relativa a la base.</summary>
        internal void SetDownedPose(float angleZ, float scaleMultiplier)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, angleZ);
                spriteRenderer.transform.localScale = _downedBaseScale * scaleMultiplier;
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
            EndVerdict(VerdictOutcome.Interrupted, false);
            ChangeState(DeadState);
        }

        /// <summary>
        /// Intenta iniciar un parry. Solo desde Idle/Move, respetando el cooldown y la guardia baja
        /// que deja perdonar a un enemigo (spareGuardDelay).
        /// </summary>
        public bool TryStartParry()
        {
            if (_stateMachine == null || ParryState == null || !IsLocomotionState(_stateMachine.CurrentState))
            {
                return false;
            }

            if (Time.time < _parryBlockedUntil || Time.time - _lastParryTime < parryData.ParryCooldown)
            {
                return false;
            }

            _lastParryTime = Time.time;
            _stateMachine.ChangeState(ParryState);
            return true;
        }

        /// <summary>
        /// Intenta iniciar un ataque. Solo desde Idle/Move y respetando siempre el cooldown (no hay contraataque).
        /// </summary>
        public bool TryStartAttack()
        {
            if (_stateMachine == null || AttackState == null || !IsLocomotionState(_stateMachine.CurrentState))
            {
                return false;
            }

            if (Time.time - _lastAttackTime < attackData.AttackCooldown)
            {
                return false;
            }

            _lastAttackTime = Time.time;
            CurrentAttackDamageMultiplier = Style.DamageMultiplier;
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

            // No se puede hacer dash mientras se parría, se está expuesto o se decide el Veredicto.
            if (_stateMachine.CurrentState == ParryState || _stateMachine.CurrentState == ExposedState
                || _stateMachine.CurrentState == VerdictState)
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

        private void HandleParryPressed()
        {
            TryStartParry();
        }

        private void HandleVerdictExecutePressed()
        {
            TryExecute();
        }

        private void HandleVerdictSparePressed()
        {
            TrySpare();
        }

        // ---- Veredicto ----

        /// <summary>
        /// Abre el Veredicto sobre un enemigo consciente que acaba de quedar vulnerable tras un parry perfecto:
        /// cámara lenta, March quieto y la decisión (Q rematar, R perdonar) abierta durante verdictDuration segundos
        /// de tiempo sin escalar. Mientras dura, el aturdimiento del enemigo no expira. Devuelve false si no se pudo abrir.
        /// </summary>
        public bool BeginVerdict(TrainingAttacker attacker)
        {
            if (mercyData == null || _stateMachine == null || attacker == null || _verdictActive
                || IsDead || IsDowned || !attacker.IsVulnerable)
            {
                return false;
            }

            _verdictActive = true;
            _verdictTarget = attacker;
            _verdictStart = Time.unscaledTime;
            _radianceCharging = false;

            // Los valores originales se guardan una sola vez y se restauran al cerrar.
            _originalTimeScale = Time.timeScale;
            _originalFixedDeltaTime = Time.fixedDeltaTime;
            Time.timeScale = mercyData.VerdictTimeScale;
            Time.fixedDeltaTime = _originalFixedDeltaTime * mercyData.VerdictTimeScale;

            attacker.StunHeld = true;
            SetFacingDirection((Vector2)attacker.transform.position - (Vector2)transform.position);
            ChangeState(VerdictState);
            VerdictStarted?.Invoke(attacker);
            return true;
        }

        /// <summary>Cierra el Veredicto por tiempo o por interrupción. La duración se mide con tiempo sin escalar.</summary>
        private void UpdateVerdict()
        {
            if (!_verdictActive)
            {
                return;
            }

            // Cualquier cambio de estado ajeno (caer, quedar tendido, ser golpeado) corta la decisión.
            if (_stateMachine.CurrentState != VerdictState)
            {
                EndVerdict(VerdictOutcome.Interrupted, false);
                return;
            }

            // Objetivo muerto, desaparecido o que ya no es vulnerable.
            if (_verdictTarget == null || !_verdictTarget.isActiveAndEnabled || !_verdictTarget.IsVulnerable)
            {
                EndVerdict(VerdictOutcome.Interrupted, true);
                return;
            }

            if (mercyData == null || Time.unscaledTime - _verdictStart >= mercyData.VerdictDuration)
            {
                EndVerdict(VerdictOutcome.Lapsed, true);
            }
        }

        /// <summary>
        /// Cierra el Veredicto: restaura la escala de tiempo, suelta el aturdimiento del enemigo (si no hubo decisión
        /// se recupera) y avisa. No hace nada si no hay Veredicto abierto.
        /// </summary>
        private void EndVerdict(VerdictOutcome outcome, bool returnToLocomotion, bool notify = true)
        {
            if (!_verdictActive)
            {
                return;
            }

            TrainingAttacker target = _verdictTarget;
            _verdictActive = false;
            _verdictTarget = null;

            Time.timeScale = _originalTimeScale;
            Time.fixedDeltaTime = _originalFixedDeltaTime;

            if (target != null)
            {
                target.StunHeld = false;
                if (outcome == VerdictOutcome.Lapsed || outcome == VerdictOutcome.Interrupted)
                {
                    target.RecoverFromStun();
                }
            }

            if (returnToLocomotion && _stateMachine != null && _stateMachine.CurrentState == VerdictState && !IsDead)
            {
                ReturnToLocomotion();
            }

            if (notify)
            {
                VerdictEnded?.Invoke(target, outcome);
            }
        }

        /// <summary>True si hay un Veredicto abierto, ya pasó el bloqueo inicial de entrada y el objetivo sigue vulnerable.</summary>
        private bool CanDecideVerdict()
        {
            return _verdictActive
                && mercyData != null
                && _stateMachine != null
                && _stateMachine.CurrentState == VerdictState
                && !IsVerdictInputLocked
                && _verdictTarget != null
                && _verdictTarget.IsVulnerable;
        }

        /// <summary>
        /// Remata al enemigo del Veredicto. Solo funciona dentro de la ventana y pasado el bloqueo de entrada.
        /// Da ventaja inmediata (control sin retardo), chatarra y vida.
        /// </summary>
        public bool TryExecute()
        {
            if (!CanDecideVerdict())
            {
                return false;
            }

            TrainingAttacker target = _verdictTarget;
            if (!target.TryExecute(transform))
            {
                return false;
            }

            SetFacingDirection((Vector2)target.transform.position - (Vector2)transform.position);
            EndVerdict(VerdictOutcome.Executed, false);
            ReturnToLocomotion();
            ReportMercy(MercyDecision.Execute, target.Weight);
            GrantExecuteRewards();
            return true;
        }

        /// <summary>
        /// Perdona al enemigo del Veredicto, empujándolo. Solo funciona dentro de la ventana y pasado el bloqueo de
        /// entrada. No da botín ni vida y deja la guardia baja: no hay parry hasta pasado spareGuardDelay.
        /// </summary>
        public bool TrySpare()
        {
            if (!CanDecideVerdict())
            {
                return false;
            }

            TrainingAttacker target = _verdictTarget;
            Vector2 direction = (Vector2)target.transform.position - (Vector2)transform.position;
            if (!target.TrySpare(direction))
            {
                return false;
            }

            SetFacingDirection(direction);
            EndVerdict(VerdictOutcome.Spared, false);
            _parryBlockedUntil = Time.time + mercyData.SpareGuardDelay;
            ChangeState(SpareState);
            ReportMercy(MercyDecision.Spare, target.Weight);
            return true;
        }

        /// <summary>Recompensa del remate: vida (con tope) y chatarra a la bolsa de la incursión si hay sesión.</summary>
        private void GrantExecuteRewards()
        {
            if (health != null && mercyData.ExecuteHealAmount > 0f)
            {
                health.Heal(mercyData.ExecuteHealAmount);
            }

            DarkFantasyGD.Core.RunSession session = morality != null ? morality.Session : null;
            if (session != null && mercyData.ExecuteScrapAmount > 0)
            {
                session.AddRaidScrap(mercyData.ExecuteScrapTypeId, mercyData.ExecuteScrapAmount);
            }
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
