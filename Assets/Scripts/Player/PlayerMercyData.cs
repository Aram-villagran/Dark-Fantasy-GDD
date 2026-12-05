using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>Datos de diseño de rematar y perdonar a un enemigo aturdido.</summary>
    [CreateAssetMenu(menuName = "DarkFantasyGD/Player/Mercy Data", fileName = "PlayerMercyData")]
    public sealed class PlayerMercyData : ScriptableObject
    {
        [Tooltip("Segundos (tiempo no escalado) que hay que mantener ATAQUE para rematar.")]
        [SerializeField, Min(0f)] private float executeHoldTime = 0.35f;
        [Tooltip("Distancia máxima al objetivo vulnerable para rematar o perdonar.")]
        [SerializeField, Min(0f)] private float mercyReach = 1.6f;
        [Tooltip("Segundos que March queda bloqueado al rematar.")]
        [SerializeField, Min(0f)] private float executeDuration = 0.3f;
        [Tooltip("Segundos que March queda bloqueado al perdonar (empujón).")]
        [SerializeField, Min(0f)] private float spareDuration = 0.2f;

        public float ExecuteHoldTime => executeHoldTime;
        public float MercyReach => mercyReach;
        public float ExecuteDuration => executeDuration;
        public float SpareDuration => spareDuration;

        private void OnValidate()
        {
            executeHoldTime = Mathf.Max(0f, executeHoldTime);
            mercyReach = Mathf.Max(0f, mercyReach);
            executeDuration = Mathf.Max(0f, executeDuration);
            spareDuration = Mathf.Max(0f, spareDuration);
        }
    }
}
