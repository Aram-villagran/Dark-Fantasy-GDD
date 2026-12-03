using UnityEngine;

namespace DarkFantasyGD.Player
{
    [CreateAssetMenu(menuName = "DarkFantasyGD/Player/Attack Data", fileName = "PlayerAttackData")]
    public sealed class PlayerAttackData : ScriptableObject
    {
        [Header("Golpe")]
        [SerializeField, Min(0f)] private float damage = 10f;
        [Tooltip("Duración total del ataque (bloqueo total del jugador).")]
        [SerializeField, Min(0f)] private float attackDuration = 0.25f;
        [Tooltip("Momento del impacto dentro del ataque. Debe ser <= attackDuration.")]
        [SerializeField, Min(0f)] private float hitTime = 0.08f;
        [Tooltip("Tiempo mínimo entre inicios de ataque.")]
        [SerializeField, Min(0f)] private float attackCooldown = 0.3f;

        [Header("Hitbox")]
        [Tooltip("Distancia desde el centro del jugador en la dirección de mirada.")]
        [SerializeField, Min(0f)] private float hitboxOffset = 0.6f;
        [SerializeField] private Vector2 hitboxSize = new Vector2(0.8f, 0.8f);
        [SerializeField] private LayerMask hitMask = ~0;

        public float Damage => damage;
        public float AttackDuration => attackDuration;
        public float HitTime => hitTime;
        public float AttackCooldown => attackCooldown;
        public float HitboxOffset => hitboxOffset;
        public Vector2 HitboxSize => hitboxSize;
        public LayerMask HitMask => hitMask;

        private void OnValidate()
        {
            hitTime = Mathf.Min(hitTime, attackDuration);
            hitboxSize = new Vector2(Mathf.Max(0f, hitboxSize.x), Mathf.Max(0f, hitboxSize.y));
        }
    }
}
