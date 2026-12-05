namespace DarkFantasyGD.Core
{
    /// <summary>
    /// Progreso del Acto I (solo en memoria, dentro de <see cref="RunSession"/>). El orden de los valores
    /// importa: el progreso nunca retrocede.
    /// </summary>
    public enum Act1Step
    {
        NotStarted = 0,
        OpeningDone = 1,
        VisionSeen = 2,
        WeightyDecided = 3,
        FlashbackDone = 4,
        Closed = 5
    }
}
