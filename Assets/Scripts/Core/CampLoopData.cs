using UnityEngine;

namespace DarkFantasyGD.Core
{
    /// <summary>
    /// Datos del bucle incursión-campamento. Vive en Core (y no en Camp) para que Raid no dependa de Camp.
    /// </summary>
    [CreateAssetMenu(fileName = "CampLoopData", menuName = "DarkFantasyGD/Core/Camp Loop Data")]
    public sealed class CampLoopData : ScriptableObject
    {
        [Header("Escenas")]
        [SerializeField] private string campSceneName = "Camp";
        [SerializeField] private string raidSceneName = "TestLighting";

        [Header("Muerte y rescate")]
        [Tooltip("PROPUESTA, PENDIENTE en el GDD: fracción de la chatarra de la incursión que se pierde al morir.")]
        [SerializeField, Range(0f, 1f)] private float deathLossFraction = 0.5f;
        [Tooltip("Segundos entre la muerte de March y el inicio del rescate de Kip.")]
        [SerializeField, Min(0f)] private float deathDelay = 1.5f;
        [Tooltip("Segundos que Kip arrastra a March antes del fundido.")]
        [SerializeField, Min(0f)] private float dragDuration = 2.5f;
        [SerializeField, Min(0f)] private float fadeDuration = 1f;

        [Header("Llegada al campamento")]
        [Tooltip("Segundos que March queda tendido al llegar.")]
        [SerializeField, Min(0f)] private float wakeUpDuration = 3f;
        [Tooltip("Mínimo tendido antes de que el input de movimiento lo levante.")]
        [SerializeField, Min(0f)] private float wakeUpMinBeforeInput = 1.2f;
        [Tooltip("Al empezar una sesión nueva en el campamento se ve la imagen de apertura (March tendido en el refugio con Kip).")]
        [SerializeField] private bool wakeInRefugeOnNewSession = true;

        [Header("Despertar asustado (solo tras el rescate de Kip)")]
        [Tooltip("Sobresalto inicial: segundos que dura la incorporación brusca del cuerpo tendido.")]
        [SerializeField, Range(0.05f, 1f)] private float nightmareStartleDuration = 0.25f;
        [Tooltip("Cuánto se incorpora el cuerpo en el sobresalto, en grados desde tendido (90 sería de pie).")]
        [SerializeField, Range(0f, 60f)] private float nightmareStartleAmount = 35f;
        [Tooltip("Amplitud en grados de la sacudida durante el sobresalto.")]
        [SerializeField, Range(0f, 15f)] private float nightmareStartleShake = 6f;
        [Tooltip("Pulsos de respiración agitada, que se van calmando.")]
        [SerializeField, Range(1, 6)] private int nightmareBreathCount = 3;
        [Tooltip("Segundos de cada pulso de respiración.")]
        [SerializeField, Range(0.2f, 1.5f)] private float nightmareBreathDuration = 0.5f;
        [Tooltip("Aumento de escala del primer pulso (0.06 = +6%); los siguientes bajan.")]
        [SerializeField, Range(0f, 0.2f)] private float nightmareBreathScale = 0.06f;
        [Tooltip("Pausa quieta, ya incorporado, antes de poder levantarse.")]
        [SerializeField, Range(0f, 2f)] private float nightmarePauseBeforeRise = 0.6f;
        [Tooltip("Segundos que se mantiene la expresión de preocupación tras recuperar el control, antes de volver a Neutral.")]
        [SerializeField, Range(0f, 3f)] private float nightmareWorriedLinger = 1f;

        public string CampSceneName => campSceneName;
        public float NightmareStartleDuration => nightmareStartleDuration;
        public float NightmareStartleAmount => nightmareStartleAmount;
        public float NightmareStartleShake => nightmareStartleShake;
        public int NightmareBreathCount => nightmareBreathCount;
        public float NightmareBreathDuration => nightmareBreathDuration;
        public float NightmareBreathScale => nightmareBreathScale;
        public float NightmarePauseBeforeRise => nightmarePauseBeforeRise;
        public float NightmareWorriedLinger => nightmareWorriedLinger;

        /// <summary>Duración de la secuencia de pesadilla (sobresalto + respiraciones + pausa).</summary>
        public float NightmareSequenceDuration =>
            nightmareStartleDuration + nightmareBreathCount * nightmareBreathDuration + nightmarePauseBeforeRise;
        public string RaidSceneName => raidSceneName;
        public float DeathLossFraction => deathLossFraction;
        public float DeathDelay => deathDelay;
        public float DragDuration => dragDuration;
        public float FadeDuration => fadeDuration;
        public float WakeUpDuration => wakeUpDuration;
        public float WakeUpMinBeforeInput => wakeUpMinBeforeInput;
        public bool WakeInRefugeOnNewSession => wakeInRefugeOnNewSession;
    }
}
