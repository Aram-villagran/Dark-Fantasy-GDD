using DarkFantasyGD.Core;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Datos del Acto I: escenas, apertura jugando como Kip (duda y arrastre) y primera visión de Tessa.
    /// Todo valor marcado como PROPUESTA no está cerrado en el GDD v1.7.
    /// </summary>
    [CreateAssetMenu(fileName = "Act1Data", menuName = "DarkFantasyGD/Story/Act 1 Data")]
    public sealed class Act1Data : ScriptableObject
    {
        [Header("Escenas del Acto I")]
        [SerializeField] private string openingSceneName = "Act1_Opening";
        [SerializeField] private string raidSceneName = "Act1_Raid";
        [SerializeField] private string flashbackSceneName = "Act1_Flashback";
        [SerializeField] private string closingSceneName = "Act1_Closing";
        [Tooltip("Con un guardado cargado cuyo Acto I ya llegó a este paso, se salta la apertura y se entra directo en Camp.")]
        [SerializeField] private Act1Step skipOpeningFromStep = Act1Step.OpeningDone;

        [Header("Kip jugable (apertura)")]
        [Tooltip("PROPUESTA: velocidad de Kip. Kip no tiene dash (el dash viene del Resplandor).")]
        [SerializeField, Min(0f)] private float kipMoveSpeed = 4.5f;
        [SerializeField, Min(0f)] private float kipAcceleration = 35f;
        [Tooltip("PROPUESTA: fracción de la velocidad de Kip mientras arrastra a March.")]
        [SerializeField, Range(0.1f, 1f)] private float dragSpeedMultiplier = 0.5f;

        [Header("Duda ante March (PROPUESTA)")]
        [Tooltip("Distancia a March a la que empieza el beat de duda.")]
        [SerializeField, Min(0f)] private float doubtTriggerDistance = 2.8f;
        [Tooltip("Segundos que Kip retrocede.")]
        [SerializeField, Min(0f)] private float doubtRetreatDuration = 0.9f;
        [SerializeField, Min(0f)] private float doubtRetreatSpeed = 1.4f;
        [Tooltip("Segundos quieto antes de volver a acercarse.")]
        [SerializeField, Min(0f)] private float doubtPauseDuration = 0.9f;
        [Tooltip("Segundos máximos de reacercamiento (termina antes si llega al alcance de agarre).")]
        [SerializeField, Min(0f)] private float doubtReapproachDuration = 1.6f;
        [SerializeField, Min(0f)] private float doubtReapproachSpeed = 1.8f;

        [Header("Agarre y arrastre (PROPUESTA)")]
        [Tooltip("Distancia máxima a March para agarrarlo.")]
        [SerializeField, Min(0f)] private float grabRange = 1.5f;
        [Tooltip("Segundos manteniendo la tecla de interacción para agarrar.")]
        [SerializeField, Min(0f)] private float grabHoldDuration = 0.8f;
        [Tooltip("Distancia a la que March queda detrás de Kip al arrastrarlo.")]
        [SerializeField, Min(0f)] private float dragHoldDistance = 1.1f;
        [Tooltip("Velocidad con la que el cuerpo de March sigue a Kip.")]
        [SerializeField, Min(0f)] private float marchFollowSpeed = 12f;
        [Tooltip("Radio de la zona del refugio (marcador del borde de la escena).")]
        [SerializeField, Min(0f)] private float shelterRadius = 1.3f;

        [Header("Resplandor de March en la apertura (placeholder)")]
        [SerializeField] private Color haloColor = new Color(0.82f, 0.9f, 1f, 1f);
        [SerializeField, Range(0f, 1f)] private float haloAlphaMin = 0.18f;
        [SerializeField, Range(0f, 1f)] private float haloAlphaMax = 0.5f;
        [SerializeField, Min(0f)] private float glowLightIntensityMin = 0.5f;
        [SerializeField, Min(0f)] private float glowLightIntensityMax = 1.2f;
        [Tooltip("Pulsos por segundo.")]
        [SerializeField, Min(0f)] private float glowPulseSpeed = 0.7f;

        [Header("Primera visión de Tessa en Camp (PROPUESTA)")]
        [Tooltip("Segundos mínimos en el campamento antes de poder aparecer.")]
        [SerializeField, Min(0f)] private float calmDelay = 8f;
        [Tooltip("Segundos quieto (sin input de movimiento) antes de aparecer.")]
        [SerializeField, Min(0f)] private float stillTime = 3f;
        [Tooltip("Duración total de la visión (incluye los fundidos). Aprox. 4 s según el diseño.")]
        [SerializeField, Min(0.1f)] private float visionDuration = 4f;
        [SerializeField, Min(0f)] private float visionFadeIn = 0.9f;
        [SerializeField, Min(0f)] private float visionFadeOut = 0.9f;
        [SerializeField] private Color visionOverlayColor = new Color(0.78f, 0.66f, 0.5f, 1f);
        [SerializeField, Range(0f, 1f)] private float visionOverlayAlpha = 0.55f;
        [SerializeField] private Color visionFigureColor = new Color(0.95f, 0.88f, 0.75f, 1f);
        [Tooltip("Opacidad de cada copia desplazada (varias copias suman la figura borrosa).")]
        [SerializeField, Range(0f, 1f)] private float visionFigureAlpha = 0.22f;
        [SerializeField] private Color visionSproutColor = new Color(0.7f, 0.8f, 0.55f, 1f);
        [SerializeField] private Color visionHandkerchiefColor = new Color(0.88f, 0.82f, 0.72f, 1f);
        [Tooltip("Mancha pálida del pañuelo: no se resalta, solo está ahí.")]
        [SerializeField] private Color visionStainColor = new Color(0.94f, 0.95f, 1f, 1f);
        [Tooltip("Separación (unidades) de las copias que simulan el desenfoque.")]
        [SerializeField, Min(0f)] private float visionBlurOffset = 0.22f;
        [SerializeField, Min(0f)] private float visionShakeAmplitude = 0.05f;
        [SerializeField, Min(0f)] private float visionShakeFrequency = 9f;
        [Tooltip("Fracción de la visión durante la que van apareciendo los brotes.")]
        [SerializeField, Range(0.1f, 1f)] private float visionSproutSpan = 0.7f;

        [Header("Marcas pálidas del Resplandor (placeholder, PROPUESTA)")]
        [Tooltip("Opacidad de cada marca pálida. El color es HaloColor (el mismo del halo de March).")]
        [SerializeField, Range(0f, 1f)] private float paleMarkAlpha = 0.75f;

        [Header("Incursión Act1_Raid (PROPUESTA)")]
        [Tooltip("Segundos entre derrotar al enemigo común y la aparición del enemigo con peso.")]
        [SerializeField, Min(0f)] private float weightySpawnDelay = 1.5f;
        [Tooltip("Escala vertical del enemigo con peso cuando suplica (rodillas).")]
        [SerializeField, Range(0.2f, 1f)] private float kneelScaleY = 0.55f;
        [Tooltip("Segundos (tiempo real) que tarda en agacharse o levantarse.")]
        [SerializeField, Min(0f)] private float kneelTransitionDuration = 0.25f;

        [Header("Aviso de rematar/perdonar en Act1_Raid (PROPUESTA)")]
        [Tooltip("Línea discreta que se muestra mientras el enemigo con peso está vulnerable. Sin menú ni caja.")]
        [SerializeField] private string mercyHintText = "Mantén ataque — rematar   ·   Parry — perdonar";
        [Tooltip("Color apagado del texto (el alfa lo marca MercyHintMaxAlpha).")]
        [SerializeField] private Color mercyHintColor = new Color(0.78f, 0.76f, 0.72f, 1f);
        [Tooltip("Opacidad máxima del aviso.")]
        [SerializeField, Range(0f, 1f)] private float mercyHintMaxAlpha = 0.55f;
        [Tooltip("Segundos (tiempo real) del fundido de entrada.")]
        [SerializeField, Min(0f)] private float mercyHintFadeIn = 0.35f;
        [Tooltip("Segundos (tiempo real) del fundido de salida.")]
        [SerializeField, Min(0f)] private float mercyHintFadeOut = 0.25f;
        [Tooltip("Tamaño de fuente en píxeles para una pantalla de 1080 de alto (se escala con la resolución).")]
        [SerializeField, Min(6)] private int mercyHintFontSize = 18;
        [Tooltip("Posición vertical del texto: fracción de la altura de pantalla desde arriba (0.9 = abajo).")]
        [SerializeField, Range(0f, 1f)] private float mercyHintScreenY = 0.9f;
        [Tooltip("Veces que se muestra el aviso por incursión (0 = nunca).")]
        [SerializeField, Min(0)] private int mercyHintMaxShows = 1;

        [Header("Flashback Act1_Flashback (PROPUESTA)")]
        [Tooltip("Tinte global del flashback: nítido, pero de un color distinto al presente (azul oscuro).")]
        [SerializeField] private Color flashbackTintColor = new Color(1f, 0.82f, 0.55f, 1f);
        [SerializeField, Min(0f)] private float flashbackTintIntensity = 1f;
        [Tooltip("Segundos desde que cae March hasta el fundido que reinicia el flashback.")]
        [SerializeField, Min(0f)] private float flashbackRestartDelay = 1.5f;
        [Tooltip("Segundos desde que cae el último enemigo hasta el fundido hacia el cierre.")]
        [SerializeField, Min(0f)] private float flashbackVictoryDelay = 1.2f;

        [Header("Malen aliada en el flashback (PROPUESTA)")]
        [SerializeField, Min(0f)] private float malenMoveSpeed = 3f;
        [Tooltip("Distancia al enemigo a la que se detiene para golpear.")]
        [SerializeField, Min(0f)] private float malenStopDistance = 1.3f;
        [SerializeField, Min(0.1f)] private float malenAttackInterval = 1.6f;
        [SerializeField, Min(0f)] private float malenAttackDamage = 8f;
        [SerializeField, Min(0f)] private float malenAttackFlashDuration = 0.12f;
        [Tooltip("Segundos hasta el primer parry visible de Malen.")]
        [SerializeField, Min(0f)] private float malenFirstParryDelay = 2.5f;
        [Tooltip("Segundos entre parries visibles de Malen.")]
        [SerializeField, Min(0.5f)] private float malenParryInterval = 6f;
        [Tooltip("Distancia máxima al enemigo más cercano para que Malen haga su parry.")]
        [SerializeField, Min(0f)] private float malenParryTriggerRange = 4f;
        [Tooltip("Fracción de la ventana de parry que pasa antes del destello de desvío.")]
        [SerializeField, Range(0.05f, 1f)] private float malenDeflectAtWindowFraction = 0.6f;
        [Tooltip("PROPUESTA: en el flashback Malen lleva marcas pálidas más leves (0 = ninguna, 1 = como en el presente).")]
        [SerializeField, Range(0f, 1f)] private float malenFlashbackMarksFactor = 0.35f;

        [Header("Cierre Act1_Closing (PROPUESTA)")]
        [Tooltip("Distancia de March a la zona a la que se bloquea su input.")]
        [SerializeField, Min(0f)] private float closingTriggerDistance = 3.5f;
        [Tooltip("Segundos de pausa tras el bloqueo antes de que Malen actúe.")]
        [SerializeField, Min(0f)] private float closingBeatDelay = 1f;
        [Tooltip("Segundos que dura el gesto de Malen (embestida o pausa).")]
        [SerializeField, Min(0f)] private float malenActionDuration = 0.6f;
        [Tooltip("Segundos que tarda en caer la figura cuando Malen la remata.")]
        [SerializeField, Min(0f)] private float personFallDuration = 0.8f;
        [Tooltip("Velocidad a la que la persona perdonada se aleja.")]
        [SerializeField, Min(0f)] private float personLeaveSpeed = 2f;
        [Tooltip("Velocidad a la que Malen se va caminando fuera de cuadro.")]
        [SerializeField, Min(0f)] private float malenLeaveSpeed = 2.2f;
        [Tooltip("Segundos que se muestra la línea de Malen.")]
        [SerializeField, Min(0f)] private float subtitleDuration = 4f;
        [Tooltip("Segundos que se muestra el placeholder de fin de acto.")]
        [SerializeField, Min(0f)] private float endCardDuration = 3f;
        [Tooltip("Pausa entre pasos del cierre.")]
        [SerializeField, Min(0f)] private float closingPause = 0.8f;
        [Tooltip("DEPURACIÓN: resultado asumido si Act1_Closing se abre sin haber decidido en la incursión.")]
        [SerializeField] private Act1WeightyOutcome debugDefaultOutcome = Act1WeightyOutcome.Executed;

        [Header("Texto del cierre del Acto I")]
        [SerializeField] private string malenClosingLine = "¿Todavía te acuerdas de cómo tosía al final?";
        [Tooltip("Placeholder de fin de acto (no es texto narrativo).")]
        [SerializeField] private string endCardText = "Fin del Acto I";

        public string OpeningSceneName => openingSceneName;
        public string RaidSceneName => raidSceneName;
        public string FlashbackSceneName => flashbackSceneName;
        public string ClosingSceneName => closingSceneName;
        public Act1Step SkipOpeningFromStep => skipOpeningFromStep;

        public float KipMoveSpeed => kipMoveSpeed;
        public float KipAcceleration => kipAcceleration;
        public float DragSpeedMultiplier => dragSpeedMultiplier;

        public float DoubtTriggerDistance => doubtTriggerDistance;
        public float DoubtRetreatDuration => doubtRetreatDuration;
        public float DoubtRetreatSpeed => doubtRetreatSpeed;
        public float DoubtPauseDuration => doubtPauseDuration;
        public float DoubtReapproachDuration => doubtReapproachDuration;
        public float DoubtReapproachSpeed => doubtReapproachSpeed;

        public float GrabRange => grabRange;
        public float GrabHoldDuration => grabHoldDuration;
        public float DragHoldDistance => dragHoldDistance;
        public float MarchFollowSpeed => marchFollowSpeed;
        public float ShelterRadius => shelterRadius;

        public Color HaloColor => haloColor;
        public float HaloAlphaMin => haloAlphaMin;
        public float HaloAlphaMax => haloAlphaMax;
        public float GlowLightIntensityMin => glowLightIntensityMin;
        public float GlowLightIntensityMax => glowLightIntensityMax;
        public float GlowPulseSpeed => glowPulseSpeed;

        public float PaleMarkAlpha => paleMarkAlpha;

        public float WeightySpawnDelay => weightySpawnDelay;
        public float KneelScaleY => kneelScaleY;
        public float KneelTransitionDuration => kneelTransitionDuration;

        public string MercyHintText => mercyHintText;
        public Color MercyHintColor => mercyHintColor;
        public float MercyHintMaxAlpha => mercyHintMaxAlpha;
        public float MercyHintFadeIn => mercyHintFadeIn;
        public float MercyHintFadeOut => mercyHintFadeOut;
        public int MercyHintFontSize => mercyHintFontSize;
        public float MercyHintScreenY => mercyHintScreenY;
        public int MercyHintMaxShows => mercyHintMaxShows;

        public Color FlashbackTintColor => flashbackTintColor;
        public float FlashbackTintIntensity => flashbackTintIntensity;
        public float FlashbackRestartDelay => flashbackRestartDelay;
        public float FlashbackVictoryDelay => flashbackVictoryDelay;

        public float MalenMoveSpeed => malenMoveSpeed;
        public float MalenStopDistance => malenStopDistance;
        public float MalenAttackInterval => malenAttackInterval;
        public float MalenAttackDamage => malenAttackDamage;
        public float MalenAttackFlashDuration => malenAttackFlashDuration;
        public float MalenFirstParryDelay => malenFirstParryDelay;
        public float MalenParryInterval => malenParryInterval;
        public float MalenParryTriggerRange => malenParryTriggerRange;
        public float MalenDeflectAtWindowFraction => malenDeflectAtWindowFraction;
        public float MalenFlashbackMarksFactor => malenFlashbackMarksFactor;

        public float ClosingTriggerDistance => closingTriggerDistance;
        public float ClosingBeatDelay => closingBeatDelay;
        public float MalenActionDuration => malenActionDuration;
        public float PersonFallDuration => personFallDuration;
        public float PersonLeaveSpeed => personLeaveSpeed;
        public float MalenLeaveSpeed => malenLeaveSpeed;
        public float SubtitleDuration => subtitleDuration;
        public float EndCardDuration => endCardDuration;
        public float ClosingPause => closingPause;

        /// <summary>Resultado de depuración; None se trata como Executed.</summary>
        public Act1WeightyOutcome DebugDefaultOutcome =>
            debugDefaultOutcome == Act1WeightyOutcome.None ? Act1WeightyOutcome.Executed : debugDefaultOutcome;

        public float CalmDelay => calmDelay;
        public float StillTime => stillTime;
        public float VisionDuration => visionDuration;
        public float VisionFadeIn => visionFadeIn;
        public float VisionFadeOut => visionFadeOut;
        public Color VisionOverlayColor => visionOverlayColor;
        public float VisionOverlayAlpha => visionOverlayAlpha;
        public Color VisionFigureColor => visionFigureColor;
        public float VisionFigureAlpha => visionFigureAlpha;
        public Color VisionSproutColor => visionSproutColor;
        public Color VisionHandkerchiefColor => visionHandkerchiefColor;
        public Color VisionStainColor => visionStainColor;
        public float VisionBlurOffset => visionBlurOffset;
        public float VisionShakeAmplitude => visionShakeAmplitude;
        public float VisionShakeFrequency => visionShakeFrequency;
        public float VisionSproutSpan => visionSproutSpan;

        /// <summary>Línea de Malen para el cierre del Acto I (la usa el Encargo 2).</summary>
        public string MalenClosingLine => malenClosingLine;

        /// <summary>Placeholder que se muestra al cerrar el Acto I.</summary>
        public string EndCardText => endCardText;
    }
}
