using System;
using System.Collections;
using DarkFantasyGD.Core;
using DarkFantasyGD.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Cierre del Acto I (Act1_Closing). March entra jugable (con Kip siguiéndolo). Al acercarse a la zona su input
    /// queda bloqueado: Malen, con marcas pálidas, está junto a una persona quemada por el Resplandor, arrodillada.
    /// Malen hace lo CONTRARIO de lo que eligió el jugador en el primer resultado con peso: si perdonó, la remata
    /// (la figura cae); si remató, la perdona (se levanta y se va). Luego se muestra la línea de Malen, ella se va
    /// caminando fuera de cuadro (sin ofrecer unirse; Kip no reacciona), aparece el placeholder de fin de acto,
    /// se cierra el Acto I, y se funde a negro hacia Camp. Todo visual es placeholder.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act1ClosingDirector : MonoBehaviour
    {
        private const float SortingOrderFactor = 100f;
        private const float ArriveEpsilon = 0.05f;
        private const float MalenLungeStopDistance = 0.9f;
        private const float StepTimeout = 20f;

        [SerializeField] private RunSession session;
        [SerializeField] private Act1Data data;
        [SerializeField] private CampLoopData loopData;
        [SerializeField] private PlayerController march;
        [Tooltip("Centro de la zona: la persona quemada.")]
        [SerializeField] private Transform zone;

        [Header("Malen")]
        [SerializeField] private Transform malen;
        [SerializeField] private SpriteRenderer malenRenderer;
        [SerializeField] private Transform malenExitPoint;

        [Header("Persona quemada")]
        [SerializeField] private Transform person;
        [SerializeField] private Transform personVisual;
        [SerializeField] private SpriteRenderer personRenderer;
        [SerializeField] private BeggingVisual personKneel;
        [SerializeField] private Transform personExitPoint;

        [Header("Textos y fundido")]
        [SerializeField] private ClosingSubtitle subtitle;
        [SerializeField] private ClosingSubtitle endCard;
        [SerializeField] private ScreenFadePlaceholder fade;

        private Color _personColor = Color.white;

        public ClosingPhase Phase { get; private set; } = ClosingPhase.Approach;

        /// <summary>Resultado del jugador que se usa para decidir qué hace Malen.</summary>
        public Act1WeightyOutcome ResolvedOutcome { get; private set; }

        /// <summary>True si no había decisión registrada y se usó el valor de depuración de Act1Data.</summary>
        public bool UsedDebugOutcome { get; private set; }

        public ClosingMalenAction MalenAction { get; private set; }

        /// <summary>True una vez bloqueado el input de March.</summary>
        public bool InputLocked { get; private set; }

        /// <summary>True si la figura ha caído (Malen la remató).</summary>
        public bool PersonFallen { get; private set; }

        /// <summary>True si la persona perdonada se ha ido fuera de cuadro.</summary>
        public bool PersonLeft { get; private set; }

        /// <summary>True cuando Malen se ha ido fuera de cuadro.</summary>
        public bool MalenLeft { get; private set; }

        public Vector2 ZonePosition => zone != null ? (Vector2)zone.position : Vector2.zero;

        /// <summary>Se emite al cambiar de fase.</summary>
        public event Action<ClosingPhase> PhaseChanged;

        private void Awake()
        {
            if (session == null || data == null || loopData == null || march == null || zone == null
                || malen == null || malenRenderer == null || malenExitPoint == null
                || person == null || personVisual == null || personRenderer == null || personKneel == null
                || personExitPoint == null || subtitle == null || endCard == null || fade == null)
            {
                Debug.LogError("[Act1ClosingDirector] Faltan referencias.", this);
                enabled = false;
                return;
            }

            _personColor = personRenderer.color;
        }

        private void Start()
        {
            // La llegada a Camp tras el cierre es la normal (sin rescate ni pérdida), aunque se abra esta escena directa.
            session.MarkStarted();

            ResolvedOutcome = session.FirstWeightyOutcome;
            UsedDebugOutcome = ResolvedOutcome == Act1WeightyOutcome.None;
            if (UsedDebugOutcome)
            {
                ResolvedOutcome = data.DebugDefaultOutcome;
            }

            // La persona está arrodillada desde el principio.
            personKneel.SetKneeling(true);
        }

        private void Update()
        {
            if (Phase != ClosingPhase.Approach)
            {
                return;
            }

            if (Vector2.Distance(march.transform.position, zone.position) <= data.ClosingTriggerDistance)
            {
                LockMarch();
                SetPhase(ClosingPhase.Locked);
                StartCoroutine(Sequence());
            }
        }

        private void LateUpdate()
        {
            malenRenderer.sortingOrder = Mathf.RoundToInt(-malen.position.y * SortingOrderFactor);
            personRenderer.sortingOrder = Mathf.RoundToInt(-person.position.y * SortingOrderFactor);
        }

        private void LockMarch()
        {
            InputLocked = true;
            if (march.Input != null)
            {
                march.Input.enabled = false;
            }

            if (march.Body != null)
            {
                march.Body.linearVelocity = Vector2.zero;
            }

            march.SetFacingDirection((Vector2)zone.position - (Vector2)march.transform.position);
        }

        private void SetPhase(ClosingPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }

        private IEnumerator Sequence()
        {
            yield return new WaitForSeconds(data.ClosingBeatDelay);

            SetPhase(ClosingPhase.MalenActs);
            if (ResolvedOutcome == Act1WeightyOutcome.Spared)
            {
                // El jugador perdonó: Malen la remata.
                MalenAction = ClosingMalenAction.Executes;
                yield return MalenExecutes();
            }
            else
            {
                // El jugador remató: Malen la perdona.
                MalenAction = ClosingMalenAction.Spares;
                yield return MalenSpares();
            }

            yield return new WaitForSeconds(data.ClosingPause);

            SetPhase(ClosingPhase.Subtitle);
            subtitle.Show(data.MalenClosingLine, data.SubtitleDuration);
            yield return new WaitForSeconds(data.SubtitleDuration);

            // Malen no ofrece unirse: se va caminando fuera de cuadro.
            SetPhase(ClosingPhase.MalenLeaves);
            yield return WalkTo(malen, malenExitPoint.position, data.MalenLeaveSpeed);
            MalenLeft = true;
            yield return new WaitForSeconds(data.ClosingPause);

            SetPhase(ClosingPhase.EndCard);
            endCard.Show(data.EndCardText, data.EndCardDuration);
            yield return new WaitForSeconds(data.EndCardDuration);

            SetPhase(ClosingPhase.Closing);
            session.AdvanceAct1(Act1Step.Closed);
            fade.FadeOut(loopData.FadeDuration);
            while (fade.IsFading)
            {
                yield return null;
            }

            SceneManager.LoadScene(loopData.CampSceneName);
        }

        private IEnumerator MalenExecutes()
        {
            // Embestida breve hacia la persona y destello; luego la figura cae.
            Vector2 toPerson = (Vector2)person.position - (Vector2)malen.position;
            float distance = toPerson.magnitude;
            if (distance > MalenLungeStopDistance)
            {
                Vector2 stop = (Vector2)person.position - toPerson.normalized * MalenLungeStopDistance;
                yield return WalkTo(malen, stop, data.MalenLeaveSpeed * 2f);
            }

            Color baseColor = malenRenderer.color;
            malenRenderer.color = Color.white;
            yield return new WaitForSeconds(data.MalenActionDuration);
            malenRenderer.color = baseColor;

            personKneel.SetKneeling(false);
            float elapsed = 0f;
            Color fallen = new Color(_personColor.r, _personColor.g, _personColor.b, 0.3f);
            while (elapsed < data.PersonFallDuration)
            {
                elapsed += Time.deltaTime;
                float t = data.PersonFallDuration > 0f ? Mathf.Clamp01(elapsed / data.PersonFallDuration) : 1f;
                personVisual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 90f, t));
                personRenderer.color = Color.Lerp(_personColor, fallen, t);
                yield return null;
            }

            PersonFallen = true;
        }

        private IEnumerator MalenSpares()
        {
            // Malen se queda quieta un momento; la persona se levanta y se va.
            yield return new WaitForSeconds(data.MalenActionDuration);
            personKneel.SetKneeling(false);
            yield return new WaitForSeconds(data.KneelTransitionDuration + 0.1f);
            yield return WalkTo(person, personExitPoint.position, data.PersonLeaveSpeed);
            PersonLeft = true;
        }

        private IEnumerator WalkTo(Transform actor, Vector2 destination, float speed)
        {
            float end = Time.time + StepTimeout;
            while (Vector2.Distance(actor.position, destination) > ArriveEpsilon && Time.time < end)
            {
                Vector2 next = Vector2.MoveTowards(actor.position, destination, speed * Time.deltaTime);
                actor.position = new Vector3(next.x, next.y, actor.position.z);
                yield return null;
            }
        }
    }
}
