using System;
using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>
    /// Enemigo de prueba cenital: idle, se acerca al objetivo, telegrafía (aviso visual con cono bloqueado
    /// en cualquier ángulo), golpea y se recupera. Sin IA compleja.
    /// Recibe el ataque del jugador (vida, knockback, flash y contadores) sin interrumpirse; al morir
    /// pasa a la fase Dead.
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
    [DisallowMultipleComponent]
    public sealed class TrainingAttacker : MonoBehaviour, IDamageable, IMercyTarget, ICombatThreat
    {
        public enum Phase
        {
            Idle,
            Approach,
            Telegraph,
            Recover,
            Stunned,
            Dead,
            Spared
        }

        private const float SortingOrderFactor = 100f;
        private const float StopDistanceFactor = 0.9f;
        private const int ArcSegments = 16;

        [Header("Datos")]
        [SerializeField] private TrainingAttackerData data;

        [Header("Referencias")]
        [SerializeField] private Transform target;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private LineRenderer telegraphOutline;
        [SerializeField] private LineRenderer telegraphProgress;
        [SerializeField] private Health health;

        // El rojo carmesí queda reservado al aviso letal (telegrafiado y barra de progreso) y al remate.
        // Los campos de color se renombraron para que las escenas guardadas con los rojos antiguos tomen estos valores.
        [Header("Feedback placeholder")]
        [Tooltip("Tinte del enemigo mientras telegrafía un golpe: aviso letal (rojo carmesí).")]
        [SerializeField] private Color lethalTelegraphColor = new Color(0.86f, 0.08f, 0.24f);
        [SerializeField] private Color stunColor = new Color(0.3f, 0.45f, 1f);
        [Tooltip("Destello al recibir un golpe del jugador (blanco hueso; no es rojo).")]
        [SerializeField] private Color hitFlashTint = new Color(0.93f, 0.9f, 0.8f);
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.12f;
        [SerializeField] private Color outlineColor = new Color(1f, 0.7f, 0.15f);
        [Tooltip("Barra de progreso del aviso letal (rojo carmesí).")]
        [SerializeField] private Color lethalProgressColor = new Color(0.86f, 0.08f, 0.24f);
        [Tooltip("Destello del enemigo al ser rematado (rojo carmesí).")]
        [SerializeField] private Color executeFlashColor = new Color(0.86f, 0.08f, 0.24f);
        [SerializeField, Min(0f)] private float executeFlashDuration = 0.25f;
        [SerializeField] private Color strikeFlashColor = new Color(1f, 0.9f, 0.9f);
        [SerializeField, Min(0f)] private float strikeFlashDuration = 0.1f;
        [SerializeField] private Color deadColor = new Color(0.25f, 0.25f, 0.25f, 0.5f);

        [SerializeField] private Color sparedColor = new Color(0.55f, 0.55f, 0.58f, 1f);

        private Vector3 _startPosition;
        private Color _baseColor = Color.white;
        private Phase _phase = Phase.Idle;
        private float _phaseTimer;
        private float _telegraphDuration = 1f;
        private bool _vulnerabilityAnnounced;
        private float _hitFlashTimer;
        private float _strikeFlashTimer;
        private float _executeFlashTimer;
        private Vector2 _lockedDirection = Vector2.right;
        private Vector2 _knockbackVelocity;
        private float _knockbackEndTime = float.NegativeInfinity;
        private readonly Vector3[] _arcBuffer = new Vector3[ArcSegments + 1];
        private readonly Vector3[] _outlineBuffer = new Vector3[ArcSegments + 3];

        /// <summary>Veces que el jugador ha golpeado a este enemigo.</summary>
        public int HitCount { get; private set; }

        /// <summary>Veces que el parry del jugador ha desviado su golpe.</summary>
        public int ParriedCount { get; private set; }

        /// <summary>Daño acumulado recibido del jugador (solo para verificar multiplicadores).</summary>
        public float DamageTaken { get; private set; }

        /// <summary>Con false se queda siempre en Idle (los checks dependen de ello).</summary>
        public bool AutoAttack { get; set; } = true;

        public Phase CurrentPhase => _phase;

        public Health Health => health;

        /// <summary>True si el enemigo ha muerto (fase Dead).</summary>
        public bool IsDead => _phase == Phase.Dead;

        /// <summary>Enganchado en combate: Approach, Telegraph, Recover o Stunned (no Idle, Dead ni Spared).</summary>
        public bool IsEngaged =>
            _phase == Phase.Approach || _phase == Phase.Telegraph || _phase == Phase.Recover || _phase == Phase.Stunned;

        /// <summary>Posición actual del enemigo (ICombatThreat).</summary>
        public Vector2 Position => transform.position;

        /// <summary>Dirección bloqueada del último aviso/golpe (enemigo hacia objetivo).</summary>
        public Vector2 LockedDirection => _lockedDirection;

        public TrainingAttackerData Data => data;

        /// <summary>Segundos que faltan para el golpe; 0 fuera de Telegraph.</summary>
        public float TelegraphRemaining => _phase == Phase.Telegraph ? Mathf.Max(0f, _phaseTimer) : 0f;

        /// <summary>True si algún indicador visual del aviso/golpe está activo.</summary>
        public bool IndicatorsActive =>
            (telegraphOutline != null && telegraphOutline.enabled)
            && (telegraphProgress != null && telegraphProgress.enabled);

        /// <summary>Resultado de cada golpe lanzado contra el objetivo.</summary>
        public event Action<HitResult> StrikeResolved;

        /// <summary>Se dispara al cambiar de fase.</summary>
        public event Action<Phase> PhaseChanged;

        /// <summary>Se dispara al quedar aturdido por un parry (entra en la fase vulnerable).</summary>
        public event Action<TrainingAttacker> VulnerabilityStarted;

        /// <summary>Se dispara al salir de Stunned por cualquier motivo (recuperación, remate, perdón o muerte).</summary>
        public event Action<TrainingAttacker> VulnerabilityEnded;

        /// <summary>Se dispara al resolverse un remate o un perdón.</summary>
        public event Action<MercyDecision> MercyResolved;

        // ---- Hooks aditivos del jefe del Acto III (Act3MalenBoss); sus valores por defecto no cambian nada ----

        /// <summary>
        /// Si es true, el enemigo no es vulnerable: IsVulnerable es false, TryExecute/TrySpare devuelven false y al
        /// aturdirse por parry NO se emite VulnerabilityStarted ni se abre el Veredicto (el aturdimiento sí ocurre).
        /// </summary>
        public bool MercyLocked { get; set; }

        /// <summary>
        /// Si es true, el aturdimiento no expira por tiempo mientras dure (lo fija el Veredicto de March). Se desactiva
        /// solo al salir de Stunned.
        /// </summary>
        public bool StunHeld { get; set; }

        /// <summary>Si es true, ReceiveHit no aplica daño, emite HitGuarded y devuelve Ignored (sin efectos colaterales para el atacante).</summary>
        public bool Guarding { get; set; }

        /// <summary>Multiplicador de la duración del aviso (telegraph) de los próximos ataques. 1 = datos sin tocar.</summary>
        public float TelegraphMultiplier { get; set; } = 1f;

        /// <summary>Si tiene valor, sustituye la velocidad que el enemigo pondría en FixedUpdate (salvo muerte y knockback).</summary>
        public Vector2? MovementOverride { get; set; }

        /// <summary>Se emite en cada golpe del jugador que va a ser procesado, antes de comprobar Guarding (permite decidir un bloqueo).</summary>
        public event Action HitIncoming;

        /// <summary>Se emite cuando un golpe del jugador es bloqueado por Guarding.</summary>
        public event Action HitGuarded;

        /// <summary>Cambia el color base del sprite (tinte persistente, p. ej. fase final del jefe).</summary>
        public void SetBaseColor(Color color)
        {
            _baseColor = color;
        }

        /// <summary>
        /// Inicia un aviso de golpe inmediatamente hacia el objetivo (encadenar combos). Válido desde Idle, Approach
        /// o Recover; devuelve false si está en Telegraph, Stunned, Dead o Spared, o si no hay objetivo.
        /// </summary>
        public bool TryBeginTelegraphNow()
        {
            if (target == null || data == null)
            {
                return false;
            }

            if (_phase != Phase.Idle && _phase != Phase.Approach && _phase != Phase.Recover)
            {
                return false;
            }

            BeginTelegraph();
            return true;
        }

        // ---- IMercyTarget ----

        /// <summary>True si el enemigo es consciente (puede suplicar, ser rematado o perdonado); las bestias solo se aturden.</summary>
        public bool IsConscious => data != null && data.Conscious;

        public bool IsVulnerable =>
            !MercyLocked && IsConscious && _phase == Phase.Stunned && (health == null || !health.IsDead);

        public EnemyWeight Weight => data != null ? data.Weight : EnemyWeight.Common;

        public Transform Transform => transform;

        public bool TryExecute(Transform source)
        {
            if (!IsVulnerable || health == null)
            {
                return false;
            }

            // El destello carmesí se mantiene sobre el color de muerte unos instantes.
            _executeFlashTimer = executeFlashDuration;

            // Health.Died lanza HandleDied de forma síncrona y pasa a Dead.
            health.Kill();
            MercyResolved?.Invoke(MercyDecision.Execute);
            return true;
        }

        public bool TrySpare(Vector2 pushDirection)
        {
            if (!IsVulnerable)
            {
                return false;
            }

            Vector2 direction = pushDirection.sqrMagnitude > 0.0001f ? pushDirection.normalized : _lockedDirection * -1f;
            _knockbackVelocity = direction * data.SpareKnockbackSpeed;
            _knockbackEndTime = Time.time + data.SpareKnockbackDuration;
            _strikeFlashTimer = 0f;
            HideIndicators();
            SetPhase(Phase.Spared, 0f);
            MercyResolved?.Invoke(MercyDecision.Spare);
            return true;
        }

        /// <summary>
        /// Si es true y el enemigo es con peso, el daño común nunca baja su vida de 1: la única forma de
        /// matarlo es rematar (TryExecute), porque la decisión de rematar o perdonar es obligatoria.
        /// Lo activa la narrativa (Act1RaidDirector); por defecto es false y no cambia el resto de escenas.
        /// </summary>
        public bool ProtectFromUnresolvedDeath { get; set; }

        /// <summary>
        /// Restaura el enemigo para reusarlo en la escena de prueba: vida llena, posición inicial,
        /// fase Idle, color y colliders. Solo para pruebas y MoralityDebugPanel; la narrativa usa
        /// <see cref="ReviveAfterUnresolvedDeath"/>.
        /// </summary>
        public void ResetForTest()
        {
            RestoreAfterDeath();

            transform.position = _startPosition;
            if (body != null)
            {
                body.position = _startPosition;
            }

            SetPhase(Phase.Idle, 0f);
        }

        /// <summary>
        /// Uso narrativo: un enemigo con peso no puede morir por daño común, porque la decisión de rematar
        /// o perdonar es obligatoria. Si aun así llega a la fase Dead sin decisión, se reincorpora donde cayó
        /// (sin teletransporte) con la vida llena y directamente vulnerable (suplicando), para que el
        /// jugador pueda decidir. No hace nada si no está muerto.
        /// </summary>
        public void ReviveAfterUnresolvedDeath()
        {
            if (_phase != Phase.Dead)
            {
                return;
            }

            RestoreAfterDeath();
            SetPhase(Phase.Stunned, data.StunOnParry);
            NotifyVerdictHost();
        }

        /// <summary>
        /// Sale del aturdimiento ahora: el enemigo se recupera y vuelve a su fase normal (emite VulnerabilityEnded).
        /// Lo usa el Veredicto cuando se agota sin decisión. No hace nada fuera de Stunned.
        /// </summary>
        public void RecoverFromStun()
        {
            if (_phase != Phase.Stunned)
            {
                return;
            }

            SetPhase(PhaseAfterRecovery(), 0f);
        }

        /// <summary>Avisa a la víctima de su último golpe (March) de que este enemigo quedó vulnerable, para abrir el Veredicto.</summary>
        private void NotifyVerdictHost()
        {
            if (!IsVulnerable || target == null)
            {
                return;
            }

            IVerdictHost host = target.GetComponentInParent<IVerdictHost>();
            if (host != null)
            {
                host.BeginVerdict(this);
            }
        }

        private Phase PhaseAfterRecovery()
        {
            return AutoAttack && TargetDistance() <= data.DetectRange ? Phase.Approach : Phase.Idle;
        }

        /// <summary>Restaura vida, colliders, color, velocidad y temporizadores (lógica común de reinicio y revivir).</summary>
        private void RestoreAfterDeath()
        {
            _knockbackEndTime = float.NegativeInfinity;
            _hitFlashTimer = 0f;
            _strikeFlashTimer = 0f;
            _executeFlashTimer = 0f;

            foreach (Collider2D collider in GetComponents<Collider2D>())
            {
                collider.enabled = true;
            }

            if (health != null)
            {
                health.ResetHealth();
            }

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }

            HideIndicators();

            if (spriteRenderer != null)
            {
                spriteRenderer.color = _baseColor;
            }
        }

        /// <summary>Cambia los datos del enemigo (p. ej. común a con peso) en pruebas. No toca el HealthData.</summary>
        public void SetDataForTest(TrainingAttackerData newData)
        {
            if (newData != null)
            {
                data = newData;
            }
        }

        private void Awake()
        {
            _startPosition = transform.position;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            if (spriteRenderer != null)
            {
                _baseColor = spriteRenderer.color;
            }

            if (data == null)
            {
                Debug.LogError("[TrainingAttacker] Falta asignar TrainingAttackerData.", this);
                enabled = false;
                return;
            }

            if (health == null)
            {
                health = GetComponent<Health>();
            }

            HideIndicators();
        }

        private void OnEnable()
        {
            if (health != null)
            {
                health.Died += HandleDied;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Died -= HandleDied;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_hitFlashTimer > 0f) _hitFlashTimer -= dt;
            if (_strikeFlashTimer > 0f) _strikeFlashTimer -= dt;
            if (_executeFlashTimer > 0f) _executeFlashTimer -= dt;

            switch (_phase)
            {
                case Phase.Idle:
                    if (AutoAttack && TargetDistance() <= data.DetectRange)
                    {
                        SetPhase(Phase.Approach, 0f);
                    }

                    break;

                case Phase.Approach:
                    UpdateApproach();
                    break;

                case Phase.Telegraph:
                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f)
                    {
                        Strike();
                    }

                    break;

                case Phase.Recover:
                case Phase.Stunned:
                    if (_phase == Phase.Stunned && StunHeld)
                    {
                        // Veredicto en curso: el aturdimiento no expira solo.
                        break;
                    }

                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f)
                    {
                        SetPhase(PhaseAfterRecovery(), 0f);
                    }

                    break;

                case Phase.Dead:
                    break;
            }

            UpdateIndicators();
            ApplyColor();
        }

        private void FixedUpdate()
        {
            if (body == null)
            {
                return;
            }

            if (_phase == Phase.Dead)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            // El knockback tiene prioridad sobre el movimiento, pero no cambia la fase.
            if (Time.time < _knockbackEndTime)
            {
                body.linearVelocity = _knockbackVelocity;
                return;
            }

            if (MovementOverride.HasValue)
            {
                body.linearVelocity = MovementOverride.Value;
                return;
            }

            if (_phase == Phase.Approach && target != null)
            {
                Vector2 toTarget = (Vector2)target.position - body.position;
                float stopDistance = data.AttackRange * StopDistanceFactor;

                if (toTarget.magnitude > stopDistance)
                {
                    body.linearVelocity = toTarget.normalized * data.MoveSpeed;
                    return;
                }
            }

            body.linearVelocity = Vector2.zero;
        }

        private void LateUpdate()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * SortingOrderFactor);
            }
        }

        /// <summary>
        /// Golpe inmediato hacia el objetivo actual, sin aviso. SOLO para checks automáticos:
        /// la IA nunca lo usa (todo ataque real se telegrafía).
        /// </summary>
        public void StrikeNow()
        {
            if (_phase == Phase.Dead || _phase == Phase.Spared)
            {
                return;
            }

            if (target != null)
            {
                Vector2 toTarget = (Vector2)target.position - (Vector2)transform.position;
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    _lockedDirection = toTarget.normalized;
                }
            }

            Strike();
        }

        public HitResult ReceiveHit(in HitInfo hit)
        {
            if (_phase == Phase.Dead || _phase == Phase.Spared || (health != null && (health.IsDead || health.IsInvulnerable)))
            {
                return HitResult.Ignored;
            }

            HitIncoming?.Invoke();
            if (Guarding)
            {
                HitGuarded?.Invoke();
                return HitResult.Ignored;
            }

            HitCount++;
            DamageTaken += hit.Damage;
            _hitFlashTimer = hitFlashDuration;

            HealthData healthData = health != null ? health.Data : null;
            if (healthData != null && hit.Direction.sqrMagnitude > 0.0001f)
            {
                _knockbackVelocity = hit.Direction.normalized * healthData.KnockbackSpeed;
                _knockbackEndTime = Time.time + healthData.KnockbackDuration;
            }

            // Si la vida llega a 0, Health.Died lanza HandleDied de forma síncrona.
            if (health != null)
            {
                float damage = hit.Damage;
                if (ProtectFromUnresolvedDeath && Weight == EnemyWeight.Weighty)
                {
                    // Deja siempre al menos 1 de vida: solo un remate puede matarlo.
                    damage = Mathf.Min(damage, health.Current - 1f);
                }

                health.TryTakeDamage(damage);
            }

            return HitResult.Hit;
        }

        private void HandleDied()
        {
            _knockbackEndTime = float.NegativeInfinity;
            _strikeFlashTimer = 0f;
            HideIndicators();

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }

            // Sin colliders no bloquea el paso ni recibe más golpes.
            foreach (Collider2D collider in GetComponents<Collider2D>())
            {
                collider.enabled = false;
            }

            SetPhase(Phase.Dead, 0f);
        }

        private float TargetDistance()
        {
            return target != null
                ? ((Vector2)target.position - (Vector2)transform.position).magnitude
                : float.PositiveInfinity;
        }

        private void UpdateApproach()
        {
            if (!AutoAttack || target == null)
            {
                SetPhase(Phase.Idle, 0f);
                return;
            }

            float distance = TargetDistance();
            if (distance > data.DetectRange)
            {
                SetPhase(Phase.Idle, 0f);
            }
            else if (distance <= data.AttackRange)
            {
                BeginTelegraph();
            }
        }

        /// <summary>Bloquea la dirección hacia el objetivo en cualquier ángulo (360 grados) y empieza el aviso.</summary>
        private void BeginTelegraph()
        {
            Vector2 toTarget = (Vector2)target.position - (Vector2)transform.position;
            _lockedDirection = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : _lockedDirection;
            _telegraphDuration = data.TelegraphDuration * TelegraphMultiplier;
            SetPhase(Phase.Telegraph, _telegraphDuration);
        }

        private void Strike()
        {
            HitResult result = HitResult.Ignored;
            IDamageable damageable = null;
            Vector2 origin = transform.position;

            if (target != null
                && EnemyAttackArea.Contains(
                    origin, _lockedDirection, data.StrikeRange, data.AttackHalfAngle, target.position))
            {
                damageable = target.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    Vector2 direction = ((Vector2)target.position - origin).normalized;
                    HitInfo hit = new HitInfo(transform, data.Damage, direction);
                    result = damageable.ReceiveHit(in hit);
                }
            }

            _strikeFlashTimer = strikeFlashDuration;
            StrikeResolved?.Invoke(result);

            if (result == HitResult.Parried)
            {
                ParriedCount++;
                SetPhase(Phase.Stunned, data.StunOnParry);

                // Un consciente vulnerable abre el Veredicto en la víctima del parry; una bestia solo queda aturdida.
                if (IsVulnerable && damageable is IVerdictHost host)
                {
                    host.BeginVerdict(this);
                }
            }
            else
            {
                SetPhase(Phase.Recover, data.AttackCooldown);
            }
        }

        private void SetPhase(Phase phase, float timer)
        {
            Phase previous = _phase;
            _phase = phase;
            _phaseTimer = timer;
            PhaseChanged?.Invoke(phase);

            if (phase == Phase.Stunned && previous != Phase.Stunned)
            {
                // Con MercyLocked, o en una bestia, el aturdimiento ocurre pero no se anuncia la vulnerabilidad.
                _vulnerabilityAnnounced = !MercyLocked && IsConscious;
                if (_vulnerabilityAnnounced)
                {
                    VulnerabilityStarted?.Invoke(this);
                }
            }
            else if (previous == Phase.Stunned && phase != Phase.Stunned)
            {
                StunHeld = false;
                if (_vulnerabilityAnnounced)
                {
                    _vulnerabilityAnnounced = false;
                    VulnerabilityEnded?.Invoke(this);
                }
            }
        }

        // ---- Indicadores visuales ----

        private void HideIndicators()
        {
            if (telegraphOutline != null) telegraphOutline.enabled = false;
            if (telegraphProgress != null) telegraphProgress.enabled = false;
        }

        private void UpdateIndicators()
        {
            if (telegraphOutline == null || telegraphProgress == null)
            {
                return;
            }

            Vector3 origin = transform.position;

            if (_phase == Phase.Telegraph)
            {
                float t = 1f - Mathf.Clamp01(_phaseTimer / _telegraphDuration);
                DrawOutline(origin, outlineColor);
                DrawProgress(origin, t * data.StrikeRange, lethalProgressColor);
            }
            else if (_strikeFlashTimer > 0f)
            {
                // Destello del golpe: cono completo en color de impacto.
                DrawOutline(origin, strikeFlashColor);
                DrawProgress(origin, data.StrikeRange, lethalProgressColor);
            }
            else
            {
                HideIndicators();
            }
        }

        private void DrawOutline(Vector3 origin, Color color)
        {
            FillArc(_outlineBuffer, 1, origin, data.StrikeRange);
            _outlineBuffer[0] = origin;
            _outlineBuffer[ArcSegments + 2] = origin;

            telegraphOutline.enabled = true;
            telegraphOutline.startColor = color;
            telegraphOutline.endColor = color;
            telegraphOutline.positionCount = _outlineBuffer.Length;
            telegraphOutline.SetPositions(_outlineBuffer);
        }

        private void DrawProgress(Vector3 origin, float radius, Color color)
        {
            FillArc(_arcBuffer, 0, origin, radius);

            telegraphProgress.enabled = true;
            telegraphProgress.startColor = color;
            telegraphProgress.endColor = color;
            telegraphProgress.positionCount = _arcBuffer.Length;
            telegraphProgress.SetPositions(_arcBuffer);
        }

        /// <summary>Rellena ArcSegments+1 puntos de un arco centrado en la dirección bloqueada.</summary>
        private void FillArc(Vector3[] buffer, int startIndex, Vector3 origin, float radius)
        {
            float centerAngle = Mathf.Atan2(_lockedDirection.y, _lockedDirection.x) * Mathf.Rad2Deg;
            float half = data.AttackHalfAngle;

            for (int i = 0; i <= ArcSegments; i++)
            {
                float angle = (centerAngle - half + 2f * half * i / ArcSegments) * Mathf.Deg2Rad;
                buffer[startIndex + i] = origin + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            }
        }

        private void ApplyColor()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            if (_phase == Phase.Dead)
            {
                spriteRenderer.color = _executeFlashTimer > 0f ? executeFlashColor : deadColor;
            }
            else if (_phase == Phase.Spared)
            {
                spriteRenderer.color = sparedColor;
            }
            else if (_hitFlashTimer > 0f)
            {
                spriteRenderer.color = hitFlashTint;
            }
            else if (_phase == Phase.Telegraph)
            {
                spriteRenderer.color = lethalTelegraphColor;
            }
            else if (_phase == Phase.Stunned)
            {
                spriteRenderer.color = stunColor;
            }
            else
            {
                spriteRenderer.color = _baseColor;
            }
        }
    }
}
