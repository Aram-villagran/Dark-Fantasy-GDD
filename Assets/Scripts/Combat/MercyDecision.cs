namespace DarkFantasyGD.Combat
{
    /// <summary>Decisión del jugador ante un enemigo aturdido tras un parry perfecto.</summary>
    public enum MercyDecision
    {
        /// <summary>Rematar al enemigo (Q durante el Veredicto).</summary>
        Execute,
        /// <summary>Perdonar al enemigo (R durante el Veredicto, empujón).</summary>
        Spare
    }
}
