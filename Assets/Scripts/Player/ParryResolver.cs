using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// Lógica pura del parry direccional: sin MonoBehaviour ni Time, fácil de verificar.
    /// </summary>
    public static class ParryResolver
    {
        private const float MinSqrMagnitude = 0.0001f;

        /// <param name="timeSinceParryStart">Segundos transcurridos desde que empezó el parry.</param>
        /// <param name="facing">Dirección de mirada del defensor.</param>
        /// <param name="hitDirection">Dirección del atacante hacia el defensor.</param>
        public static ParryOutcome Resolve(
            bool isParrying,
            float timeSinceParryStart,
            float parryWindow,
            Vector2 facing,
            Vector2 hitDirection,
            float frontalHalfAngle)
        {
            if (!isParrying)
            {
                return ParryOutcome.NotParrying;
            }

            if (!IsFrontal(facing, hitDirection, frontalHalfAngle))
            {
                return ParryOutcome.FailedDirection;
            }

            if (timeSinceParryStart > parryWindow)
            {
                return ParryOutcome.FailedTiming;
            }

            return ParryOutcome.Deflected;
        }

        /// <summary>El atacante está delante si está dentro del cono de mirada.</summary>
        public static bool IsFrontal(Vector2 facing, Vector2 hitDirection, float frontalHalfAngle)
        {
            if (facing.sqrMagnitude < MinSqrMagnitude || hitDirection.sqrMagnitude < MinSqrMagnitude)
            {
                return false;
            }

            float dot = Vector2.Dot(facing.normalized, -hitDirection.normalized);
            // Pequeña tolerancia para que el borde exacto del cono cuente como frontal.
            return dot >= Mathf.Cos(frontalHalfAngle * Mathf.Deg2Rad) - 0.0001f;
        }
    }
}
