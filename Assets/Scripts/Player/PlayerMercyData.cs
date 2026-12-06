using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// Datos de diseño del Veredicto: la ventana en cámara lenta que abre un parry perfecto contra un enemigo
    /// consciente, y las consecuencias de rematar o perdonar.
    /// </summary>
    [CreateAssetMenu(menuName = "DarkFantasyGD/Player/Mercy Data", fileName = "PlayerMercyData")]
    public sealed class PlayerMercyData : ScriptableObject
    {
        [Header("Veredicto")]
        [Tooltip("Segundos (tiempo no escalado) que dura la ventana del Veredicto. Si no se elige, el enemigo se recupera.")]
        [SerializeField, Min(0f)] private float verdictDuration = 1.2f;
        [Tooltip("Segundos (tiempo no escalado) al inicio del Veredicto en los que Q y R se descartan, para no decidir por reflejo.")]
        [SerializeField, Min(0f)] private float verdictInputLock = 0.15f;
        [Tooltip("Escala de tiempo durante el Veredicto (cámara lenta, nunca pausa).")]
        [SerializeField, Range(0.01f, 1f)] private float verdictTimeScale = 0.3f;

        [Header("Perdonar")]
        [Tooltip("Segundos que March no puede volver a hacer parry tras perdonar (perdonar no da ventaja).")]
        [SerializeField, Min(0f)] private float spareGuardDelay = 0.3f;
        [Tooltip("Segundos que March queda bloqueado al perdonar (empujón).")]
        [SerializeField, Min(0f)] private float spareDuration = 0.2f;

        [Header("Rematar (recompensa)")]
        [Tooltip("Id del tipo de chatarra que da rematar (debe existir en el catálogo de chatarra).")]
        [SerializeField] private string executeScrapTypeId = "scrap_iron";
        [Tooltip("Unidades de chatarra que da rematar. 0 = nada.")]
        [SerializeField, Min(0)] private int executeScrapAmount = 2;
        [Tooltip("Vida que recupera March al rematar (con tope en su vida máxima). Unos 15% de la vida máxima.")]
        [SerializeField, Min(0f)] private float executeHealAmount = 7.5f;

        public float VerdictDuration => verdictDuration;
        public float VerdictInputLock => verdictInputLock;
        public float VerdictTimeScale => verdictTimeScale;
        public float SpareGuardDelay => spareGuardDelay;
        public float SpareDuration => spareDuration;
        public string ExecuteScrapTypeId => executeScrapTypeId;
        public int ExecuteScrapAmount => executeScrapAmount;
        public float ExecuteHealAmount => executeHealAmount;

        private void OnValidate()
        {
            verdictDuration = Mathf.Max(0f, verdictDuration);
            verdictInputLock = Mathf.Clamp(verdictInputLock, 0f, verdictDuration);
            verdictTimeScale = Mathf.Clamp(verdictTimeScale, 0.01f, 1f);
            spareGuardDelay = Mathf.Max(0f, spareGuardDelay);
            spareDuration = Mathf.Max(0f, spareDuration);
            executeScrapAmount = Mathf.Max(0, executeScrapAmount);
            executeHealAmount = Mathf.Max(0f, executeHealAmount);
        }
    }
}
