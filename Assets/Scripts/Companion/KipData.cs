using UnityEngine;

namespace DarkFantasyGD.Companion
{
    /// <summary>Parámetros de Kip: seguimiento, escondite, chatarra, reacciones y rescate.</summary>
    [CreateAssetMenu(fileName = "KipData", menuName = "DarkFantasyGD/Companion/Kip Data")]
    public sealed class KipData : ScriptableObject
    {
        [Header("Seguimiento")]
        [SerializeField, Min(0f)] private float followDistance = 1.6f;
        [SerializeField, Min(0f)] private float followTolerance = 0.4f;
        [SerializeField, Min(0f)] private float moveSpeed = 3.5f;
        [Tooltip("Velocidad cuando se ha quedado lejos.")]
        [SerializeField, Min(0f)] private float catchUpSpeed = 6.5f;
        [SerializeField, Min(0f)] private float catchUpDistance = 4f;
        [Tooltip("Si se pierde más allá de esta distancia, reaparece detrás de March.")]
        [SerializeField, Min(0f)] private float teleportDistance = 12f;

        [Header("Escondite en combate")]
        [Tooltip("Radio alrededor de March en que una amenaza enganchada activa el escondite.")]
        [SerializeField, Min(0f)] private float combatAwarenessRadius = 7f;
        [Tooltip("Distancia a March a la que se esconde, en dirección opuesta a la amenaza.")]
        [SerializeField, Min(0f)] private float hideDistance = 2.6f;
        [SerializeField, Min(0f)] private float hideSpeed = 5.5f;
        [Tooltip("Segundos que espera tras acabar el combate antes de volver.")]
        [SerializeField, Min(0f)] private float hideReturnDelay = 1.2f;
        [SerializeField, Range(0.3f, 1f)] private float hideScale = 0.75f;
        [SerializeField] private Color hideTint = new Color(0.5f, 0.5f, 0.55f, 1f);

        [Header("Chatarra")]
        [SerializeField, Min(0f)] private float scavengeRadius = 5f;
        [SerializeField, Min(0f)] private float scavengePickupDistance = 0.25f;

        [Header("Reacción: rematar (PENDIENTE en el GDD, placeholder visual)")]
        [SerializeField, Min(0f)] private float executeDuration = 1.1f;
        [SerializeField] private Color executeTint = new Color(0.55f, 0.65f, 0.9f, 1f);
        [SerializeField, Min(0f)] private float executeRecoil = 1.0f;
        [SerializeField, Min(0f)] private float executeShake = 0.06f;

        [Header("Reacción: perdonar (PENDIENTE en el GDD, placeholder visual)")]
        [SerializeField, Min(0f)] private float spareDuration = 1.1f;
        [SerializeField] private Color spareTint = new Color(1f, 0.85f, 0.55f, 1f);
        [SerializeField, Min(0f)] private float spareApproach = 0.8f;
        [Tooltip("Kip no se acerca a March por debajo de esta distancia al perdonar.")]
        [SerializeField, Min(0f)] private float spareMinDistance = 0.9f;

        [Header("Reacción: enemigo con peso")]
        [Tooltip("Multiplica duración, desplazamiento y temblor de la reacción.")]
        [SerializeField, Min(1f)] private float weightyMultiplier = 1.6f;
        [SerializeField, Min(0f)] private float reactSpeed = 4f;

        [Header("Rescate")]
        [SerializeField, Min(0f)] private float dragSpeed = 1.8f;
        [Tooltip("Distancia entre Kip y March mientras lo arrastra.")]
        [SerializeField, Min(0f)] private float dragHoldDistance = 0.9f;

        [Header("Visual")]
        [SerializeField, Min(0.1f)] private float visualLerpSpeed = 8f;

        public float FollowDistance => followDistance;
        public float FollowTolerance => followTolerance;
        public float MoveSpeed => moveSpeed;
        public float CatchUpSpeed => catchUpSpeed;
        public float CatchUpDistance => catchUpDistance;
        public float TeleportDistance => teleportDistance;
        public float CombatAwarenessRadius => combatAwarenessRadius;
        public float HideDistance => hideDistance;
        public float HideSpeed => hideSpeed;
        public float HideReturnDelay => hideReturnDelay;
        public float HideScale => hideScale;
        public Color HideTint => hideTint;
        public float ScavengeRadius => scavengeRadius;
        public float ScavengePickupDistance => scavengePickupDistance;
        public float ExecuteDuration => executeDuration;
        public Color ExecuteTint => executeTint;
        public float ExecuteRecoil => executeRecoil;
        public float ExecuteShake => executeShake;
        public float SpareDuration => spareDuration;
        public Color SpareTint => spareTint;
        public float SpareApproach => spareApproach;
        public float SpareMinDistance => spareMinDistance;
        public float WeightyMultiplier => weightyMultiplier;
        public float ReactSpeed => reactSpeed;
        public float DragSpeed => dragSpeed;
        public float DragHoldDistance => dragHoldDistance;
        public float VisualLerpSpeed => visualLerpSpeed;
    }
}
