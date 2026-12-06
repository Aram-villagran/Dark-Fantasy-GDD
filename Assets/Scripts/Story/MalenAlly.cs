using System;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Player;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Malen como aliada placeholder del flashback. Se mueve hacia el enemigo vivo más cercano y lo daña de
    /// forma periódica. Además hace, a la vista, el MISMO parry que el jugador: la misma duración (PlayerParryData)
    /// y el mismo feedback de color que PlayerFeedbackTint (ventana de desvío, destello del parry perfecto y postura
    /// de recuperación), para que el jugador lo reconozca. Los enemigos no la atacan: su objetivo es March.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MalenAlly : MonoBehaviour
    {
        private const float SortingOrderFactor = 100f;
        private const float MinDirectionSqr = 0.0001f;

        [SerializeField] private Act1Data data;
        [Tooltip("Mismos datos de parry que usa March (misma ventana y duración).")]
        [SerializeField] private PlayerParryData parryData;
        [Tooltip("Del jugador: de aquí salen los colores del parry, para que sea idéntico al de March.")]
        [SerializeField] private PlayerFeedbackTint parryColors;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private PaleMarks marks;
        [Tooltip("Enemigos del flashback (lista manual hasta que exista un registro de enemigos).")]
        [SerializeField] private TrainingAttacker[] enemies = new TrainingAttacker[0];

        private Color _baseColor = Color.white;
        private float _nextAttackTime;
        private float _nextParryTime;
        private float _parryStart = float.NegativeInfinity;
        private float _attackFlashEnd = float.NegativeInfinity;
        private Vector2 _facing = Vector2.right;
        private bool _deflected;
        private bool _parryRequested;
        private bool _startedThisFrame;
        private bool _deflectedThisFrame;

        /// <summary>Parries completos realizados.</summary>
        public int ParryCount { get; private set; }

        /// <summary>Golpes dados a enemigos.</summary>
        public int AttackCount { get; private set; }

        /// <summary>True durante la postura de parry (ventana y recuperación).</summary>
        public bool IsParrying => Time.time - _parryStart < parryData.TotalParryDuration;

        /// <summary>True en la ventana de desvío del parry (antes de cerrarse).</summary>
        public bool IsParryWindow => IsParrying && Time.time - _parryStart <= parryData.ParryWindow;

        /// <summary>Color aplicado al sprite en el último Update.</summary>
        public Color CurrentColor { get; private set; } = Color.white;

        public Color BaseColor => _baseColor;

        public PaleMarks Marks => marks;

        /// <summary>Se emite al iniciar el parry visible de Malen.</summary>
        public event Action ParryStarted;

        /// <summary>Se emite en el instante del desvío (destello del parry perfecto).</summary>
        public event Action ParryDeflected;

        /// <summary>Se emite en cada golpe de Malen a un enemigo.</summary>
        public event Action<TrainingAttacker> Attacked;

        private void Awake()
        {
            if (data == null || parryData == null || parryColors == null || visual == null)
            {
                Debug.LogError("[MalenAlly] Faltan referencias (data, parryData, parryColors, visual).", this);
                enabled = false;
                return;
            }

            _baseColor = visual.color;
            _nextParryTime = Time.time + data.MalenFirstParryDelay;
            _nextAttackTime = Time.time;
        }

        private void Start()
        {
            // Marcas más leves en el flashback (PROPUESTA): la intensidad se aplica aquí, no en la escena.
            if (marks != null)
            {
                marks.SetIntensity(data.MalenFlashbackMarksFactor);
            }
        }

        private void Update()
        {
            _startedThisFrame = false;
            _deflectedThisFrame = false;

            TrainingAttacker target = FindNearestAlive();

            UpdateParryTimeline(target);
            if (!IsParrying)
            {
                UpdateMovementAndAttack(target);
            }

            ApplyColor();

            // Los eventos salen después de pintar: quien los escucha ve el color real de este fotograma.
            if (_startedThisFrame)
            {
                ParryStarted?.Invoke();
            }

            if (_deflectedThisFrame)
            {
                ParryDeflected?.Invoke();
            }
        }

        private void LateUpdate()
        {
            visual.sortingOrder = Mathf.RoundToInt(-transform.position.y * SortingOrderFactor);
        }

        /// <summary>
        /// Pide un parry visible: empieza en el siguiente Update (si no está ya parando). Lo usan el ciclo
        /// automático y los checks. Mira hacia el enemigo más cercano si lo hay.
        /// </summary>
        public bool TryParryNow()
        {
            if (!isActiveAndEnabled || IsParrying || _parryRequested)
            {
                return false;
            }

            _parryRequested = true;
            return true;
        }

        private void BeginParry(TrainingAttacker target)
        {
            if (target != null)
            {
                Vector2 toTarget = (Vector2)target.transform.position - (Vector2)transform.position;
                if (toTarget.sqrMagnitude > MinDirectionSqr)
                {
                    _facing = toTarget.normalized;
                }
            }

            _parryRequested = false;
            _parryStart = Time.time;
            _deflected = false;
            _nextParryTime = Time.time + data.MalenParryInterval;
            _startedThisFrame = true;
        }

        private void UpdateParryTimeline(TrainingAttacker nearest)
        {
            if (!IsParrying)
            {
                bool automatic = Time.time >= _nextParryTime && nearest != null
                    && Vector2.Distance(nearest.transform.position, transform.position) <= data.MalenParryTriggerRange;
                if (_parryRequested || automatic)
                {
                    BeginParry(nearest);
                }

                if (!IsParrying)
                {
                    return;
                }
            }

            // El desvío ocurre dentro de la ventana, igual que un parry perfecto de March.
            float elapsed = Time.time - _parryStart;
            if (!_deflected && elapsed >= parryData.ParryWindow * data.MalenDeflectAtWindowFraction)
            {
                _deflected = true;
                ParryCount++;
                _deflectedThisFrame = true;
            }
        }

        private void UpdateMovementAndAttack(TrainingAttacker target)
        {
            if (target == null)
            {
                return;
            }

            Vector2 position = transform.position;
            Vector2 toTarget = (Vector2)target.transform.position - position;
            float distance = toTarget.magnitude;
            if (distance > MinDirectionSqr)
            {
                _facing = toTarget / distance;
            }

            if (distance > data.MalenStopDistance)
            {
                Vector2 next = Vector2.MoveTowards(position, target.transform.position, data.MalenMoveSpeed * Time.deltaTime);
                transform.position = new Vector3(next.x, next.y, transform.position.z);
                return;
            }

            if (Time.time >= _nextAttackTime)
            {
                _nextAttackTime = Time.time + data.MalenAttackInterval;
                HitInfo hit = new HitInfo(transform, data.MalenAttackDamage, _facing);
                if (target.ReceiveHit(in hit) == HitResult.Hit)
                {
                    AttackCount++;
                    _attackFlashEnd = Time.time + data.MalenAttackFlashDuration;
                    Attacked?.Invoke(target);
                }
            }
        }

        private TrainingAttacker FindNearestAlive()
        {
            TrainingAttacker best = null;
            float bestSqr = float.PositiveInfinity;
            foreach (TrainingAttacker enemy in enemies)
            {
                if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsDead
                    || enemy.CurrentPhase == TrainingAttacker.Phase.Spared)
                {
                    continue;
                }

                float sqr = ((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = enemy;
                }
            }

            return best;
        }

        private void ApplyColor()
        {
            Color color = _baseColor;
            if (IsParrying)
            {
                float elapsed = Time.time - _parryStart;
                float flashEnd = parryData.ParryWindow * data.MalenDeflectAtWindowFraction + parryColors.DeflectFlashDuration;
                if (_deflected && elapsed < flashEnd)
                {
                    color = parryColors.DeflectFlashColor;
                }
                else if (elapsed <= parryData.ParryWindow)
                {
                    color = parryColors.ParryWindowColor;
                }
                else
                {
                    color = parryColors.ParryRecoveryColor;
                }
            }
            else if (Time.time < _attackFlashEnd)
            {
                color = Color.Lerp(_baseColor, Color.white, 0.6f);
            }

            CurrentColor = color;
            visual.color = color;
        }
    }
}
