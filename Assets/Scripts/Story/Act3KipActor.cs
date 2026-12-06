using System;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Companion;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Kip "guionizado" del Acto III (último fuego, Bóveda y epílogo). Al recibir una orden toma el control:
    /// desactiva KipCompanion y se mueve hacia el objetivo. Sin lógica de moral: los directores deciden qué hace.
    /// Si hay Rigidbody2D se mueve con MovePosition en FixedUpdate; si no, con el transform en Update.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act3KipActor : MonoBehaviour
    {
        private const float ArriveEpsilon = 0.02f;

        [SerializeField] private Transform visual;
        [SerializeField] private KipCompanion companion;
        [SerializeField, Min(0f)] private float defaultSpeed = 3f;

        private SpriteRenderer _renderer;
        private Rigidbody2D _body;
        private Vector2 _target;
        private float _speed;
        private bool _moving;
        private bool _leaving;

        /// <summary>Se emite al llegar al destino de WalkTo.</summary>
        public event Action Arrived;

        /// <summary>Se emite al llegar al destino de LeaveTo, justo antes de desactivar el GameObject.</summary>
        public event Action Left;

        /// <summary>Se emite al lanzar la trampa (daño no letal ya aplicado).</summary>
        public event Action TrapThrown;

        public bool IsMoving => _moving;

        /// <summary>True si Kip ya salió de escena.</summary>
        public bool HasLeft { get; private set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            if (visual != null)
            {
                _renderer = visual.GetComponent<SpriteRenderer>();
            }
        }

        /// <summary>Coloca a Kip en una posición del mundo, sin movimiento.</summary>
        public void PlaceAt(Vector2 pos)
        {
            _moving = false;
            _leaving = false;
            if (_body != null)
            {
                _body.position = pos;
            }

            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        }

        /// <summary>Camina hasta el objetivo (velocidad &lt;= 0 usa la de por defecto) y emite Arrived.</summary>
        public void WalkTo(Vector2 target, float speed)
        {
            TakeControl();
            _leaving = false;
            StartMove(target, speed);
        }

        /// <summary>Camina hasta el objetivo; al llegar emite Left, desactiva el GameObject y marca HasLeft.</summary>
        public void LeaveTo(Vector2 target, float speed)
        {
            TakeControl();
            _leaving = true;
            StartMove(target, speed);
        }

        /// <summary>Lanza la trampa: daño no letal al objetivo (nunca lo deja en 0) y emite TrapThrown.</summary>
        public void ThrowTrap(Health target, int damage)
        {
            if (target != null)
            {
                target.ApplyDirectDamage(damage, 1f);
            }

            TrapThrown?.Invoke();
        }

        /// <summary>Mira hacia un punto del mundo (voltea el sprite del visual, si lo hay).</summary>
        public void FaceTowards(Vector2 point)
        {
            if (_renderer == null)
            {
                return;
            }

            float dx = point.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.001f)
            {
                _renderer.flipX = dx < 0f;
            }
        }

        private void TakeControl()
        {
            if (companion != null)
            {
                companion.enabled = false;
            }
        }

        private void StartMove(Vector2 target, float speed)
        {
            _target = target;
            _speed = speed > 0f ? speed : defaultSpeed;
            _moving = true;
            FaceTowards(target);
        }

        private void Update()
        {
            if (_moving && _body == null)
            {
                Vector2 next = Vector2.MoveTowards(transform.position, _target, _speed * Time.deltaTime);
                transform.position = new Vector3(next.x, next.y, transform.position.z);
                CheckArrival(next);
            }
        }

        private void FixedUpdate()
        {
            if (_moving && _body != null)
            {
                Vector2 next = Vector2.MoveTowards(_body.position, _target, _speed * Time.fixedDeltaTime);
                _body.MovePosition(next);
                CheckArrival(next);
            }
        }

        private void CheckArrival(Vector2 position)
        {
            if ((_target - position).sqrMagnitude > ArriveEpsilon * ArriveEpsilon)
            {
                return;
            }

            _moving = false;
            if (_leaving)
            {
                _leaving = false;
                HasLeft = true;
                Left?.Invoke();
                gameObject.SetActive(false);
            }
            else
            {
                Arrived?.Invoke();
            }
        }
    }
}
