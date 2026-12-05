using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Datos del Acto II: escenas, la escena jugada como Malen y la revelación en dos tiempos.
    /// Todo valor marcado como PROPUESTA no está cerrado en el GDD v1.7.
    /// </summary>
    [CreateAssetMenu(fileName = "Act2Data", menuName = "DarkFantasyGD/Story/Act 2 Data")]
    public sealed class Act2Data : ScriptableObject
    {
        [Header("Escenas del Acto II")]
        [SerializeField] private string grietaSceneName = "Act2_Grieta";
        [SerializeField] private string malenSceneName = "Act2_Malen";
        [SerializeField] private string monasterySceneName = "Act2_Monasterio";
        [SerializeField] private string revelationSceneName = "Act2_Revelation";

        [Header("Depuración")]
        [Tooltip("DEPURACIÓN: si se abre una escena del Acto II directamente en el editor con el Acto I sin cerrar, " +
                 "el director da el Acto I por cerrado (AdvanceAct1(Closed)) para poder probar el acto suelto.")]
        [SerializeField] private bool assumeAct1ClosedOnDirectOpen = true;

        [Header("Escena de Malen (PROPUESTA)")]
        [Tooltip("Tinte frío (azul pálido) del sprite de Malen mientras se juega como ella.")]
        [SerializeField] private Color malenTint = new Color(0.72f, 0.82f, 1f, 1f);
        [SerializeField] private Color malenSceneLightColor = new Color(0.62f, 0.72f, 0.95f, 1f);
        [SerializeField, Min(0f)] private float malenSceneLightIntensity = 0.9f;
        [Tooltip("Intensidad de las marcas pálidas de Malen (0 = ninguna, 1 = como en el presente).")]
        [SerializeField, Range(0f, 1f)] private float malenMarksIntensity = 0.35f;
        [Tooltip("Segundos desde que cae Malen hasta reiniciar la escena.")]
        [SerializeField, Min(0f)] private float malenRestartDelay = 2f;
        [Tooltip("Distancia de Malen a la palanca a la que se activa la compuerta.")]
        [SerializeField, Min(0f)] private float gateTriggerDistance = 1.5f;
        [Tooltip("Segundos que tarda en cerrarse la compuerta.")]
        [SerializeField, Min(0.05f)] private float gateCloseDuration = 2.5f;
        [Tooltip("Velocidad (unidades/s) a la que se arrastra el herido hacia la compuerta.")]
        [SerializeField, Min(0f)] private float woundedCrawlSpeed = 0.6f;
        [Tooltip("Segundos de pausa tras quedar el herido arrodillado, antes de la línea de Malen.")]
        [SerializeField, Min(0f)] private float malenLinePause = 0.8f;
        [SerializeField] private string malenLine = "Si abro, mañana brillan cien. Si cierro, brilla uno.";
        [SerializeField, Min(0f)] private float malenSubtitleDuration = 3.5f;
        [Tooltip("Segundos tras la línea de Malen antes del fundido hacia el campamento.")]
        [SerializeField, Min(0f)] private float malenEndDelay = 1.5f;

        [Header("Revelación: sala (PROPUESTA)")]
        [SerializeField] private Color hallLightColor = new Color(0.7f, 0.74f, 0.85f, 1f);
        [SerializeField, Min(0f)] private float hallLightIntensity = 0.8f;
        [Tooltip("Distancia de March a Malen a la que se bloquea su control.")]
        [SerializeField, Min(0f)] private float revelationTriggerDistance = 3.5f;
        [Tooltip("Segundos de pausa tras el bloqueo antes de la primera línea.")]
        [SerializeField, Min(0f)] private float correctionPauseBefore = 1f;
        [SerializeField]
        private string[] correctionLines =
        {
            "Lo recuerdas mal, March.",
            "Tessa ya tenía la luz blanca antes de que abrieras el núcleo.",
            "Una fuga pequeña en la bóveda. Lo supe días antes. Me ordenaron callar, y callé.",
            "Tú no la creaste. La hiciste más grande."
        };
        [SerializeField, Min(0f)] private float correctionLineDuration = 3.5f;
        [Tooltip("Segundos de hueco entre dos líneas.")]
        [SerializeField, Min(0f)] private float correctionLineGap = 0.4f;

        [Header("Revelación: visión nítida de Tessa (PROPUESTA)")]
        [SerializeField, Min(0f)] private float visionFadeDuration = 1.2f;
        [SerializeField] private Color visionLightColor = new Color(1f, 0.93f, 0.8f, 1f);
        [SerializeField, Min(0f)] private float visionLightIntensity = 1f;
        [Tooltip("Intensidad inicial de las marcas pálidas de Tessa (bien visibles).")]
        [SerializeField, Range(0f, 1f)] private float tessaMarksIntensity = 1f;
        [Tooltip("Distancia de March a Tessa a la que ella se gira y esconde las marcas.")]
        [SerializeField, Min(0f)] private float tessaReactDistance = 2.5f;
        [SerializeField, Range(0f, 1f)] private float tessaHiddenMarksIntensity = 0.35f;
        [Tooltip("Segundos que tardan en bajar las marcas de Tessa al esconderlas.")]
        [SerializeField, Min(0f)] private float tessaHideDuration = 0.6f;
        [Tooltip("Distancia de March a Tessa a la que acaba la visión.")]
        [SerializeField, Min(0f)] private float visionEndDistance = 1.2f;
        [Tooltip("Segundos de pausa con el control bloqueado antes del fundido final.")]
        [SerializeField, Min(0f)] private float visionEndHold = 2f;
        [Tooltip("Placeholder de fin de acto (no es texto narrativo).")]
        [SerializeField] private string endCardText = "Fin del Acto II";
        [SerializeField, Min(0f)] private float endCardDuration = 3f;

        public string GrietaSceneName => grietaSceneName;
        public string MalenSceneName => malenSceneName;
        public string MonasterySceneName => monasterySceneName;
        public string RevelationSceneName => revelationSceneName;

        public bool AssumeAct1ClosedOnDirectOpen => assumeAct1ClosedOnDirectOpen;

        public Color MalenTint => malenTint;
        public Color MalenSceneLightColor => malenSceneLightColor;
        public float MalenSceneLightIntensity => malenSceneLightIntensity;
        public float MalenMarksIntensity => malenMarksIntensity;
        public float MalenRestartDelay => malenRestartDelay;
        public float GateTriggerDistance => gateTriggerDistance;
        public float GateCloseDuration => gateCloseDuration;
        public float WoundedCrawlSpeed => woundedCrawlSpeed;
        public float MalenLinePause => malenLinePause;
        public string MalenLine => malenLine;
        public float MalenSubtitleDuration => malenSubtitleDuration;
        public float MalenEndDelay => malenEndDelay;

        public Color HallLightColor => hallLightColor;
        public float HallLightIntensity => hallLightIntensity;
        public float RevelationTriggerDistance => revelationTriggerDistance;
        public float CorrectionPauseBefore => correctionPauseBefore;
        public string[] CorrectionLines => correctionLines;
        public float CorrectionLineDuration => correctionLineDuration;
        public float CorrectionLineGap => correctionLineGap;

        public float VisionFadeDuration => visionFadeDuration;
        public Color VisionLightColor => visionLightColor;
        public float VisionLightIntensity => visionLightIntensity;
        public float TessaMarksIntensity => tessaMarksIntensity;
        public float TessaReactDistance => tessaReactDistance;
        public float TessaHiddenMarksIntensity => tessaHiddenMarksIntensity;
        public float TessaHideDuration => tessaHideDuration;
        public float VisionEndDistance => visionEndDistance;
        public float VisionEndHold => visionEndHold;
        public string EndCardText => endCardText;
        public float EndCardDuration => endCardDuration;
    }
}
