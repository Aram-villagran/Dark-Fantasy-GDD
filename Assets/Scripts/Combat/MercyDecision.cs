namespace DarkFantasyGD.Combat
{
    /// <summary>Decisión del jugador ante un enemigo aturdido tras un parry perfecto.</summary>
    public enum MercyDecision
    {
        /// <summary>Rematar al enemigo (mantener ataque).</summary>
        Execute,
        /// <summary>Perdonar al enemigo (parry cerca de él, empujón).</summary>
        Spare
    }
}
