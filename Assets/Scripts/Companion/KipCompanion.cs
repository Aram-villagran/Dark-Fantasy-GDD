using System;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Player;
using DarkFantasyGD.Raid;
using UnityEngine;

namespace DarkFantasyGD.Companion
{
    /// <summary>
    /// Kip: acompaña a March sin pelear. Lo sigue por detrás, recoge chatarra, se esconde en los combates,
    /// reacciona a rematar o perdonar y, si March cae, lo arrastra de vuelta al refugio.
    /// Nunca hace daño: no implementa IDamageable ni ataca. Rigidbody2D kinematic y sin collider sólido
    /// (como mucho un trigger pequeño con ScrapCollector, opcional: la recogida también se hace por distancia).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [DisallowMultipleComponent]
    public sealed class KipCompanion : MonoBehaviour
    {
        private const float SortingOrderFactor = 100f;
        private const float ArriveEpsilon = 0.1f;
        private const float MovingSpeedSqr = 0.25f;
        /// <summary>Si March se aleja más de trigger x este factor del objetivo, Kip abandona el señalamiento.</summary>
        private const float PointAbortFactor = 1.5f;

        [SerializeField] private KipData data;
        [SerializeField] private PlayerController march;
        [SerializeField] private SpriteRenderer visual;
        [Tooltip("Amenazas de combate (cualquier MonoBehaviour que implemente ICombatThreat).")]
        [SerializeField] private MonoBehaviour[] threatSources = new MonoBehaviour[0];
        [SerializeField] private ScrapPickup[] scavengeTargets = new ScrapPickup[0];
        [Tooltip("Objetivos que Kip señala: chatarra, salida y enemigo con peso. Se ignoran los inactivos u ocultos.")]
        [SerializeField] private Transform[] pointTargets = new Transform[0];

        private Rigidbody2D _body;
        private ICombatThreat[] _threats = new ICombatThreat[0];
        private KipState _state = KipState.Follow;
        private Vector2 _trailDir = Vector2.down;
        private float _lastThreatTime = float.NegativeInfinity;
        private Vector2 _lastThreatDir = Vector2.up;
        private Color _baseColor = Color.white;
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _visualBaseLocalPosition;

        private float _reactEnd;
        private float _reactDuration;
        private float _reactShake;
        private Color _reactTint;
        private Vector2 _reactTarget;

        private Vector2 _dragDir;
        private bool _dragging;

        private ScrapPickup[] _pointScraps = new ScrapPickup[0];
        private ICombatThreat[] _pointThreats = new ICombatThreat[0];
        private float[] _pointReadyTime = new float[0];
        private int _pointIndex = -1;
        private bool _pointArrived;
        private float _pointHoldEnd;
        private Vector2 _pointDir = Vector2.right;

        public KipState State => _state;
        public bool IsHidden { get; private set; }
        public bool IsDraggingMarch => _dragging;

        /// <summary>(estado anterior, estado nuevo).</summary>
        public event Action<KipState, KipState> StateChanged;

        /// <summary>Kip ha reaccionado a una decisión de March.</summary>
        public event Action<MercyDecision, EnemyWeight> Reacted;

        /// <summary>Kip ha llegado a su sitio y señala el objetivo indicado.</summary>
        public event Action<Transform> PointedAt;

        public bool IsPointing => _state == KipState.Point;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.gravityScale = 0f;
            // Un kinematic dormido ignora MovePosition: Kip debe estar siempre despierto.
            _body.sleepMode = RigidbodySleepMode2D.NeverSleep;

            if (data == null || march == null)
            {
                Debug.LogError("[KipCompanion] Faltan referencias (data, march).", this);
                enabled = false;
                return;
            }

            if (visual == null)
            {
                visual = GetComponentInChildren<SpriteRenderer>();
            }

            if (visual != null)
            {
                _baseColor = visual.color;
                _baseScale = visual.transform.localScale;
                _visualBaseLocalPosition = visual.transform.localPosition;
            }

            int pointCount = pointTargets != null ? pointTargets.Length : 0;
            _pointScraps = new ScrapPickup[pointCount];
            _pointThreats = new ICombatThreat[pointCount];
            _pointReadyTime = new float[pointCount];
            for (int i = 0; i < pointCount; i++)
            {
                if (pointTargets[i] != null)
                {
                    _pointScraps[i] = pointTargets[i].GetComponent<ScrapPickup>();
                    _pointThreats[i] = pointTargets[i].GetComponent<ICombatThreat>();
                }
            }

            _threats = new ICombatThreat[threatSources != null ? threatSources.Length : 0];
            for (int i = 0; i < _threats.Length; i++)
            {
                if (threatSources[i] is ICombatThreat threat)
                {
                    _threats[i] = threat;
                }
                else
                {
                    Debug.LogError($"[KipCompanion] threatSources[{i}] no implementa ICombatThreat.", this);
                }
            }
        }

        private void OnEnable()
        {
            if (march != null)
            {
                march.MercyDecisionMade += HandleMercyDecision;
            }
        }

        private void OnDisable()
        {
            if (march != null)
            {
                march.MercyDecisionMade -= HandleMercyDecision;
            }
        }

        /// <summary>Coloca a Kip al instante (llegada al campamento).</summary>
        public void PlaceAt(Vector2 position)
        {
            transform.position = position;
            _body.position = position;
        }

        /// <summary>Inicia el rescate: va hasta March y luego lo arrastra en la dirección indicada.</summary>
        public void BeginRescue(Vector2 dragDirection)
        {
            _dragDir = dragDirection.sqrMagnitude > 0.0001f ? dragDirection.normalized : Vector2.left;
            _dragging = false;
            SetState(KipState.Rescue);
        }

        /// <summary>Termina el rescate: suelta a March y vuelve a seguir.</summary>
        public void EndRescue()
        {
            if (_dragging)
            {
                march.SetCarried(false);
            }

            _dragging = false;
            SetState(KipState.Follow);
        }

        private void HandleMercyDecision(MercyDecision decision, EnemyWeight weight, int delta)
        {
            if (_state == KipState.Rescue)
            {
                return;
            }

            // PLACEHOLDER VISUAL: la reacción final de Kip a rematar/perdonar está PENDIENTE en el GDD.
            float mult = weight == EnemyWeight.Weighty ? data.WeightyMultiplier : 1f;
            Vector2 start = _body.position;
            Vector2 marchPos = march.transform.position;
            Vector2 away = start - marchPos;
            float distance = away.magnitude;
            away = distance > 0.01f ? away / distance : Vector2.down;

            if (decision == MercyDecision.Execute)
            {
                _reactDuration = data.ExecuteDuration * mult;
                _reactTint = data.ExecuteTint;
                _reactShake = data.ExecuteShake * mult;
                _reactTarget = start + away * (data.ExecuteRecoil * mult);
            }
            else
            {
                _reactDuration = data.SpareDuration * mult;
                _reactTint = data.SpareTint;
                _reactShake = 0f;
                float approach = Mathf.Min(data.SpareApproach * mult, Mathf.Max(0f, distance - data.SpareMinDistance));
                _reactTarget = start - away * approach;
            }

            _reactEnd = Time.time + _reactDuration;
            SetState(KipState.React);
            Reacted?.Invoke(decision, weight);
        }

        private void FixedUpdate()
        {
            if (_state == KipState.Rescue)
            {
                StepRescue();
                return;
            }

            UpdateTrailDirection();

            if (_state == KipState.React)
            {
                if (Time.time >= _reactEnd)
                {
                    SetState(KipState.Follow);
                }
                else
                {
                    MoveToward(_reactTarget, data.ReactSpeed);
                    return;
                }
            }

            Vector2 marchPos = march.transform.position;
            bool threat = TryGetThreat(marchPos, out Vector2 threatPos);
            if (threat)
            {
                _lastThreatTime = Time.time;
                Vector2 awayFromThreat = marchPos - threatPos;
                _lastThreatDir = awayFromThreat.sqrMagnitude > 0.0001f ? awayFromThreat.normalized : _trailDir;
            }

            if (Vector2.Distance(_body.position, marchPos) > data.TeleportDistance)
            {
                PlaceAt(marchPos + _trailDir * data.FollowDistance);
            }

            bool hideActive = threat || Time.time - _lastThreatTime < data.HideReturnDelay;
            if (hideActive)
            {
                SetState(KipState.Hide);
                MoveToward(marchPos + _lastThreatDir * data.HideDistance, data.HideSpeed);
                return;
            }

            // Señalar va por encima de recoger chatarra: Kip primero avisa de la chatarra cercana y luego la recoge
            // (el cooldown por objetivo evita que se quede señalando en bucle). Rescue/React/Hide ya han ganado antes.
            if (!march.IsDead && StepPoint(marchPos))
            {
                return;
            }

            ScrapPickup target = march.IsDead ? null : FindScavengeTarget(marchPos);
            if (target != null)
            {
                SetState(KipState.Scavenge);
                MoveToward(target.Position, data.MoveSpeed);
                if (Vector2.Distance(_body.position, target.Position) <= data.ScavengePickupDistance)
                {
                    target.TryCollect();
                }

                return;
            }

            SetState(KipState.Follow);
            StepFollow(marchPos);
        }

        private void StepFollow(Vector2 marchPos)
        {
            float distance = Vector2.Distance(_body.position, marchPos);
            if (distance <= data.FollowDistance + data.FollowTolerance)
            {
                return;
            }

            float speed = distance > data.CatchUpDistance ? data.CatchUpSpeed : data.MoveSpeed;
            MoveToward(marchPos + _trailDir * data.FollowDistance, speed);
        }

        private void StepRescue()
        {
            Vector2 marchPos = march.transform.position;

            if (!_dragging)
            {
                Vector2 grabPoint = marchPos + _dragDir * data.DragHoldDistance;
                MoveToward(grabPoint, data.CatchUpSpeed);
                if (Vector2.Distance(_body.position, grabPoint) <= ArriveEpsilon)
                {
                    _dragging = true;
                    march.SetCarried(true);
                }

                return;
            }

            Vector2 next = _body.position + _dragDir * (data.DragSpeed * Time.fixedDeltaTime);
            _body.MovePosition(next);
            march.MoveCarried(next - _dragDir * data.DragHoldDistance);
        }

        private void MoveToward(Vector2 target, float speed)
        {
            _body.MovePosition(Vector2.MoveTowards(_body.position, target, speed * Time.fixedDeltaTime));
        }

        private void UpdateTrailDirection()
        {
            Vector2 velocity = march.Body != null ? march.Body.linearVelocity : Vector2.zero;
            if (velocity.sqrMagnitude > MovingSpeedSqr)
            {
                _trailDir = -velocity.normalized;
            }
        }

        private bool TryGetThreat(Vector2 marchPos, out Vector2 position)
        {
            position = default;
            float best = data.CombatAwarenessRadius * data.CombatAwarenessRadius;
            bool found = false;

            for (int i = 0; i < _threats.Length; i++)
            {
                // El segundo chequeo cubre fuentes destruidas (Unity null).
                if (_threats[i] == null || threatSources[i] == null || !_threats[i].IsEngaged)
                {
                    continue;
                }

                float sqr = (_threats[i].Position - marchPos).sqrMagnitude;
                if (sqr <= best)
                {
                    best = sqr;
                    position = _threats[i].Position;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>
        /// Gestiona el señalamiento. Devuelve true si Kip está señalando (ya ha movido o frenado al cuerpo este paso).
        /// Elige un objetivo si no hay uno en curso y March está lo bastante cerca de uno disponible y sin cooldown.
        /// </summary>
        private bool StepPoint(Vector2 marchPos)
        {
            if (_state != KipState.Point || _pointIndex < 0)
            {
                _pointIndex = FindPointTarget(marchPos);
                if (_pointIndex < 0)
                {
                    return false;
                }

                _pointReadyTime[_pointIndex] = Time.time + data.PointCooldown;
                _pointArrived = false;
                SetState(KipState.Point);
            }

            Transform targetTransform = pointTargets[_pointIndex];
            if (!IsPointTargetAvailable(_pointIndex)
                || Vector2.Distance(targetTransform.position, marchPos) > data.PointTriggerDistance * PointAbortFactor)
            {
                _pointIndex = -1;
                SetState(KipState.Follow);
                return false;
            }

            Vector2 targetPos = targetTransform.position;
            Vector2 toTarget = targetPos - _body.position;
            _pointDir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.right;

            if (!_pointArrived)
            {
                Vector2 stand = ComputeStandPoint(_pointIndex, marchPos, targetPos);
                MoveToward(stand, data.PointSpeed);
                if (Vector2.Distance(_body.position, stand) <= ArriveEpsilon)
                {
                    _pointArrived = true;
                    _pointHoldEnd = Time.time + data.PointHoldTime;
                    PointedAt?.Invoke(targetTransform);
                }

                return true;
            }

            if (Time.time >= _pointHoldEnd)
            {
                _pointIndex = -1;
                SetState(KipState.Follow);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Punto donde Kip se planta. Objetivo normal: a pointStandDistance, por el lado en que está Kip.
        /// Objetivo peligroso (ICombatThreat): sobre el segmento March-objetivo, a no más de hideDistance de March
        /// y sin acercarse al objetivo por debajo de pointDangerDistance.
        /// </summary>
        private Vector2 ComputeStandPoint(int index, Vector2 marchPos, Vector2 targetPos)
        {
            if (_pointThreats[index] != null)
            {
                Vector2 toTarget = targetPos - marchPos;
                float distance = toTarget.magnitude;
                if (distance < 0.01f)
                {
                    return marchPos;
                }

                float advance = Mathf.Min(data.HideDistance, Mathf.Max(0f, distance - data.PointDangerDistance));
                return marchPos + toTarget / distance * advance;
            }

            Vector2 fromTarget = _body.position - targetPos;
            float kipDistance = fromTarget.magnitude;
            Vector2 side = kipDistance > 0.01f ? fromTarget / kipDistance : Vector2.down;
            return targetPos + side * data.PointStandDistance;
        }

        private int FindPointTarget(Vector2 marchPos)
        {
            if (pointTargets == null)
            {
                return -1;
            }

            int best = -1;
            float bestSqr = data.PointTriggerDistance * data.PointTriggerDistance;
            for (int i = 0; i < pointTargets.Length; i++)
            {
                if (!IsPointTargetAvailable(i) || Time.time < _pointReadyTime[i])
                {
                    continue;
                }

                float sqr = ((Vector2)pointTargets[i].position - marchPos).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>Un objetivo está disponible si existe, está activo y, si es chatarra, no se ha recogido.</summary>
        private bool IsPointTargetAvailable(int index)
        {
            Transform t = pointTargets[index];
            if (t == null || !t.gameObject.activeInHierarchy)
            {
                return false;
            }

            return _pointScraps[index] == null || _pointScraps[index].IsAvailable;
        }

        private ScrapPickup FindScavengeTarget(Vector2 marchPos)
        {
            if (scavengeTargets == null)
            {
                return null;
            }

            ScrapPickup best = null;
            float bestSqr = data.ScavengeRadius * data.ScavengeRadius;
            for (int i = 0; i < scavengeTargets.Length; i++)
            {
                ScrapPickup pickup = scavengeTargets[i];
                if (pickup == null || !pickup.IsAvailable)
                {
                    continue;
                }

                float sqr = (pickup.Position - marchPos).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = pickup;
                }
            }

            return best;
        }

        private void SetState(KipState next)
        {
            if (_state == next)
            {
                return;
            }

            KipState previous = _state;
            _state = next;
            if (next != KipState.Point)
            {
                _pointIndex = -1;
            }

            IsHidden = next == KipState.Hide;
            StateChanged?.Invoke(previous, next);
        }

        private void Update()
        {
            if (visual == null)
            {
                return;
            }

            Color targetColor = _baseColor;
            Vector3 targetScale = _baseScale;
            Vector3 shake = Vector3.zero;

            if (_state == KipState.React)
            {
                targetColor = _reactTint;
                if (_reactShake > 0f)
                {
                    float remaining = _reactDuration > 0f ? Mathf.Clamp01((_reactEnd - Time.time) / _reactDuration) : 0f;
                    shake = (Vector3)(UnityEngine.Random.insideUnitCircle * (_reactShake * remaining));
                }
            }
            else if (IsHidden)
            {
                targetColor = _baseColor * data.HideTint;
                targetScale = _baseScale * data.HideScale;
            }
            else if (_state == KipState.Point && _pointArrived)
            {
                // PLACEHOLDER VISUAL del gesto: tinte, saltito e inclinación hacia el objetivo.
                targetColor = data.PointTint;
                float bob = Mathf.Abs(Mathf.Sin(Time.time * data.PointBobFrequency));
                shake = (Vector3)(_pointDir * data.PointLean) + Vector3.up * (bob * data.PointBobHeight);
            }

            float t = 1f - Mathf.Exp(-data.VisualLerpSpeed * Time.deltaTime);
            visual.color = Color.Lerp(visual.color, targetColor, t);
            visual.transform.localScale = Vector3.Lerp(visual.transform.localScale, targetScale, t);
            // El temblor solo se aplica si el visual es un hijo; si es la propia raíz, escribir su posición pisaría el movimiento.
            if (visual.transform != transform)
            {
                visual.transform.localPosition = _visualBaseLocalPosition + shake;
            }
        }

        private void LateUpdate()
        {
            if (visual != null)
            {
                visual.sortingOrder = Mathf.RoundToInt(-transform.position.y * SortingOrderFactor);
            }
        }
    }
}
