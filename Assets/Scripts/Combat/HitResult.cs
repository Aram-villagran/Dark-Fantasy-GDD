namespace DarkFantasyGD.Combat
{
    /// <summary>
    /// Resultado de recibir un golpe.
    /// </summary>
    public enum HitResult
    {
        Ignored,
        Hit,
        /// <summary>El golpe fue desviado por un parry.</summary>
        Parried
    }
}
