using UnityEngine;

namespace DarkFantasyGD.Player
{
    [CreateAssetMenu(menuName = "DarkFantasyGD/Player/Parry Data", fileName = "PlayerParryData")]
    public sealed class PlayerParryData : ScriptableObject
    {
        [Header("Ventana")]
        [Tooltip("Segundos activos de desvío desde que empieza el parry. Ventana exigente.")]
        [SerializeField, Min(0f)] private float parryWindow = 0.18f;
        [Tooltip("Segundos extra en postura, sin poder actuar, tras cerrarse la ventana.")]
        [SerializeField, Min(0f)] private float parryRecovery = 0.25f;
        [Tooltip("Tiempo mínimo entre inicios de parry. Un parry exitoso lo reinicia.")]
        [SerializeField, Min(0f)] private float parryCooldown = 0.5f;

        [Header("Dirección")]
        [Tooltip("Semiángulo (grados) del cono frontal que puede desviarse.")]
        [SerializeField, Range(0f, 180f)] private float frontalHalfAngle = 60f;

        [Header("Contraataque")]
        [Tooltip("Segundos que dura la ventana de contraataque tras un parry exitoso.")]
        [SerializeField, Min(0f)] private float counterWindowDuration = 0.6f;
        [Tooltip("Multiplicador de daño del ataque de contraataque.")]
        [SerializeField, Min(0f)] private float counterDamageMultiplier = 2f;

        [Header("Fallo")]
        [Tooltip("Segundos que March queda expuesto (sin actuar) tras fallar un parry.")]
        [SerializeField, Min(0f)] private float exposedDuration = 0.6f;

        public float ParryWindow => parryWindow;
        public float ParryRecovery => parryRecovery;
        public float ParryCooldown => parryCooldown;
        public float FrontalHalfAngle => frontalHalfAngle;
        public float CounterWindowDuration => counterWindowDuration;
        public float CounterDamageMultiplier => counterDamageMultiplier;
        public float ExposedDuration => exposedDuration;

        /// <summary>Duración total del estado de parry (ventana + recuperación).</summary>
        public float TotalParryDuration => parryWindow + parryRecovery;

        private void OnValidate()
        {
            parryWindow = Mathf.Max(0f, parryWindow);
            parryRecovery = Mathf.Max(0f, parryRecovery);
            frontalHalfAngle = Mathf.Clamp(frontalHalfAngle, 0f, 180f);
        }
    }
}
