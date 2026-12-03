using System;
using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>
    /// Atacante simulado de práctica para probar el parry. No es un enemigo: sin IA, sin vida, estático.
    /// Ciclo: espera, telegrafía y golpea al objetivo si está en rango.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class TrainingAttacker : MonoBehaviour, IDamageable
    {
        private enum Phase
        {
            Waiting,
            Telegraphing,
            Stunned
        }

        [Header("Referencias")]
        [SerializeField] private Transform target;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Ataque")]
        [SerializeField, Min(0f)] private float attackInterval = 2.5f;
        [SerializeField, Min(0f)] private float telegraphDuration = 0.7f;
        [SerializeField, Min(0f)] private float strikeRange = 3.5f;
        [SerializeField, Min(0f)] private float damage = 10f;
        [SerializeField, Min(0f)] private float stunOnParry = 1f;

        [Header("Feedback placeholder")]
        [SerializeField] private Color telegraphColor = new Color(1f, 0.55f, 0.1f);
        [SerializeField] private Color stunColor = new Color(0.3f, 0.45f, 1f);
        [SerializeField] private Color hitFlashColor = Color.red;
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.12f;

        private Color _baseColor = Color.white;
        private Phase _phase = Phase.Waiting;
        private float _phaseTimer;
        private float _flashTimer;

        public int HitCount { get; private set; }
        public int ParriedCount { get; private set; }
        public bool AutoAttack { get; set; } = true;

        /// <summary>Resultado de cada golpe lanzado contra el objetivo.</summary>
        public event Action<HitResult> StrikeResolved;

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                _baseColor = spriteRenderer.color;
            }

            _phaseTimer = attackInterval;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
            }

            switch (_phase)
            {
                case Phase.Waiting:
                    if (AutoAttack)
                    {
                        _phaseTimer -= dt;
                        if (_phaseTimer <= 0f)
                        {
                            _phase = Phase.Telegraphing;
                            _phaseTimer = telegraphDuration;
                        }
                    }

                    break;

                case Phase.Telegraphing:
                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f)
                    {
                        Strike();
                    }

                    break;

                case Phase.Stunned:
                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f)
                    {
                        EnterWaiting();
                    }

                    break;
            }

            ApplyColor();
        }

        /// <summary>Golpe inmediato sin telegrafiar (para checks).</summary>
        public void StrikeNow()
        {
            Strike();
        }

        public HitResult ReceiveHit(in HitInfo hit)
        {
            HitCount++;
            _flashTimer = hitFlashDuration;
            return HitResult.Hit;
        }

        private void Strike()
        {
            HitResult result = HitResult.Ignored;

            if (target != null && ((Vector2)target.position - (Vector2)transform.position).magnitude <= strikeRange)
            {
                IDamageable damageable = target.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    Vector2 direction = ((Vector2)target.position - (Vector2)transform.position).normalized;
                    HitInfo hit = new HitInfo(transform, damage, direction);
                    result = damageable.ReceiveHit(in hit);
                }
            }

            StrikeResolved?.Invoke(result);

            if (result == HitResult.Parried)
            {
                ParriedCount++;
                _phase = Phase.Stunned;
                _phaseTimer = stunOnParry;
            }
            else
            {
                EnterWaiting();
            }
        }

        private void EnterWaiting()
        {
            _phase = Phase.Waiting;
            _phaseTimer = attackInterval;
        }

        private void ApplyColor()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            if (_flashTimer > 0f)
            {
                spriteRenderer.color = hitFlashColor;
            }
            else if (_phase == Phase.Telegraphing)
            {
                spriteRenderer.color = telegraphColor;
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
