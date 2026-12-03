using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>Geometría pura del cono de ataque del enemigo (sin estado, testeable).</summary>
    public static class EnemyAttackArea
    {
        private const float MinSqrMagnitude = 0.0001f;

        /// <summary>
        /// True si el punto está a distancia &lt;= range del origen y dentro de halfAngleDeg
        /// respecto a la dirección bloqueada. Vectores casi nulos devuelven false.
        /// </summary>
        public static bool Contains(
            Vector2 origin,
            Vector2 lockedDirection,
            float range,
            float halfAngleDeg,
            Vector2 point)
        {
            Vector2 toPoint = point - origin;
            if (toPoint.sqrMagnitude < MinSqrMagnitude || lockedDirection.sqrMagnitude < MinSqrMagnitude)
            {
                return false;
            }

            if (toPoint.sqrMagnitude > range * range)
            {
                return false;
            }

            return Vector2.Angle(lockedDirection, toPoint) <= halfAngleDeg;
        }
    }
}
