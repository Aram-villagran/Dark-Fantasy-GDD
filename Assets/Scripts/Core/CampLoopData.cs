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

        public string CampSceneName => campSceneName;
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
