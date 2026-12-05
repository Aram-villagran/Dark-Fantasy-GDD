using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>Objetivo que puede quedar vulnerable tras un parry perfecto y ser rematado o perdonado.</summary>
    public interface IMercyTarget
    {
        /// <summary>True mientras el objetivo está aturdido y vivo.</summary>
        bool IsVulnerable { get; }

        /// <summary>Peso narrativo del objetivo.</summary>
        EnemyWeight Weight { get; }

        /// <summary>Transform del objetivo (posición y orientación).</summary>
        Transform Transform { get; }

        /// <summary>Remata al objetivo. Devuelve false si no era vulnerable.</summary>
        bool TryExecute(Transform source);

        /// <summary>Perdona al objetivo empujándolo en la dirección indicada. Devuelve false si no era vulnerable.</summary>
        bool TrySpare(Vector2 pushDirection);
    }
}
