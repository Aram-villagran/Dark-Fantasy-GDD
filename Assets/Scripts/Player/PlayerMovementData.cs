using UnityEngine;

namespace DarkFantasyGD.Player
{
    [CreateAssetMenu(menuName = "DarkFantasyGD/Player/Movement Data", fileName = "PlayerMovementData")]
    public sealed class PlayerMovementData : ScriptableObject
    {
        [Header("Movimiento")]
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [Tooltip("Bonus de velocidad como fracción (0.12 = +12%). Aram pidió 10-15%. Ponlo a 0 en otros personajes (Tessa).")]
        [SerializeField, Range(0f, 0.15f)] private float speedBonus = 0.12f;
        [SerializeField, Min(0f)] private float acceleration = 40f;
        [SerializeField, Min(0f)] private float deceleration = 50f;

        [Header("Dash")]
        [SerializeField, Min(0f)] private float dashSpeed = 14f;
        [SerializeField, Min(0f)] private float dashDuration = 0.15f;
        [SerializeField, Min(0f)] private float dashCooldown = 0.6f;

        /// <summary>Velocidad base, sin el bonus.</summary>
        public float MoveSpeed => moveSpeed;
        public float SpeedBonus => speedBonus;
        /// <summary>Velocidad con el bonus aplicado: es la que usa PlayerMoveState.</summary>
        public float EffectiveMoveSpeed => moveSpeed * (1f + speedBonus);
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float DashSpeed => dashSpeed;
        public float DashDuration => dashDuration;
        public float DashCooldown => dashCooldown;
    }
}
