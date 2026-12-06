using System;
using System.Collections;
using DarkFantasyGD.Core;
using DarkFantasyGD.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Dirige la apertura del Acto I jugando como Kip: exploración con chatarra, beat de duda ante March
    /// (no es una elección), agarre manteniendo la tecla de interacción, arrastre hasta el refugio y carga de Camp.
    /// March es aquí un Transform visual (<see cref="OpeningMarchFigure"/>) que sigue a Kip mientras se arrastra.
    /// Sin texto narrativo: solo una pista de controles placeholder en OnGUI.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act1OpeningDirector : MonoBehaviour
    {
        private const float MinFacingSpeedSqr = 0.04f;
        private const float DragTurnSpeed = 360f;

        [SerializeField] private RunSession session;
        [SerializeField] private CampLoopData loopData;
        [SerializeField] private Act1Data data;
        [SerializeField] private KipPlayerController kip;
        [Tooltip("Cuerpo visual de March (se mueve con Kip al arrastrarlo).")]
        [SerializeField] private Transform marchBody;
        [Tooltip("Marcador de la zona del refugio, en el borde de la escena.")]
        [SerializeField] private Transform shelterPoint;
        [SerializeField] private ScreenFadePlaceholder fade;

        private OpeningPhase _phase = OpeningPhase.Exploring;
        private bool _doubtDone;
        private float _phaseEnd;
        private float _grabProgress;
        private float _dragAngle;
        private GUIStyle _style;

        public OpeningPhase Phase => _phase;

        /// <summary>Progreso del agarre entre 0 y 1.</summary>
        public float GrabProgress01 => data != null && data.GrabHoldDuration > 0f
            ? Mathf.Clamp01(_grabProgress / data.GrabHoldDuration)
            : 0f;

        public bool DoubtDone => _doubtDone;
        public bool IsDragging => _phase == OpeningPhase.Dragging;

        /// <summary>Se emite al empezar el beat de duda.</summary>
        public event Action DoubtStarted;

        /// <summary>Se emite al terminar el beat de duda (el control vuelve al jugador).</summary>
        public event Action DoubtEnded;

        /// <summary>Se emite al agarrar a March.</summary>
        public event Action Grabbed;

        /// <summary>Se emite al soltar a March antes de llegar.</summary>
        public event Action Released;

        /// <summary>Se emite al llevar a March al refugio (antes del fundido).</summary>
        public event Action OpeningCompleted;

        private void Awake()
        {
            if (session == null || loopData == null || data == null || kip == null || marchBody == null || shelterPoint == null)
            {
                Debug.LogError("[Act1OpeningDirector] Faltan referencias (session, loopData, data, kip, marchBody, shelterPoint).", this);
                enabled = false;
            }
        }

        private void Start()
        {
            // Con un guardado de otra partida ya avanzada (o uno corrupto) no se repite la apertura: directo a Camp.
            if (ShouldSkipToCamp())
            {
                session.MarkStarted();
                enabled = false;
                SceneManager.LoadScene(loopData.CampSceneName);
                return;
            }

            session.MarkStarted();
            if (fade != null)
            {
                fade.SetAlpha(1f);
                fade.FadeIn(loopData.FadeDuration);
            }
        }

        private bool ShouldSkipToCamp()
        {
            SaveLoadOutcome outcome = session.LoadOutcome;
            if (outcome == SaveLoadOutcome.Corrupt)
            {
                return true;
            }

            return outcome == SaveLoadOutcome.Loaded && (int)session.Act1Step >= (int)data.SkipOpeningFromStep;
        }

        private void Update()
        {
            switch (_phase)
            {
                case OpeningPhase.Exploring:
                    if (!_doubtDone && DistanceToMarch() <= data.DoubtTriggerDistance)
                    {
                        BeginDoubt();
                    }

                    break;
                case OpeningPhase.DoubtRetreat:
                case OpeningPhase.DoubtPause:
                case OpeningPhase.DoubtReapproach:
                    UpdateDoubt();
                    break;
                case OpeningPhase.Ready:
                    UpdateReady();
                    break;
                case OpeningPhase.Dragging:
                    UpdateDragging();
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (_phase == OpeningPhase.Dragging)
            {
                StepMarchFollow();
            }
        }

        private float DistanceToMarch()
        {
            return Vector2.Distance(kip.Position, marchBody.position);
        }

        // ------------------------------------------------------------------ Duda

        private void BeginDoubt()
        {
            kip.ControlLocked = true;
            SetPhase(OpeningPhase.DoubtRetreat, data.DoubtRetreatDuration);
            DoubtStarted?.Invoke();
        }

        private void UpdateDoubt()
        {
            Vector2 away = kip.Position - (Vector2)marchBody.position;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.left;

            switch (_phase)
            {
                case OpeningPhase.DoubtRetreat:
                    kip.ScriptedVelocity = away * data.DoubtRetreatSpeed;
                    if (Time.time >= _phaseEnd)
                    {
                        SetPhase(OpeningPhase.DoubtPause, data.DoubtPauseDuration);
                    }

                    break;
                case OpeningPhase.DoubtPause:
                    kip.ScriptedVelocity = Vector2.zero;
                    if (Time.time >= _phaseEnd)
                    {
                        SetPhase(OpeningPhase.DoubtReapproach, data.DoubtReapproachDuration);
                    }

                    break;
                case OpeningPhase.DoubtReapproach:
                    kip.ScriptedVelocity = -away * data.DoubtReapproachSpeed;
                    if (Time.time >= _phaseEnd || DistanceToMarch() <= data.GrabRange * 0.9f)
                    {
                        EndDoubt();
                    }

                    break;
            }
        }

        private void EndDoubt()
        {
            _doubtDone = true;
            kip.ScriptedVelocity = Vector2.zero;
            kip.ControlLocked = false;
            SetPhase(OpeningPhase.Ready, 0f);
            DoubtEnded?.Invoke();
        }

        // ------------------------------------------------------------------ Agarre y arrastre

        private void UpdateReady()
        {
            bool held = kip.Input != null && kip.Input.IsInteractHeld;
            if (!held || DistanceToMarch() > data.GrabRange)
            {
                _grabProgress = 0f;
                return;
            }

            _grabProgress += Time.deltaTime;
            if (_grabProgress < data.GrabHoldDuration)
            {
                return;
            }

            _grabProgress = data.GrabHoldDuration;
            // Dirección de Kip hacia March: March queda "detrás" de Kip al arrastrarlo.
            Vector2 toMarch = (Vector2)marchBody.position - kip.Position;
            _dragAngle = toMarch.sqrMagnitude > 0.0001f ? Mathf.Atan2(toMarch.y, toMarch.x) * Mathf.Rad2Deg : 0f;
            kip.SpeedMultiplier = data.DragSpeedMultiplier;
            SetPhase(OpeningPhase.Dragging, 0f);
            Grabbed?.Invoke();
        }

        private void UpdateDragging()
        {
            bool held = kip.Input != null && kip.Input.IsInteractHeld;
            if (!held)
            {
                kip.SpeedMultiplier = 1f;
                _grabProgress = 0f;
                SetPhase(OpeningPhase.Ready, 0f);
                Released?.Invoke();
                return;
            }

            if (Vector2.Distance(marchBody.position, shelterPoint.position) <= data.ShelterRadius)
            {
                StartCoroutine(DeliverRoutine());
            }
        }

        private void StepMarchFollow()
        {
            Vector2 velocity = kip.Velocity;
            if (velocity.sqrMagnitude > MinFacingSpeedSqr)
            {
                // March gira alrededor de Kip hasta quedar opuesto a su movimiento (rotación por ángulo: sin degenerar al invertir el sentido).
                float targetAngle = Mathf.Atan2(-velocity.y, -velocity.x) * Mathf.Rad2Deg;
                _dragAngle = Mathf.MoveTowardsAngle(_dragAngle, targetAngle, DragTurnSpeed * Time.fixedDeltaTime);
            }

            // Desplazamiento de Kip hacia March (opuesto a su movimiento): March queda detrás de Kip.
            float radians = _dragAngle * Mathf.Deg2Rad;
            Vector2 target = kip.Position + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * data.DragHoldDistance;
            Vector2 next = Vector2.MoveTowards(marchBody.position, target, data.MarchFollowSpeed * Time.fixedDeltaTime);
            marchBody.position = new Vector3(next.x, next.y, marchBody.position.z);
        }

        private IEnumerator DeliverRoutine()
        {
            SetPhase(OpeningPhase.Delivering, 0f);
            kip.SpeedMultiplier = 1f;
            kip.ControlLocked = true;
            kip.ScriptedVelocity = Vector2.zero;

            // La chatarra que Kip recogió pasa al alijo del campamento; la apertura queda cerrada.
            session.EndRaidAlive();
            session.AdvanceAct1(Act1Step.OpeningDone);
            session.MarkPendingOpeningArrival();
            OpeningCompleted?.Invoke();

            if (fade != null)
            {
                fade.FadeOut(loopData.FadeDuration);
                while (fade.IsFading)
                {
                    yield return null;
                }
            }

            SceneManager.LoadScene(loopData.CampSceneName);
        }

        private void SetPhase(OpeningPhase phase, float duration)
        {
            _phase = phase;
            _phaseEnd = Time.time + duration;
        }

        // ------------------------------------------------------------------ Pista de controles (placeholder)

        private void OnGUI()
        {
            if (_phase == OpeningPhase.Delivering)
            {
                return;
            }

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                _style.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
            }

            GUI.Label(new Rect(0f, Screen.height - 50f, Screen.width, 36f), "WASD moverse · E (mantener) arrastrar", _style);

            if (_phase == OpeningPhase.Ready && _grabProgress > 0f)
            {
                float width = 160f;
                Rect bar = new Rect((Screen.width - width) * 0.5f, Screen.height - 70f, width * GrabProgress01, 6f);
                Color previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.6f);
                GUI.DrawTexture(bar, Texture2D.whiteTexture);
                GUI.color = previous;
            }
        }
    }
}
