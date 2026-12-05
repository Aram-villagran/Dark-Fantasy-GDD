using DarkFantasyGD.Combat;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Visual placeholder de "suplicar" (de rodillas): el visual se encoge en vertical y baja hasta apoyarse
    /// en el suelo. Con un TrainingAttacker asignado se arrodilla solo mientras está vulnerable (tras un parry
    /// perfecto); sin él se controla con <see cref="SetKneeling"/> (persona quemada del cierre).
    /// Usa tiempo sin escalar: durante la cámara lenta el gesto se ve igual de rápido.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BeggingVisual : MonoBehaviour
    {
        [SerializeField] private Act1Data data;
        [Tooltip("Transform del visual que se encoge (hijo del personaje, con el sprite y las marcas).")]
        [SerializeField] private Transform visual;
        [Tooltip("Altura del sprite sin escalar (unidades de mundo locales) para calcular cuánto baja.")]
        [SerializeField, Min(0.01f)] private float spriteHeight = 1f;
        [Tooltip("Opcional: si se asigna, se arrodilla mientras el enemigo está vulnerable.")]
        [SerializeField] private TrainingAttacker attacker;

        private Vector3 _baseScale = Vector3.one;
        private Vector3 _basePosition;
        private float _amount;
        private bool _kneeling;

        /// <summary>True si el objetivo debe estar de rodillas (no implica que la transición haya terminado).</summary>
        public bool IsKneeling => _kneeling;

        /// <summary>0 = de pie, 1 = totalmente de rodillas.</summary>
        public float KneelAmount => _amount;

        /// <summary>Escala vertical actual del visual relativa a la de pie.</summary>
        public float CurrentScaleFactor => visual != null && _baseScale.y > 0f ? visual.localScale.y / _baseScale.y : 1f;

        private void Awake()
        {
            if (data == null || visual == null)
            {
                Debug.LogError("[BeggingVisual] Faltan referencias (data, visual).", this);
                enabled = false;
                return;
            }

            _baseScale = visual.localScale;
            _basePosition = visual.localPosition;
        }

        private void OnEnable()
        {
            if (attacker != null)
            {
                attacker.VulnerabilityStarted += HandleVulnerabilityStarted;
                attacker.VulnerabilityEnded += HandleVulnerabilityEnded;
                _kneeling = attacker.IsVulnerable;
            }
        }

        private void OnDisable()
        {
            if (attacker != null)
            {
                attacker.VulnerabilityStarted -= HandleVulnerabilityStarted;
                attacker.VulnerabilityEnded -= HandleVulnerabilityEnded;
            }
        }

        /// <summary>Arrodilla o levanta la figura (uso manual, sin enemigo).</summary>
        public void SetKneeling(bool kneeling)
        {
            _kneeling = kneeling;
        }

        private void HandleVulnerabilityStarted(TrainingAttacker source)
        {
            _kneeling = true;
        }

        private void HandleVulnerabilityEnded(TrainingAttacker source)
        {
            _kneeling = false;
        }

        private void Update()
        {
            float target = _kneeling ? 1f : 0f;
            float duration = data.KneelTransitionDuration;
            _amount = duration <= 0f
                ? target
                : Mathf.MoveTowards(_amount, target, Time.unscaledDeltaTime / duration);

            float scaleY = Mathf.Lerp(1f, data.KneelScaleY, _amount);
            visual.localScale = new Vector3(_baseScale.x, _baseScale.y * scaleY, _baseScale.z);

            // El sprite está centrado: al encoger se baja la mitad de lo que se pierde para quedar apoyado.
            float drop = spriteHeight * _baseScale.y * (1f - scaleY) * 0.5f;
            visual.localPosition = _basePosition + new Vector3(0f, -drop, 0f);
        }
    }
}
