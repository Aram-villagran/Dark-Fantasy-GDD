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
    /// Escena de Tessa del Acto III (Act3_Tessa): la única vez que estamos dentro de ella, en sus últimos días.
    /// Nítida (sin desenfoque ni temblor), jugable y corta. Hay tres puntos de interés y solo el actual está activo;
    /// al llegar a cada uno aparece su línea, las marcas pálidas suben y Tessa se debilita (camina más despacio).
    /// Tras el último punto se funde, se cierra el paso TessaSceneDone y se carga la Bóveda.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act3TessaDirector : MonoBehaviour
    {
        [SerializeField] private RunSession session;
        [SerializeField] private Act3Data data;
        [SerializeField] private CampLoopData loopData;
        [SerializeField] private PlayerController tessa;
        [SerializeField] private PaleMarks tessaMarks;
        [Tooltip("Puntos de cada día: brotes que cuida, pañuelo manchado, March dormido.")]
        [SerializeField] private Transform[] beatPoints = new Transform[0];
        [SerializeField] private ClosingSubtitle subtitle;
        [SerializeField] private ScreenFadePlaceholder fade;
        [SerializeField] private Light2D sceneLight;

        private bool _ending;

        /// <summary>Índice del punto actual (igual a BeatCount cuando ya se han alcanzado todos).</summary>
        public int CurrentBeat { get; private set; }

        public int BeatCount => beatPoints != null ? beatPoints.Length : 0;

        /// <summary>True cuando se alcanzó el último punto y empezó el cierre.</summary>
        public bool Finished { get; private set; }

        /// <summary>Se emite al alcanzar un punto (con su índice).</summary>
        public event Action<int> BeatReached;

        /// <summary>Se emite al terminar la escena, justo antes de cargar la siguiente.</summary>
        public event Action Ended;

        private void Awake()
        {
            bool missing = session == null || data == null || loopData == null || tessa == null
                           || tessaMarks == null || beatPoints == null || beatPoints.Length == 0
                           || subtitle == null || fade == null || sceneLight == null;
            if (!missing)
            {
                for (int i = 0; i < beatPoints.Length; i++)
                {
                    if (beatPoints[i] == null)
                    {
                        missing = true;
                        break;
                    }
                }
            }

            if (missing)
            {
                Debug.LogError("[Act3TessaDirector] Faltan referencias.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            Act3EntryGuard.EnsureAct2Closed(session, data);

            // Abierta directamente: se salta la decisión sobre Kip sin registrar elección.
            if (session.Act3Step < Act3Step.KipDecided)
            {
                session.AdvanceAct3(Act3Step.KipDecided);
            }

            sceneLight.color = data.TessaLightColor;
            sceneLight.intensity = data.TessaLightIntensity;
            tessaMarks.SetIntensity(ValueAt(data.TessaMarksByBeat, 0, 0f));
            tessa.ExternalSpeedMultiplier = 1f;
            RefreshActiveBeat();
        }

        private void Update()
        {
            if (Finished || CurrentBeat >= BeatCount)
            {
                return;
            }

            Vector2 delta = beatPoints[CurrentBeat].position - tessa.transform.position;
            if (delta.magnitude <= data.TessaBeatRadius)
            {
                ReachBeat();
            }
        }

        private void ReachBeat()
        {
            int index = CurrentBeat;
            string[] lines = data.TessaBeatLines;
            string line = lines != null && lines.Length > 0 ? lines[Mathf.Min(index, lines.Length - 1)] : string.Empty;
            if (!string.IsNullOrEmpty(line))
            {
                subtitle.Show(line, data.LineDuration);
            }

            tessaMarks.SetIntensity(ValueAt(data.TessaMarksByBeat, index, tessaMarks.Intensity));
            tessa.ExternalSpeedMultiplier = ValueAt(data.TessaSpeedByBeat, index, 1f);

            CurrentBeat = index + 1;
            RefreshActiveBeat();
            BeatReached?.Invoke(index);

            if (CurrentBeat >= BeatCount)
            {
                Finished = true;
                StartCoroutine(EndSequence());
            }
        }

        private void RefreshActiveBeat()
        {
            for (int i = 0; i < beatPoints.Length; i++)
            {
                beatPoints[i].gameObject.SetActive(i == CurrentBeat);
            }
        }

        // Usa el último valor disponible si el array es más corto que el número de puntos.
        private static float ValueAt(float[] values, int index, float fallback)
        {
            if (values == null || values.Length == 0)
            {
                return fallback;
            }

            return values[Mathf.Min(index, values.Length - 1)];
        }

        private IEnumerator EndSequence()
        {
            if (_ending)
            {
                yield break;
            }

            _ending = true;
            yield return new WaitForSecondsRealtime(data.TessaEndDelay);

            fade.FadeOut(loopData.FadeDuration);
            while (fade.IsFading)
            {
                yield return null;
            }

            session.AdvanceAct3(Act3Step.TessaSceneDone);
            Ended?.Invoke();

            string sceneName = Application.CanStreamedLevelBeLoaded(data.VaultSceneName)
                ? data.VaultSceneName
                : loopData.CampSceneName;
            SceneManager.LoadScene(sceneName);
        }
    }
}
