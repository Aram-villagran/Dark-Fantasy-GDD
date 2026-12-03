using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>
    /// Datos de un golpe entregado a un <see cref="IDamageable"/>.
    /// </summary>
    public readonly struct HitInfo
    {
        /// <summary>Transform del atacante.</summary>
        public readonly Transform Source;

        /// <summary>Daño base del golpe.</summary>
        public readonly float Damage;

        /// <summary>Dirección normalizada del atacante hacia el objetivo.</summary>
        public readonly Vector2 Direction;

        public HitInfo(Transform source, float damage, Vector2 direction)
        {
            Source = source;
            Damage = damage;
            Direction = direction;
        }
    }
}
