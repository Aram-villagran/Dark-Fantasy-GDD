using UnityEngine;

namespace DarkFantasyGD.CameraRig
{
    /// <summary>
    /// Cámara ortográfica 2D que sigue al objetivo principal (March) con una influencia limitada del
    /// acompañante (Kip) y con límites suaves: cerca del borde del área la cámara frena de forma progresiva
    /// en vez de cortarse en seco. Se coloca en la Main Camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private CameraFollowData data;
        [SerializeField] private Transform primaryTarget;
        [Tooltip("Opcional. Su posición desplaza algo el foco hacia él.")]
        [SerializeField] private Transform companionTarget;

        [Header("Límites")]
        [Tooltip("Opcional. Objeto cuyos Collider2D (hijos incluidos) delimitan el área; se usa su caja envolvente.")]
        [SerializeField] private Transform boundsRoot;
        [Tooltip("Si no hay boundsRoot y esto está activo, se usa el rectángulo de abajo (coordenadas de mundo).")]
        [SerializeField] private bool useFallbackBounds;
        [SerializeField] private Rect fallbackBounds = new Rect(-12f, -7f, 24f, 14f);

        private Camera _camera;
        private Vector2 _velocity;
        private bool _needsSnap;
        private bool _hasBounds;
        private Rect _bounds;

        public CameraFollowData Data => data;
        public Transform PrimaryTarget => primaryTarget;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            ResolveBounds();
            _needsSnap = true;
            Snap();
        }

        /// <summary>Coloca la cámara en el foco sin suavizado (inicio de escena o teletransporte del objetivo).</summary>
        public void Snap()
        {
            if (data == null || primaryTarget == null || _camera == null)
            {
                return;
            }

            _velocity = Vector2.zero;
            Vector2 position = ClampToBounds(ComputeFocus());
            SetPosition(position);
        }

        private void LateUpdate()
        {
            if (data == null || primaryTarget == null || _camera == null)
            {
                return;
            }

            // Otros scripts colocan a los personajes en su Start: se vuelve a encajar en el primer fotograma.
            if (_needsSnap)
            {
                _needsSnap = false;
                if (!_hasBounds)
                {
                    ResolveBounds();
                }

                Snap();
                return;
            }

            // Los límites del objeto pueden no estar listos en OnEnable (colliders sin sincronizar).
            if (!_hasBounds && boundsRoot != null)
            {
                ResolveBounds();
            }

            Vector2 target = ClampToBounds(ComputeFocus());
            Vector2 current = transform.position;
            Vector2 next = Vector2.SmoothDamp(current, target, ref _velocity, data.SmoothTime, data.FollowSpeed, Time.deltaTime);

            // Red de seguridad: el suavizado nunca debe sacar la cámara del área permitida.
            SetPosition(HardClamp(next));
        }

        /// <summary>Foco = objetivo principal + influencia limitada hacia el acompañante + desplazamiento fijo.</summary>
        private Vector2 ComputeFocus()
        {
            Vector2 focus = primaryTarget.position;
            if (companionTarget != null)
            {
                Vector2 pull = ((Vector2)companionTarget.position - focus) * data.CompanionWeight;
                focus += Vector2.ClampMagnitude(pull, data.MaxCompanionInfluence);
            }

            return focus + data.Offset;
        }

        private void SetPosition(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }

        // ------------------------------------------------------------------ Límites

        private void ResolveBounds()
        {
            _hasBounds = false;

            if (boundsRoot != null)
            {
                Collider2D[] colliders = boundsRoot.GetComponentsInChildren<Collider2D>(false);
                bool found = false;
                Bounds combined = default;
                foreach (Collider2D collider in colliders)
                {
                    if (!collider.enabled || collider.isTrigger)
                    {
                        continue;
                    }

                    Bounds b = collider.bounds;
                    if (b.size.sqrMagnitude <= 0f)
                    {
                        continue;
                    }

                    if (!found)
                    {
                        combined = b;
                        found = true;
                    }
                    else
                    {
                        combined.Encapsulate(b);
                    }
                }

                if (found)
                {
                    _bounds = Rect.MinMaxRect(combined.min.x, combined.min.y, combined.max.x, combined.max.y);
                    _hasBounds = true;
                    return;
                }
            }

            if (boundsRoot == null && useFallbackBounds)
            {
                _bounds = fallbackBounds;
                _hasBounds = true;
            }
        }

        /// <summary>
        /// Límite suave: dentro de la franja boundsSoftness junto al borde, la posición se comprime
        /// exponencialmente hacia el límite (continua y con la misma pendiente que fuera de la franja),
        /// así que el objetivo se acerca al borde sin llegar a cortarse en seco.
        /// </summary>
        private Vector2 ClampToBounds(Vector2 position)
        {
            if (!_hasBounds)
            {
                return position;
            }

            ComputeLimits(out Vector2 min, out Vector2 max);
            float softness = data != null ? data.BoundsSoftness : 0f;
            return new Vector2(
                SoftClamp(position.x, min.x, max.x, softness),
                SoftClamp(position.y, min.y, max.y, softness));
        }

        private Vector2 HardClamp(Vector2 position)
        {
            if (!_hasBounds)
            {
                return position;
            }

            ComputeLimits(out Vector2 min, out Vector2 max);
            return new Vector2(
                Mathf.Clamp(position.x, min.x, max.x),
                Mathf.Clamp(position.y, min.y, max.y));
        }

        /// <summary>
        /// Rango permitido del centro de la cámara. Si el área es menor que la vista en un eje,
        /// ese eje queda centrado en el área (min == max).
        /// </summary>
        private void ComputeLimits(out Vector2 min, out Vector2 max)
        {
            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;

            min = new Vector2(_bounds.xMin + halfWidth, _bounds.yMin + halfHeight);
            max = new Vector2(_bounds.xMax - halfWidth, _bounds.yMax - halfHeight);

            if (min.x > max.x)
            {
                min.x = max.x = _bounds.center.x;
            }

            if (min.y > max.y)
            {
                min.y = max.y = _bounds.center.y;
            }
        }

        private static float SoftClamp(float value, float min, float max, float softness)
        {
            if (max <= min)
            {
                return min;
            }

            // La franja no puede ser mayor que la mitad del recorrido disponible.
            float zone = Mathf.Min(softness, (max - min) * 0.5f);
            if (zone <= 0f)
            {
                return Mathf.Clamp(value, min, max);
            }

            float upperStart = max - zone;
            float lowerStart = min + zone;
            if (value > upperStart)
            {
                return upperStart + zone * (1f - Mathf.Exp(-(value - upperStart) / zone));
            }

            if (value < lowerStart)
            {
                return lowerStart - zone * (1f - Mathf.Exp(-(lowerStart - value) / zone));
            }

            return value;
        }
    }
}
