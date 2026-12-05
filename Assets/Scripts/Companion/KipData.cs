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

        [Header("Señalar (chatarra, salida y enemigo con peso)")]
        [Tooltip("Si March está a menos de esta distancia de un objetivo de interés, Kip lo señala.")]
        [SerializeField, Min(0f)] private float pointTriggerDistance = 6f;
        [Tooltip("Distancia al objetivo a la que Kip se detiene para señalarlo (objetivos no peligrosos).")]
        [SerializeField, Min(0f)] private float pointStandDistance = 1.4f;
        [Tooltip("Distancia mínima a un objetivo peligroso (enemigo): Kip lo señala desde lejos, nunca más cerca que esto ni más lejos de March que la distancia de escondite.")]
        [SerializeField, Min(0f)] private float pointDangerDistance = 4f;
        [SerializeField, Min(0f)] private float pointSpeed = 4.5f;
        [Tooltip("Segundos que Kip se queda quieto señalando.")]
        [SerializeField, Min(0f)] private float pointHoldTime = 1.4f;
        [Tooltip("Segundos antes de volver a señalar el mismo objetivo.")]
        [SerializeField, Min(0f)] private float pointCooldown = 20f;
        [Tooltip("Altura del saltito del gesto (placeholder visual).")]
        [SerializeField, Min(0f)] private float pointBobHeight = 0.12f;
        [SerializeField, Min(0.1f)] private float pointBobFrequency = 6f;
        [Tooltip("Cuánto se inclina el sprite hacia el objetivo (placeholder visual).")]
        [SerializeField, Min(0f)] private float pointLean = 0.18f;
        [SerializeField] private Color pointTint = new Color(0.95f, 0.9f, 0.6f, 1f);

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
        public float PointTriggerDistance => pointTriggerDistance;
        public float PointStandDistance => pointStandDistance;
        public float PointDangerDistance => pointDangerDistance;
        public float PointSpeed => pointSpeed;
        public float PointHoldTime => pointHoldTime;
        public float PointCooldown => pointCooldown;
        public float PointBobHeight => pointBobHeight;
        public float PointBobFrequency => pointBobFrequency;
        public float PointLean => pointLean;
        public Color PointTint => pointTint;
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
