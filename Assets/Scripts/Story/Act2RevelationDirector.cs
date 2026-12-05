using System;
using System.Collections;
using DarkFantasyGD.Core;
using DarkFantasyGD.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Revelación del Acto II (Act2_Revelation), en dos tiempos. Primero: March (sin Kip, sin moral) camina hacia Malen,
    /// su control se bloquea y ella corrige el recuerdo con varias líneas seguidas. Segundo: fundido a una visión de Tessa
    /// que por primera vez es nítida y jugable (un jardín dentro de la misma escena). Nadie explica el cambio de formato.
    /// Al acercarse a Tessa ella se gira y esconde sus marcas pálidas; muy cerca, se bloquea el control, se muestra el
    /// cartel de fin de acto, se cierra el Acto II y se carga el campamento. Usa tiempo sin escalar en textos y fundidos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act2RevelationDirector : MonoBehaviour
    {
        private const float PaperSwayAmplitude = 0.04f;
        private const float PaperSwaySpeed = 2.2f;

        [SerializeField] private RunSession session;
        [SerializeField] private Act2Data data;
        [SerializeField] private CampLoopData loopData;
        [SerializeField] private PlayerController march;
        [Tooltip("Centro de la zona: punto de la sala hacia el que camina March.")]
        [SerializeField] private Transform zone;
        [SerializeField] private Transform malen;

        [Header("Textos, fundido y luz")]
        [SerializeField] private ClosingSubtitle subtitle;
        [SerializeField] private ClosingSubtitle endCard;
        [SerializeField] private ScreenFadePlaceholder fade;
        [SerializeField] private Light2D sceneLight;

        [Header("Visión de Tessa")]
        [Tooltip("Opcional: raíz de la sala; se desactiva al entrar en la visión.")]
        [SerializeField] private GameObject hallRoot;
        [Tooltip("Raíz del jardín; empieza desactivada y se activa al entrar en la visión.")]
        [SerializeField] private GameObject visionRoot;
        [SerializeField] private Transform visionSpawn;
        [SerializeField] private Transform tessa;
        [SerializeField] private SpriteRenderer tessaVisual;
        [SerializeField] private PaleMarks tessaMarks;
        [Tooltip("Opcional: papel que Malen firma al fondo; oscila un poco.")]
        [SerializeField] private Transform signingPaper;

        private Vector3 _paperBasePosition;
        private bool _paperBaseCaptured;

        public Act2RevelationPhase Phase { get; private set; } = Act2RevelationPhase.Approach;

        /// <summary>Índice de la última línea de corrección mostrada (-1 si ninguna).</summary>
        public int CurrentLineIndex { get; private set; } = -1;

        /// <summary>True mientras la visión del jardín está activa.</summary>
        public bool VisionActive => visionRoot != null && visionRoot.activeSelf;

        /// <summary>True una vez que Tessa se ha girado y escondido las marcas.</summary>
        public bool TessaHasHidden { get; private set; }

        /// <summary>True mientras el control de March está bloqueado.</summary>
        public bool MarchControlLocked { get; private set; }

        /// <summary>Se emite al cambiar de fase.</summary>
        public event Action<Act2RevelationPhase> PhaseChanged;

        /// <summary>Se emite al mostrar cada línea de corrección (con su índice).</summary>
        public event Action<int> LineShown;

        /// <summary>Se emite cuando Tessa se gira y esconde las marcas (al empezar a esconderlas).</summary>
        public event Action TessaHid;

        private void Awake()
        {
            bool missing = session == null || data == null || loopData == null || march == null || zone == null
                           || malen == null || subtitle == null || endCard == null || fade == null
                           || sceneLight == null || visionRoot == null || visionSpawn == null || tessa == null
                           || tessaVisual == null || tessaMarks == null;
            if (missing)
            {
                Debug.LogError("[Act2RevelationDirector] Faltan referencias.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            Act2EntryGuard.EnsureAct1Closed(session, data);

            // La llegada a Camp tras el cierre es la normal (sin rescate ni pérdida), aunque se abra esta escena directa.
            session.MarkStarted();

            sceneLight.color = data.HallLightColor;
            sceneLight.intensity = data.HallLightIntensity;
            visionRoot.SetActive(false);

            if (signingPaper != null)
            {
                _paperBasePosition = signingPaper.localPosition;
                _paperBaseCaptured = true;
            }
        }

        private void Update()
        {
            if (_paperBaseCaptured && signingPaper != null)
            {
                float sway = Mathf.Sin(Time.time * PaperSwaySpeed) * PaperSwayAmplitude;
                signingPaper.localPosition = _paperBasePosition + new Vector3(sway, 0f, 0f);
            }

            switch (Phase)
            {
                case Act2RevelationPhase.Approach:
                    if (Vector2.Distance(march.transform.position, zone.position) <= data.RevelationTriggerDistance)
                    {
                        LockMarch(malen.position);
                        SetPhase(Act2RevelationPhase.Locked);
                        StartCoroutine(CorrectionSequence());
                    }

                    break;

                case Act2RevelationPhase.Vision:
                    UpdateVision();
                    break;
            }
        }

        private void UpdateVision()
        {
            float distance = Vector2.Distance(march.transform.position, tessa.position);

            if (!TessaHasHidden && distance <= data.TessaReactDistance)
            {
                TessaHasHidden = true;
                tessaVisual.flipX = !tessaVisual.flipX;
                TessaHid?.Invoke();
                StartCoroutine(HideMarksRoutine());
            }

            if (distance <= data.VisionEndDistance)
            {
                LockMarch(tessa.position);
                SetPhase(Act2RevelationPhase.VisionOut);
                StartCoroutine(EndSequence());
            }
        }

        private void LockMarch(Vector2 lookAt)
        {
            MarchControlLocked = true;
            if (march.Input != null)
            {
                march.Input.enabled = false;
            }

            if (march.Body != null)
            {
                march.Body.linearVelocity = Vector2.zero;
            }

            march.SetFacingDirection(lookAt - (Vector2)march.transform.position);
        }

        private void UnlockMarch()
        {
            MarchControlLocked = false;
            if (march.Input != null)
            {
                march.Input.enabled = true;
            }
        }

        private void SetPhase(Act2RevelationPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }

        private IEnumerator CorrectionSequence()
        {
            yield return new WaitForSecondsRealtime(data.CorrectionPauseBefore);

            SetPhase(Act2RevelationPhase.Correction);
            string[] lines = data.CorrectionLines;
            for (int i = 0; lines != null && i < lines.Length; i++)
            {
                CurrentLineIndex = i;
                subtitle.Show(lines[i], data.CorrectionLineDuration);
                LineShown?.Invoke(i);
                yield return new WaitForSecondsRealtime(data.CorrectionLineDuration + data.CorrectionLineGap);
            }

            session.AdvanceAct2(Act2Step.MemoryCorrected);

            SetPhase(Act2RevelationPhase.VisionIn);
            yield return FadeOut(data.VisionFadeDuration);

            // Montaje de la visión: sin desenfoque ni capas desplazadas, solo cambia el formato.
            if (hallRoot != null)
            {
                hallRoot.SetActive(false);
            }

            visionRoot.SetActive(true);
            if (march.Body != null)
            {
                march.Body.position = visionSpawn.position;
                march.Body.linearVelocity = Vector2.zero;
            }

            march.transform.position = visionSpawn.position;
            sceneLight.color = data.VisionLightColor;
            sceneLight.intensity = data.VisionLightIntensity;
            tessaMarks.SetIntensity(data.TessaMarksIntensity);

            fade.FadeIn(data.VisionFadeDuration);
            while (fade.IsFading)
            {
                yield return null;
            }

            UnlockMarch();
            SetPhase(Act2RevelationPhase.Vision);
        }

        private IEnumerator HideMarksRoutine()
        {
            float from = tessaMarks.Intensity;
            float to = data.TessaHiddenMarksIntensity;
            float duration = data.TessaHideDuration;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                tessaMarks.SetIntensity(Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration)));
                yield return null;
            }

            tessaMarks.SetIntensity(to);
        }

        private IEnumerator EndSequence()
        {
            yield return new WaitForSecondsRealtime(data.VisionEndHold);

            // El cartel se muestra antes del fundido final: el fundido (OnGUI, profundidad -1000) taparía el texto.
            SetPhase(Act2RevelationPhase.EndCard);
            endCard.Show(data.EndCardText, data.EndCardDuration);
            yield return new WaitForSecondsRealtime(data.EndCardDuration);

            session.AdvanceAct2(Act2Step.Closed);
            SetPhase(Act2RevelationPhase.Closing);
            yield return FadeOut(loopData.FadeDuration);
            SceneManager.LoadScene(loopData.CampSceneName);
        }

        private IEnumerator FadeOut(float duration)
        {
            fade.FadeOut(duration);
            while (fade.IsFading)
            {
                yield return null;
            }
        }
    }
}
