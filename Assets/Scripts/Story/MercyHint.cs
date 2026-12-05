using DarkFantasyGD.Combat;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Aviso mínimo de rematar o perdonar para Act1_Raid: una línea tenue y pequeña, sin caja ni fondo,
    /// en la parte baja de la pantalla, solo mientras el enemigo con peso está vulnerable (tras un parry
    /// perfecto). Entra y sale con fundido y desaparece al decidir. Solo se muestra las primeras N veces
    /// (Act1Data.MercyHintMaxShows) para no machacar. Usa tiempo sin escalar: la cámara lenta no lo ralentiza.
    /// Se dibuja con OnGUI, igual que los demás placeholders de texto del proyecto.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MercyHint : MonoBehaviour
    {
        private const float ReferenceScreenHeight = 1080f;

        [SerializeField] private Act1Data data;
        [Tooltip("Enemigo con peso cuya vulnerabilidad activa el aviso.")]
        [SerializeField] private TrainingAttacker attacker;

        private GUIStyle _style;
        private int _shownCount;
        private bool _active;
        private float _alpha;

        /// <summary>True mientras el aviso está pedido (vulnerable y dentro del límite de veces).</summary>
        public bool IsActive => _active;

        /// <summary>Opacidad actual (0 a MercyHintMaxAlpha).</summary>
        public float CurrentAlpha => _alpha;

        /// <summary>Veces que se ha mostrado el aviso desde que existe el componente (una incursión).</summary>
        public int ShownCount => _shownCount;

        private void Awake()
        {
            if (data == null || attacker == null)
            {
                Debug.LogError("[MercyHint] Faltan referencias (data, attacker).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            attacker.VulnerabilityStarted += HandleVulnerabilityStarted;
            attacker.VulnerabilityEnded += HandleVulnerabilityEnded;
            attacker.MercyResolved += HandleMercyResolved;
        }

        private void OnDisable()
        {
            if (attacker != null)
            {
                attacker.VulnerabilityStarted -= HandleVulnerabilityStarted;
                attacker.VulnerabilityEnded -= HandleVulnerabilityEnded;
                attacker.MercyResolved -= HandleMercyResolved;
            }

            _active = false;
            _alpha = 0f;
        }

        private void HandleVulnerabilityStarted(TrainingAttacker source)
        {
            if (source.Weight != EnemyWeight.Weighty || _shownCount >= data.MercyHintMaxShows)
            {
                return;
            }

            _shownCount++;
            _active = true;
        }

        private void HandleVulnerabilityEnded(TrainingAttacker source)
        {
            _active = false;
        }

        private void HandleMercyResolved(MercyDecision decision)
        {
            _active = false;
        }

        private void Update()
        {
            float target = _active ? data.MercyHintMaxAlpha : 0f;
            float duration = _active ? data.MercyHintFadeIn : data.MercyHintFadeOut;
            float step = duration <= 0f ? float.MaxValue : data.MercyHintMaxAlpha * Time.unscaledDeltaTime / duration;
            _alpha = Mathf.MoveTowards(_alpha, target, step);
        }

        private void OnGUI()
        {
            if (_alpha <= 0f || data == null)
            {
                return;
            }

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Normal
                };
            }

            _style.fontSize = Mathf.Max(6, Mathf.RoundToInt(data.MercyHintFontSize * Screen.height / ReferenceScreenHeight));
            Color color = data.MercyHintColor;
            color.a = _alpha;
            _style.normal.textColor = color;

            float height = _style.fontSize * 2f;
            Rect rect = new Rect(0f, Screen.height * data.MercyHintScreenY - height * 0.5f, Screen.width, height);
            GUI.Label(rect, data.MercyHintText, _style);
        }
    }
}
