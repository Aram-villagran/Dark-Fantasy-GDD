using UnityEngine;

namespace DarkFantasyGD.Player
{
    [CreateAssetMenu(menuName = "DarkFantasyGD/Player/Movement Data", fileName = "PlayerMovementData")]
    public sealed class PlayerMovementData : ScriptableObject
    {
        [Header("Movimiento")]
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [SerializeField, Min(0f)] private float acceleration = 40f;
        [SerializeField, Min(0f)] private float deceleration = 50f;

        [Header("Dash")]
        [SerializeField, Min(0f)] private float dashSpeed = 14f;
        [SerializeField, Min(0f)] private float dashDuration = 0.15f;
        [SerializeField, Min(0f)] private float dashCooldown = 0.6f;

        public float MoveSpeed => moveSpeed;
        public float Acceleration => acceleration;
        public float Deceleration => deceleration;
        public float DashSpeed => dashSpeed;
        public float DashDuration => dashDuration;
        public float DashCooldown => dashCooldown;
    }
}
