using UnityEngine;

namespace DarkFantasyGD.Combat
{
    /// <summary>Fuente de peligro en combate (enemigo). Permite a otros sistemas saber si hay pelea sin conocer al enemigo.</summary>
    public interface ICombatThreat
    {
        /// <summary>True mientras la amenaza está activa en combate (acercándose, atacando, recuperándose o aturdida).</summary>
        bool IsEngaged { get; }

        /// <summary>Posición de la amenaza en el mundo.</summary>
        Vector2 Position { get; }
    }
}
