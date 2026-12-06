namespace DarkFantasyGD.Core
{
    /// <summary>
    /// Progreso del Acto III (solo en memoria, dentro de <see cref="RunSession"/>). El orden de los valores
    /// importa: el progreso nunca retrocede.
    /// </summary>
    public enum Act3Step
    {
        /// <summary>El Acto III aún no ha avanzado.</summary>
        NotStarted = 0,

        /// <summary>Decidido el último fuego: March se lo cuenta a Kip o se va en silencio.</summary>
        KipDecided = 1,

        /// <summary>Terminada la escena jugada como Tessa (sus últimos días).</summary>
        TessaSceneDone = 2,

        /// <summary>Decidida la incursión de la Bóveda (rematar o perdonar al enemigo con peso).</summary>
        VaultWeightyDecided = 3,

        /// <summary>Decidido el duelo con Malen (ejecutar o perdonar).</summary>
        MalenDecided = 4,

        /// <summary>Acto III cerrado (epílogo terminado).</summary>
        Closed = 5
    }
}
