using UnityEngine;

namespace DarkFantasyGD.Companion
{
    /// <summary>Parámetros de Kip: seguimiento, escondite, chatarra, testigo del Veredicto y rescate.</summary>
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

        [Header("Testigo del Veredicto (piedra placeholder)")]
        [Tooltip("Color de la piedra placeholder.")]
        [SerializeField] private Color stoneColor = new Color(0.45f, 0.45f, 0.48f, 1f);
        [Tooltip("Escala local de la piedra respecto a Kip.")]
        [SerializeField, Min(0.01f)] private float stoneScale = 0.35f;
        [Tooltip("Posición local de la piedra en reposo (a un lado, a la altura de la mano).")]
        [SerializeField] private Vector2 stoneRestOffset = new Vector2(0.55f, -0.1f);
        [Tooltip("Posición local de la piedra alzada (sobre la cabeza).")]
        [SerializeField] private Vector2 stoneRaisedOffset = new Vector2(0.3f, 0.85f);
        [Tooltip("Segundos (sin escalar) que tarda la piedra en subir o bajar.")]
        [SerializeField, Min(0.01f)] private float stoneMoveDuration = 0.35f;
        [Tooltip("Cuánto cae extra la piedra mientras Kip tiene la cabeza gacha tras un remate.")]
        [SerializeField, Min(0f)] private float stoneBowDrop = 0.25f;
        [Tooltip("Fracción de altura que se pierde al agachar la cabeza (0 = nada, 0.28 = aplastado un 28 por ciento).")]
        [SerializeField, Range(0f, 0.6f)] private float bowSquash = 0.28f;
        [Tooltip("Segundos (sin escalar) que mantiene la cabeza gacha tras un remate.")]
        [SerializeField, Min(0f)] private float bowDuration = 2.5f;
        [Tooltip("Segundos (sin escalar) que tarda en agachar y en volver a erguirse.")]
        [SerializeField, Min(0.01f)] private float bowTransition = 0.3f;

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
        public Color StoneColor => stoneColor;
        public float StoneScale => stoneScale;
        public Vector2 StoneRestOffset => stoneRestOffset;
        public Vector2 StoneRaisedOffset => stoneRaisedOffset;
        public float StoneMoveDuration => stoneMoveDuration;
        public float StoneBowDrop => stoneBowDrop;
        public float BowSquash => bowSquash;
        public float BowDuration => bowDuration;
        public float BowTransition => bowTransition;
        public float DragSpeed => dragSpeed;
        public float DragHoldDistance => dragHoldDistance;
        public float VisualLerpSpeed => visualLerpSpeed;

        /// <summary>True si los valores del testigo del Veredicto son coherentes (los usa el check del editor).</summary>
        public bool IsStoneConfigValid()
        {
            return stoneScale > 0f && stoneMoveDuration > 0f && bowTransition > 0f && bowDuration >= 0f
                && bowSquash >= 0f && bowSquash < 1f && stoneColor.a > 0f
                && (stoneRaisedOffset - stoneRestOffset).sqrMagnitude > 0.0001f;
        }
    }
}
