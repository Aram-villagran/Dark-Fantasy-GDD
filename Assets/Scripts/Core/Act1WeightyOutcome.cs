namespace DarkFantasyGD.Core
{
    /// <summary>
    /// Resultado de la primera decisión con peso del Acto I. Vive en Core (y no en Combat) para que
    /// <see cref="RunSession"/> no dependa del módulo de combate.
    /// </summary>
    public enum Act1WeightyOutcome
    {
        None = 0,
        Executed = 1,
        Spared = 2
    }
}
