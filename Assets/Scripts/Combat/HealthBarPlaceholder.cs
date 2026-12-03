using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>
    /// Barra de vida placeholder en mundo (sin Canvas): fondo oscuro y relleno escalado en X.
    /// Se sustituirá por la interfaz final. Compensa la escala del personaje para verse proporcionada.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HealthBarPlaceholder : MonoBehaviour
    {
        private const int BackgroundSortingOrder = 20000;
        private const int FillSortingOrder = 20001;

        [Header("Referencias")]
        [SerializeField] private Health health;
        [SerializeField] private SpriteRenderer characterRenderer;

        [Header("Aspecto")]
        [Tooltip("Ancho de la barra en unidades de mundo.")]
        [SerializeField, Min(0.1f)] private float barWidth = 1.2f;
        [Tooltip("Alto de la barra en unidades de mundo.")]
        [SerializeField, Min(0.02f)] private float barHeight = 0.14f;
        [Tooltip("Separación en unidades de mundo entre la parte superior del sprite y la barra.")]
        [SerializeField] private float margin = 0.2f;
        [SerializeField] private Color backgroundColor = new Color(0.08f, 0.08f, 0.08f, 0.9f);
        [SerializeField] private Color fillColor = new Color(0.85f, 0.15f, 0.15f, 1f);

        private Texture2D _texture;
        private Sprite _centerSprite;
        private Sprite _leftSprite;
        private Transform _root;
        private Transform _fill;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<Health>();
            }

            if (characterRenderer == null)
            {
                characterRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (health == null)
            {
                Debug.LogError("[HealthBarPlaceholder] Falta asignar Health.", this);
                enabled = false;
                return;
            }

            BuildBar();
        }

        private void OnEnable()
        {
            if (health != null)
            {
                health.Changed += HandleChanged;
            }
        }

        private void Start()
        {
            if (health != null)
            {
                HandleChanged(health.Current, health.Max);
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Changed -= HandleChanged;
            }
        }

        private void OnDestroy()
        {
            if (_centerSprite != null) Destroy(_centerSprite);
            if (_leftSprite != null) Destroy(_leftSprite);
            if (_texture != null) Destroy(_texture);
        }

        private void LateUpdate()
        {
            if (_root == null)
            {
                return;
            }

            // Cancela la escala del padre para que el tamaño de la barra se exprese en unidades de mundo.
            Vector3 parentScale = transform.lossyScale;
            _root.localScale = new Vector3(
                Mathf.Abs(parentScale.x) > 0.0001f ? 1f / Mathf.Abs(parentScale.x) : 1f,
                Mathf.Abs(parentScale.y) > 0.0001f ? 1f / Mathf.Abs(parentScale.y) : 1f,
                1f);

            float top = characterRenderer != null && characterRenderer.sprite != null
                ? characterRenderer.bounds.max.y
                : transform.position.y + 1f;
            _root.position = new Vector3(transform.position.x, top + margin + barHeight * 0.5f, transform.position.z);
        }

        private void BuildBar()
        {
            _texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _texture.SetPixel(0, 0, Color.white);
            _texture.Apply();
            _texture.filterMode = FilterMode.Point;

            Rect rect = new Rect(0f, 0f, 1f, 1f);
            _centerSprite = Sprite.Create(_texture, rect, new Vector2(0.5f, 0.5f), 1f);
            _leftSprite = Sprite.Create(_texture, rect, new Vector2(0f, 0.5f), 1f);

            _root = new GameObject("HealthBar").transform;
            _root.SetParent(transform, false);

            SpriteRenderer background = new GameObject("Background").AddComponent<SpriteRenderer>();
            background.transform.SetParent(_root, false);
            background.sprite = _centerSprite;
            background.color = backgroundColor;
            background.sortingOrder = BackgroundSortingOrder;
            background.transform.localScale = new Vector3(barWidth + 0.06f, barHeight + 0.06f, 1f);

            SpriteRenderer fill = new GameObject("Fill").AddComponent<SpriteRenderer>();
            fill.transform.SetParent(_root, false);
            fill.sprite = _leftSprite;
            fill.color = fillColor;
            fill.sortingOrder = FillSortingOrder;
            fill.transform.localPosition = new Vector3(-barWidth * 0.5f, 0f, 0f);
            _fill = fill.transform;
            _fill.localScale = new Vector3(barWidth, barHeight, 1f);
        }

        private void HandleChanged(float current, float max)
        {
            if (_fill == null)
            {
                return;
            }

            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            _fill.localScale = new Vector3(barWidth * ratio, barHeight, 1f);
        }
    }
}
