using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>Datos de diseño del enemigo de prueba (TrainingAttacker).</summary>
    [CreateAssetMenu(menuName = "DarkFantasyGD/Combat/Training Attacker Data", fileName = "TrainingAttackerData")]
    public sealed class TrainingAttackerData : ScriptableObject
    {
        /// <summary>Aviso mínimo permitido: garantiza que el ataque nunca sea instantáneo.</summary>
        public const float MinTelegraphDuration = 0.35f;

        [Header("Movimiento")]
        [Tooltip("Velocidad al acercarse al objetivo (unidades por segundo).")]
        [SerializeField, Min(0f)] private float moveSpeed = 2.2f;
        [Tooltip("Radio de detección. Fuera de él el enemigo se queda quieto (Idle).")]
        [SerializeField, Min(0f)] private float detectRange = 8f;

        [Header("Ataque")]
        [Tooltip("Distancia a la que deja de acercarse y empieza a avisar. Se detiene al 90% de este valor.")]
        [SerializeField, Min(0f)] private float attackRange = 1.6f;
        [Tooltip("Alcance extra en el instante del golpe, por encima de attackRange.")]
        [SerializeField, Min(0f)] private float strikeReachBonus = 0.4f;
        [Tooltip("Semiángulo (grados) del cono del golpe, medido desde la dirección bloqueada.")]
        [SerializeField, Range(1f, 180f)] private float attackHalfAngle = 50f;
        [Tooltip("Segundos de aviso visual antes del golpe. Nunca baja de 0.35 s.")]
        [SerializeField, Min(MinTelegraphDuration)] private float telegraphDuration = 0.7f;
        [Tooltip("Daño del golpe.")]
        [SerializeField, Min(0f)] private float damage = 10f;
        [Tooltip("Segundos quieto tras golpear antes de volver a acercarse.")]
        [SerializeField, Min(0f)] private float attackCooldown = 1.2f;

        [Header("Parry")]
        [Tooltip("Segundos aturdido cuando su golpe es desviado con un parry.")]
        [SerializeField, Min(0f)] private float stunOnParry = 1f;

        public float MoveSpeed => moveSpeed;
        public float DetectRange => detectRange;
        public float AttackRange => attackRange;
        public float StrikeReachBonus => strikeReachBonus;
        public float AttackHalfAngle => attackHalfAngle;
        public float TelegraphDuration => telegraphDuration;
        public float Damage => damage;
        public float AttackCooldown => attackCooldown;
        public float StunOnParry => stunOnParry;

        /// <summary>Alcance real del cono en el instante del golpe.</summary>
        public float StrikeRange => attackRange + strikeReachBonus;

        private void OnValidate()
        {
            moveSpeed = Mathf.Max(0f, moveSpeed);
            detectRange = Mathf.Max(0f, detectRange);
            attackRange = Mathf.Max(0f, attackRange);
            strikeReachBonus = Mathf.Max(0f, strikeReachBonus);
            attackHalfAngle = Mathf.Clamp(attackHalfAngle, 1f, 180f);
            telegraphDuration = Mathf.Max(MinTelegraphDuration, telegraphDuration);
            damage = Mathf.Max(0f, damage);
            attackCooldown = Mathf.Max(0f, attackCooldown);
            stunOnParry = Mathf.Max(0f, stunOnParry);
        }
    }
}
