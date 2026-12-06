using DarkFantasyGD.Companion;
using DarkFantasyGD.Core;
using DarkFantasyGD.Player;
using UnityEngine;

namespace DarkFantasyGD.Camp
{
    /// <summary>
    /// Llegada al campamento: tras un rescate (o al empezar sesión nueva) March despierta tendido en el
    /// refugio con Kip al lado; en el resto de casos aparece en el punto de entrada.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CampArrival : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private CampLoopData loopData;
        [SerializeField] private PlayerController march;
        [SerializeField] private KipCompanion kip;
        [SerializeField] private Transform restPoint;
        [SerializeField] private Transform kipRestPoint;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private ScreenFadePlaceholder fade;

        private GUIStyle _style;
        private float _messageEnd;
        private string _message;

        /// <summary>True si March llegó rescatado por Kip tras morir.</summary>
        public bool ArrivedByRescue { get; private set; }

        /// <summary>True si se mostró la imagen de apertura (sesión nueva).</summary>
        public bool LastArrivalWasOpening { get; private set; }

        /// <summary>True si March llegó tras la apertura del Acto I (misma imagen que el rescate, pero sin mensaje ni pérdida).</summary>
        public bool ArrivedAfterAct1Opening { get; private set; }

        /// <summary>Mensaje en pantalla ahora mismo (vacío si no hay; solo el rescate por muerte muestra uno).</summary>
        public string CurrentMessage => !string.IsNullOrEmpty(_message) && Time.time <= _messageEnd ? _message : string.Empty;

        private void Awake()
        {
            if (session == null || loopData == null || march == null || restPoint == null || spawnPoint == null)
            {
                Debug.LogError("[CampArrival] Faltan referencias (session, loopData, march, restPoint, spawnPoint).", this);
                enabled = false;
            }
        }

        private void Start()
        {
            bool newSession = !session.HasStarted;
            ArrivedByRescue = session.ConsumePendingRescue();
            // El flag de la apertura del Acto I se consume siempre, aunque coincida con un rescate.
            bool afterOpening = session.ConsumePendingOpeningArrival();
            ArrivedAfterAct1Opening = afterOpening && !ArrivedByRescue;
            LastArrivalWasOpening = !ArrivedByRescue && !ArrivedAfterAct1Opening && newSession && loopData.WakeInRefugeOnNewSession;
            session.MarkStarted();

            if (ArrivedByRescue || LastArrivalWasOpening || ArrivedAfterAct1Opening)
            {
                PlaceMarch(restPoint.position);
                if (ArrivedByRescue)
                {
                    // Tras el rescate despierta asustado, como de una pesadilla. La duración total nunca baja de la secuencia.
                    NightmareWakeSettings nightmare = new NightmareWakeSettings(
                        loopData.NightmareStartleDuration, loopData.NightmareStartleAmount, loopData.NightmareStartleShake,
                        loopData.NightmareBreathCount, loopData.NightmareBreathDuration, loopData.NightmareBreathScale,
                        loopData.NightmarePauseBeforeRise, loopData.NightmareWorriedLinger);
                    march.EnterNightmareWake(loopData.WakeUpDuration, nightmare);
                }
                else
                {
                    march.EnterDowned(loopData.WakeUpDuration, loopData.WakeUpMinBeforeInput);
                }

                if (kip != null)
                {
                    kip.PlaceAt(kipRestPoint != null ? (Vector2)kipRestPoint.position : (Vector2)restPoint.position);
                }

                if (fade != null)
                {
                    fade.SetAlpha(1f);
                    fade.FadeIn(loopData.FadeDuration);
                }

                if (ArrivedByRescue)
                {
                    _message = $"Kip te trajo de vuelta al refugio. Perdiste {session.LastDeathLoss} de chatarra.";
                    _messageEnd = Time.time + Mathf.Max(loopData.WakeUpDuration, loopData.NightmareSequenceDuration) + 2f;
                }
            }
            else
            {
                PlaceMarch(spawnPoint.position);
                if (kip != null)
                {
                    kip.PlaceAt((Vector2)spawnPoint.position + Vector2.down * 1.5f);
                }
            }
        }

        private void PlaceMarch(Vector2 position)
        {
            march.transform.position = position;
            if (march.Body != null)
            {
                march.Body.position = position;
                march.Body.linearVelocity = Vector2.zero;
            }
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(_message) || Time.time > _messageEnd)
            {
                return;
            }

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 22
                };
                _style.normal.textColor = Color.white;
            }

            GUI.Label(new Rect(0f, Screen.height * 0.2f, Screen.width, 60f), _message, _style);
        }
    }
}
