using DarkFantasyGD.Morality;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarkFantasyGD.Camp
{
    /// <summary>
    /// Hoguera del campamento: su tamaño, color y luz siguen el nivel moral (cálida y dorada en 5, apenas
    /// cenizas con chispas pálidas puntuales en 1). Interpola entre niveles y parpadea suavemente.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Campfire : MonoBehaviour
    {
        private const int SparkPoolSize = 6;
        private const float SparkRise = 0.9f;
        private const float SparkSpread = 0.25f;

        [SerializeField] private CampfireMoodData moodData;
        [SerializeField] private PlayerMorality playerMorality;
        [SerializeField] private SpriteRenderer flame;
        [SerializeField] private SpriteRenderer embers;
        [SerializeField] private Light2D fireLight;
        [Tooltip("Luz global del campamento (tipo Global).")]
        [SerializeField] private Light2D ambientLight;
        [Tooltip("Plantilla (desactivada) de chispa; se clona un pool pequeño en Awake.")]
        [SerializeField] private SpriteRenderer sparkTemplate;

        private CampfireMood _from;
        private CampfireMood _to;
        private CampfireMood _current;
        private float _transitionT = 1f;
        private float _nextSparkTime;
        private float _flickerSeed;
        private bool _hasMood;

        private SpriteRenderer[] _sparks;
        private float[] _sparkStart;
        private float[] _sparkLife;
        private Vector3[] _sparkOrigin;

        public MoralLevel CurrentLevel { get; private set; } = MoralLevel.WarmAsh;

        /// <summary>Escala de llama interpolada (sin parpadeo).</summary>
        public float CurrentFlameScale => _hasMood ? _current.flameScale : 0f;

        /// <summary>Intensidad de luz interpolada (sin parpadeo).</summary>
        public float CurrentLightIntensity => _hasMood ? _current.lightIntensity : 0f;

        public bool PaleSparksActive => _hasMood && _to.paleSparks;

        public int ActiveSparkCount
        {
            get
            {
                int count = 0;
                if (_sparks != null)
                {
                    for (int i = 0; i < _sparks.Length; i++)
                    {
                        if (_sparks[i] != null && _sparks[i].gameObject.activeSelf)
                        {
                            count++;
                        }
                    }
                }

                return count;
            }
        }

        private void Awake()
        {
            if (moodData == null)
            {
                Debug.LogError("[Campfire] Falta asignar CampfireMoodData.", this);
                enabled = false;
                return;
            }

            _flickerSeed = Random.value * 100f;
            BuildSparkPool();
        }

        private void OnEnable()
        {
            if (playerMorality != null)
            {
                playerMorality.LevelChanged += HandleLevelChanged;
            }
        }

        private void OnDisable()
        {
            if (playerMorality != null)
            {
                playerMorality.LevelChanged -= HandleLevelChanged;
            }
        }

        private void Start()
        {
            ApplyLevelImmediate(playerMorality != null ? playerMorality.Level : CurrentLevel);
        }

        /// <summary>Salta al aspecto del nivel sin transición.</summary>
        public void ApplyLevelImmediate(MoralLevel level)
        {
            if (moodData == null)
            {
                return;
            }

            CurrentLevel = level;
            _to = moodData.Get(level);
            _from = _to;
            _current = _to;
            _transitionT = 1f;
            _hasMood = true;
            _nextSparkTime = Time.time + _to.paleSparkInterval;
            ApplyVisuals(0f);
        }

        private void HandleLevelChanged(MoralLevel previous, MoralLevel current)
        {
            if (moodData == null)
            {
                return;
            }

            CurrentLevel = current;
            _from = _hasMood ? _current : moodData.Get(previous);
            _to = moodData.Get(current);
            _transitionT = moodData.TransitionDuration <= 0f ? 1f : 0f;
            _hasMood = true;
            _nextSparkTime = Time.time + _to.paleSparkInterval;
        }

        private void Update()
        {
            if (!_hasMood)
            {
                return;
            }

            if (_transitionT < 1f)
            {
                _transitionT = Mathf.Min(1f, _transitionT + Time.deltaTime / moodData.TransitionDuration);
            }

            _current = CampfireMood.Lerp(_from, _to, _transitionT);

            float noise = Mathf.PerlinNoise(_flickerSeed, Time.time * _current.flickerSpeed) - 0.5f;
            ApplyVisuals(noise * 2f * _current.flickerAmplitude);
            UpdateSparks();
        }

        private void ApplyVisuals(float flicker)
        {
            float scale = _current.flameScale * (1f + flicker * 0.5f);

            if (flame != null)
            {
                flame.transform.localScale = new Vector3(scale, scale, 1f);
                flame.color = _current.flameColor;
            }

            if (embers != null)
            {
                embers.color = _current.emberColor;
            }

            if (fireLight != null)
            {
                fireLight.intensity = _current.lightIntensity * (1f + flicker);
                fireLight.pointLightOuterRadius = _current.lightOuterRadius;
                fireLight.color = _current.lightColor;
            }

            if (ambientLight != null)
            {
                ambientLight.color = _current.ambientColor;
                ambientLight.intensity = _current.ambientIntensity;
            }
        }

        private void BuildSparkPool()
        {
            if (sparkTemplate == null)
            {
                return;
            }

            _sparks = new SpriteRenderer[SparkPoolSize];
            _sparkStart = new float[SparkPoolSize];
            _sparkLife = new float[SparkPoolSize];
            _sparkOrigin = new Vector3[SparkPoolSize];

            for (int i = 0; i < SparkPoolSize; i++)
            {
                SpriteRenderer spark = Instantiate(sparkTemplate, sparkTemplate.transform.parent);
                spark.gameObject.SetActive(false);
                _sparks[i] = spark;
            }

            sparkTemplate.gameObject.SetActive(false);
        }

        private void UpdateSparks()
        {
            if (_sparks == null)
            {
                return;
            }

            for (int i = 0; i < _sparks.Length; i++)
            {
                if (!_sparks[i].gameObject.activeSelf)
                {
                    continue;
                }

                float t = (Time.time - _sparkStart[i]) / _sparkLife[i];
                if (t >= 1f)
                {
                    _sparks[i].gameObject.SetActive(false);
                    continue;
                }

                _sparks[i].transform.position = _sparkOrigin[i] + Vector3.up * (SparkRise * t);
                Color c = _to.paleSparkColor;
                c.a *= 1f - t;
                _sparks[i].color = c;
            }

            if (_to.paleSparks && _to.paleSparkInterval > 0f && Time.time >= _nextSparkTime)
            {
                _nextSparkTime = Time.time + _to.paleSparkInterval;
                SpawnSpark();
            }
        }

        private void SpawnSpark()
        {
            for (int i = 0; i < _sparks.Length; i++)
            {
                if (_sparks[i].gameObject.activeSelf)
                {
                    continue;
                }

                _sparkStart[i] = Time.time;
                _sparkLife[i] = Mathf.Max(0.1f, _to.paleSparkLifetime);
                _sparkOrigin[i] = transform.position + (Vector3)(Random.insideUnitCircle * SparkSpread);
                _sparks[i].transform.position = _sparkOrigin[i];
                _sparks[i].color = _to.paleSparkColor;
                _sparks[i].gameObject.SetActive(true);
                return;
            }
        }
    }
}
