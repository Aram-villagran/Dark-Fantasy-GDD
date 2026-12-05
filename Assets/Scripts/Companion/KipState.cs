namespace DarkFantasyGD.Companion
{
    /// <summary>Estado de comportamiento de Kip.</summary>
    public enum KipState
    {
        Idle,
        Follow,
        Hide,
        Scavenge,
        React,
        Rescue,
        /// <summary>Señala un objetivo de interés (chatarra, salida o enemigo con peso) sin pelear.</summary>
        Point
    }
}
