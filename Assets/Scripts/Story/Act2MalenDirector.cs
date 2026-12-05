using System;
using System.Collections;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Escena jugada como Malen (Act2_Malen). Malen es un PlayerController real (mismos datos de pelea que March) sin
    /// PlayerMorality, así que no mueve la moral. Pelea contra la fauna; al vencerla camina a la palanca de una
    /// compuerta. Allí se bloquea su control: la compuerta se cierra, un herido que brilla pálido se arrastra hacia
    /// ella y se arrodilla al quedar fuera, y Malen dice una sola línea. Luego se funde a negro hacia Camp.
    /// Si Malen cae, la escena se reinicia tras un retardo sin tocar la sesión. Usa tiempo sin escalar en los textos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act2MalenDirector : MonoBehaviour
    {
        private const float ArriveEpsilon = 0.05f;
        private const float StepTimeout = 20f;

        [SerializeField] private RunSession session;
        [SerializeField] private Act2Data data;
        [SerializeField] private CampLoopData loopData;
        [SerializeField] private PlayerController malen;
        [SerializeField] private Health malenHealth;
        [SerializeField] private TrainingAttacker[] enemies = new TrainingAttacker[0];

        [Header("Compuerta")]
        [SerializeField] private Transform lever;
        [SerializeField] private Transform gate;
        [Tooltip("Posición final de la compuerta cuando está cerrada.")]
        [SerializeField] private Transform gateClosedPoint;

        [Header("Herido")]
        [SerializeField] private Transform wounded;
        [SerializeField] private BeggingVisual woundedKneel;
        [SerializeField] private Transform woundedStopPoint;
        [Tooltip("Opcional: marcas pálidas del herido (intensidad alta).")]
        [SerializeField] private PaleMarks woundedMarks;

        [Header("Malen")]
        [Tooltip("Opcional: marcas pálidas de Malen (intensidad de Act2Data.MalenMarksIntensity).")]
        [SerializeField] private PaleMarks malenMarks;
        [SerializeField] private SpriteRenderer malenVisual;

        [Header("Textos, fundido y luz")]
        [SerializeField] private ClosingSubtitle subtitle;
        [SerializeField] private ScreenFadePlaceholder fade;
        [SerializeField] private Light2D sceneLight;

        private bool _ending;
        private bool _lineShown;

        public Act2MalenPhase Phase { get; private set; } = Act2MalenPhase.Fighting;

        /// <summary>True cuando la compuerta ha llegado a su posición cerrada.</summary>
        public bool GateClosed { get; private set; }

        /// <summary>True cuando el herido se ha arrodillado fuera de la compuerta.</summary>
        public bool WoundedKneeling { get; private set; }

        /// <summary>True si todos los enemigos están muertos o perdonados.</summary>
        public bool AllEnemiesDefeated => DefeatedCount >= (enemies != null ? enemies.Length : 0);

        public int DefeatedCount
        {
            get
            {
                int count = 0;
                if (enemies != null)
                {
                    foreach (TrainingAttacker enemy in enemies)
                    {
                        if (IsDefeated(enemy))
                        {
                            count++;
                        }
                    }
                }

                return count;
            }
        }

        /// <summary>True una vez bloqueado el control de Malen.</summary>
        public bool InputLocked { get; private set; }

        /// <summary>True si la escena se está reiniciando por la muerte de Malen.</summary>
        public bool Restarting { get; private set; }

        /// <summary>Se emite al cambiar de fase.</summary>
        public event Action<Act2MalenPhase> PhaseChanged;

        /// <summary>Se emite cuando la compuerta está cerrada y el herido arrodillado.</summary>
        public event Action Sealed;

        private void Awake()
        {
            bool missing = session == null || data == null || loopData == null || malen == null || malenHealth == null
                           || enemies == null || enemies.Length == 0 || lever == null || gate == null
                           || gateClosedPoint == null || wounded == null || woundedKneel == null
                           || woundedStopPoint == null || subtitle == null || fade == null || sceneLight == null
                           || malenVisual == null;
            if (missing)
            {
                Debug.LogError("[Act2MalenDirector] Faltan referencias.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            malenHealth.Died += HandleMalenDied;
            foreach (TrainingAttacker enemy in enemies)
            {
                if (enemy != null)
                {
                    enemy.PhaseChanged += HandleEnemyPhaseChanged;
                }
            }
        }

        private void OnDisable()
        {
            if (malenHealth != null)
            {
                malenHealth.Died -= HandleMalenDied;
            }

            if (enemies != null)
            {
                foreach (TrainingAttacker enemy in enemies)
                {
                    if (enemy != null)
                    {
                        enemy.PhaseChanged -= HandleEnemyPhaseChanged;
                    }
                }
            }
        }

        private void Start()
        {
            Act2EntryGuard.EnsureAct1Closed(session, data);

            // La llegada a Camp tras la escena es la normal (sin rescate ni pérdida), aunque se abra esta escena directa.
            session.MarkStarted();

            sceneLight.color = data.MalenSceneLightColor;
            sceneLight.intensity = data.MalenSceneLightIntensity;
            malenVisual.color = data.MalenTint;

            if (malenMarks != null)
            {
                malenMarks.SetIntensity(data.MalenMarksIntensity);
            }

            // El herido brilla pálido con intensidad alta.
            if (woundedMarks != null)
            {
                woundedMarks.SetIntensity(1f);
            }
        }

        private void Update()
        {
            if (Phase != Act2MalenPhase.ToGate || _ending)
            {
                return;
            }

            if (Vector2.Distance(malen.transform.position, lever.position) <= data.GateTriggerDistance)
            {
                LockMalen();
                SetPhase(Act2MalenPhase.Locked);
                StartCoroutine(Sequence());
            }
        }

        private static bool IsDefeated(TrainingAttacker enemy)
        {
            return enemy != null && (enemy.IsDead || enemy.CurrentPhase == TrainingAttacker.Phase.Spared);
        }

        private void HandleEnemyPhaseChanged(TrainingAttacker.Phase phase)
        {
            if (Phase != Act2MalenPhase.Fighting || _ending)
            {
                return;
            }

            if ((phase == TrainingAttacker.Phase.Dead || phase == TrainingAttacker.Phase.Spared) && AllEnemiesDefeated)
            {
                SetPhase(Act2MalenPhase.ToGate);
            }
        }

        private void HandleMalenDied()
        {
            if (_ending)
            {
                return;
            }

            _ending = true;
            Restarting = true;
            StartCoroutine(RestartRoutine());
        }

        private void LockMalen()
        {
            InputLocked = true;
            if (malen.Input != null)
            {
                malen.Input.enabled = false;
            }

            if (malen.Body != null)
            {
                malen.Body.linearVelocity = Vector2.zero;
            }

            malen.SetFacingDirection((Vector2)gate.position - (Vector2)malen.transform.position);
        }

        private void SetPhase(Act2MalenPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }

        private IEnumerator Sequence()
        {
            SetPhase(Act2MalenPhase.Sealing);
            yield return SealRoutine();

            woundedKneel.SetKneeling(true);
            WoundedKneeling = true;
            Sealed?.Invoke();

            yield return new WaitForSecondsRealtime(data.MalenLinePause);

            SetPhase(Act2MalenPhase.Subtitle);
            subtitle.Show(data.MalenLine, data.MalenSubtitleDuration);
            _lineShown = true;
            yield return new WaitForSecondsRealtime(data.MalenSubtitleDuration);

            SetPhase(Act2MalenPhase.Closing);
            yield return new WaitForSecondsRealtime(data.MalenEndDelay);
            session.AdvanceAct2(Act2Step.MalenSceneDone);
            yield return FadeOut();

            SceneManager.LoadScene(loopData.CampSceneName);
        }

        /// <summary>True si la línea de Malen ya se mostró.</summary>
        public bool LineShown => _lineShown;

        private IEnumerator SealRoutine()
        {
            Vector3 gateStart = gate.position;
            Vector3 gateEnd = gateClosedPoint.position;
            float elapsed = 0f;
            float limit = StepTimeout + data.GateCloseDuration;
            float total = 0f;

            // La compuerta se desliza a su punto cerrado mientras el herido avanza hacia la compuerta.
            while (total < limit)
            {
                float dt = Time.deltaTime;
                total += dt;
                elapsed += dt;

                float t = Mathf.Clamp01(elapsed / data.GateCloseDuration);
                gate.position = Vector3.Lerp(gateStart, gateEnd, t);

                Vector2 next = Vector2.MoveTowards(wounded.position, woundedStopPoint.position, data.WoundedCrawlSpeed * dt);
                wounded.position = new Vector3(next.x, next.y, wounded.position.z);

                bool gateDone = t >= 1f;
                bool woundedDone = Vector2.Distance(wounded.position, woundedStopPoint.position) <= ArriveEpsilon;
                if (gateDone && woundedDone)
                {
                    break;
                }

                yield return null;
            }

            gate.position = gateEnd;
            GateClosed = true;
        }

        private IEnumerator RestartRoutine()
        {
            yield return new WaitForSecondsRealtime(data.MalenRestartDelay);
            yield return FadeOut();
            // Recarga esta misma escena. No toca la sesión: no hay pérdida de chatarra ni de progreso.
            SceneManager.LoadScene(gameObject.scene.name);
        }

        private IEnumerator FadeOut()
        {
            fade.FadeOut(loopData.FadeDuration);
            while (fade.IsFading)
            {
                yield return null;
            }
        }
    }
}
