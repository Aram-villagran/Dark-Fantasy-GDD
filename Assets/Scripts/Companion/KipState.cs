namespace DarkFantasyGD.Companion
{
    /// <summary>Estado de comportamiento de Kip.</summary>
    public enum KipState
    {
        Idle,
        Follow,
        Hide,
        Scavenge,
        /// <summary>Obsoleto: la reacción de Kip al Veredicto ya no cambia de estado (ver KipCompanion). Se conserva para no alterar valores.</summary>
        React,
        Rescue,
        /// <summary>Señala un objetivo de interés (chatarra, salida o enemigo con peso) sin pelear.</summary>
        Point
    }
}
